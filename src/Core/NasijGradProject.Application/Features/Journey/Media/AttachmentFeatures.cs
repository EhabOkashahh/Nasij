using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Common;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Journey.Media;

/// <summary>Detects the real content type from the file bytes. Extension and declared type are ignored.</summary>
internal static class AttachmentContentInspector
{
    public static string? Detect(byte[] bytes)
    {
        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
            return "image/png";
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return "image/jpeg";
        if (bytes.Length >= 6 && bytes[0] == 'G' && bytes[1] == 'I' && bytes[2] == 'F' && bytes[3] == '8')
            return "image/gif";
        if (bytes.Length >= 12 && Ascii(bytes, 0, 4) == "RIFF" && Ascii(bytes, 8, 4) == "WEBP")
            return "image/webp";
        if (bytes.Length >= 4 && bytes[0] == 0x1A && bytes[1] == 0x45 && bytes[2] == 0xDF && bytes[3] == 0xA3)
            return "audio/webm";
        if (bytes.Length >= 4 && Ascii(bytes, 0, 4) == "OggS")
            return "audio/ogg";
        if (bytes.Length >= 12 && Ascii(bytes, 0, 4) == "RIFF" && Ascii(bytes, 8, 4) == "WAVE")
            return "audio/wav";
        if ((bytes.Length >= 3 && Ascii(bytes, 0, 3) == "ID3") ||
            (bytes.Length >= 2 && bytes[0] == 0xFF && (bytes[1] == 0xFB || bytes[1] == 0xF3 || bytes[1] == 0xF2)))
            return "audio/mpeg";
        if (bytes.Length >= 12 && Ascii(bytes, 4, 4) == "ftyp")
            return "audio/mp4";
        return null;
    }

    public static bool IsImage(string contentType) => contentType.StartsWith("image/", StringComparison.Ordinal);

    public static string Extension(string contentType) => contentType switch
    {
        "image/png" => ".png",
        "image/jpeg" => ".jpg",
        "image/gif" => ".gif",
        "image/webp" => ".webp",
        "audio/webm" => ".webm",
        "audio/ogg" => ".ogg",
        "audio/wav" => ".wav",
        "audio/mpeg" => ".mp3",
        "audio/mp4" => ".m4a",
        _ => ".bin"
    };

    private static string Ascii(byte[] bytes, int offset, int count) =>
        System.Text.Encoding.ASCII.GetString(bytes, offset, count);
}

internal static class AttachmentMapping
{
    public static AttachmentResponse ToResponse(Attachment attachment, IAttachmentUrlSigner signer)
    {
        var url = signer.CreateUrl(attachment.Id, out var expiresAtUtc);
        return new AttachmentResponse(
            attachment.Id,
            JourneyEnumText.ToApi(attachment.Purpose),
            JourneyEnumText.ToApi(attachment.Status),
            attachment.ContentType,
            attachment.SizeBytes,
            attachment.OriginalFileName,
            url,
            expiresAtUtc);
    }
}

public sealed record UploadAttachmentCommand(
    Guid CustomerId,
    Stream Content,
    string? FileName,
    string? Purpose,
    bool AudioConsent) : IRequest<AttachmentResponse>;

public sealed class UploadAttachmentCommandHandler(
    IApplicationDbContext db,
    IAttachmentStorage storage,
    IAttachmentUrlSigner signer,
    AttachmentStorageOptions options,
    IDateTime clock) : IRequestHandler<UploadAttachmentCommand, AttachmentResponse>
{
    public async Task<AttachmentResponse> Handle(UploadAttachmentCommand command, CancellationToken ct)
    {
        if (!JourneyEnumText.TryParse<AttachmentPurpose>(command.Purpose, out var purpose))
            throw JourneyValidation.Fail("purpose",
                "purpose must be inspiration, photoReference, designReference, logo or voiceNote.");

        if (!storage.IsConfigured)
            throw new ServiceUnavailableException(ErrorCodes.StorageNotConfigured);

        if (purpose == AttachmentPurpose.VoiceNote && !command.AudioConsent)
            throw JourneyValidation.Fail("audioConsent", "Consent is required for a voice recording.");

        var maxBytes = purpose == AttachmentPurpose.VoiceNote ? options.MaxAudioBytes : options.MaxImageBytes;

        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await command.Content.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > maxBytes)
                throw new PayloadTooLargeException(ErrorCodes.AttachmentTooLarge);
            buffer.Write(chunk, 0, read);
        }

        var bytes = buffer.ToArray();
        if (bytes.Length == 0)
            throw JourneyValidation.Fail("file", "The file is empty.");

        var contentType = AttachmentContentInspector.Detect(bytes)
                          ?? throw new BadRequestException(ErrorCodes.AttachmentTypeNotAllowed);

        var isVoice = purpose == AttachmentPurpose.VoiceNote;
        if (isVoice == AttachmentContentInspector.IsImage(contentType))
            throw new BadRequestException(ErrorCodes.AttachmentTypeNotAllowed);

        var key = $"{command.CustomerId:N}/{Guid.NewGuid():N}{AttachmentContentInspector.Extension(contentType)}";
        await storage.WriteAsync(key, new MemoryStream(bytes), ct);

        var attachment = new Attachment
        {
            CustomerId = command.CustomerId,
            Purpose = purpose,
            Status = AttachmentStatus.Ready,
            ContentType = contentType,
            SizeBytes = bytes.Length,
            StorageKey = key,
            OriginalFileName = string.IsNullOrWhiteSpace(command.FileName)
                ? null
                : command.FileName.Trim()[..Math.Min(command.FileName.Trim().Length, 255)],
            CreatedAtUtc = clock.UtcNow
        };

        db.Attachments.Add(attachment);
        await db.SaveChangesAsync(ct);

        return AttachmentMapping.ToResponse(attachment, signer);
    }
}

public sealed record GetAttachmentQuery(Guid CustomerId, Guid AttachmentId) : IRequest<AttachmentResponse>;

public sealed class GetAttachmentQueryHandler(IApplicationDbContext db, IAttachmentUrlSigner signer)
    : IRequestHandler<GetAttachmentQuery, AttachmentResponse>
{
    public async Task<AttachmentResponse> Handle(GetAttachmentQuery request, CancellationToken ct)
    {
        var attachment = await db.Attachments
            .FirstOrDefaultAsync(a => a.Id == request.AttachmentId && a.CustomerId == request.CustomerId, ct)
            ?? throw new NotFoundException(ErrorCodes.AttachmentNotFound);

        return AttachmentMapping.ToResponse(attachment, signer);
    }
}

public sealed record DeleteAttachmentCommand(Guid CustomerId, Guid AttachmentId) : IRequest<Unit>;

public sealed class DeleteAttachmentCommandHandler(
    IApplicationDbContext db,
    IAttachmentStorage storage) : IRequestHandler<DeleteAttachmentCommand, Unit>
{
    public async Task<Unit> Handle(DeleteAttachmentCommand request, CancellationToken ct)
    {
        var attachment = await db.Attachments
            .FirstOrDefaultAsync(a => a.Id == request.AttachmentId && a.CustomerId == request.CustomerId, ct)
            ?? throw new NotFoundException(ErrorCodes.AttachmentNotFound);

        if (await db.AttachmentReferences.AnyAsync(r => r.AttachmentId == attachment.Id, ct))
            throw new ConflictException(ErrorCodes.AttachmentInUse);

        db.Attachments.Remove(attachment);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // The Restrict foreign key is the final guard against a concurrent submit.
            throw new ConflictException(ErrorCodes.AttachmentInUse);
        }

        try
        {
            await storage.DeleteAsync(attachment.StorageKey, ct);
        }
        catch
        {
            // Content cleanup is best effort; the row is already gone.
        }

        return Unit.Value;
    }
}

public sealed record GetMyInspirationsQuery(Guid CustomerId, int PageIndex, int PageSize)
    : IRequest<PaginatedResponse<AttachmentResponse>>;

public sealed class GetMyInspirationsQueryHandler(IApplicationDbContext db, IAttachmentUrlSigner signer)
    : IRequestHandler<GetMyInspirationsQuery, PaginatedResponse<AttachmentResponse>>
{
    public async Task<PaginatedResponse<AttachmentResponse>> Handle(GetMyInspirationsQuery request, CancellationToken ct)
    {
        var (pageIndex, pageSize) = JourneyPaging.Check(request.PageIndex, request.PageSize);

        var query = db.Attachments.Where(a =>
            a.CustomerId == request.CustomerId &&
            a.Purpose == AttachmentPurpose.Inspiration &&
            a.Status == AttachmentStatus.Ready);

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var data = rows.Select(a => AttachmentMapping.ToResponse(a, signer)).ToList();
        return new PaginatedResponse<AttachmentResponse>(pageIndex, pageSize, total, data);
    }
}

public sealed record AttachmentContent(Stream Content, string ContentType);

public sealed record GetAttachmentContentQuery(Guid AttachmentId, long Exp, string? Signature)
    : IRequest<AttachmentContent>;

public sealed class GetAttachmentContentQueryHandler(IApplicationDbContext db, IAttachmentStorage storage,
    IAttachmentUrlSigner signer) : IRequestHandler<GetAttachmentContentQuery, AttachmentContent>
{
    public async Task<AttachmentContent> Handle(GetAttachmentContentQuery request, CancellationToken ct)
    {
        if (!signer.Verify(request.AttachmentId, request.Exp, request.Signature))
            throw new ForbiddenException(ErrorCodes.Forbidden);

        var attachment = await db.Attachments.FirstOrDefaultAsync(a => a.Id == request.AttachmentId, ct)
                         ?? throw new NotFoundException(ErrorCodes.AttachmentNotFound);

        var stream = await storage.OpenReadAsync(attachment.StorageKey, ct)
                     ?? throw new NotFoundException(ErrorCodes.AttachmentNotFound);

        return new AttachmentContent(stream, attachment.ContentType);
    }
}
