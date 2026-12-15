using MediatR;
using Microsoft.EntityFrameworkCore;
using NasijGradProject.Application.Common.Interfaces;
using NasijGradProject.Application.Common.Models.Journey;
using NasijGradProject.Application.Features.Journey.Common;
using NasijGradProject.Domain.Design;
using NasijGradProject.Domain.Entities;
using NasijGradProject.Domain.Enums;
using NasijGradProject.Domain.Exceptions;
using NasijGradProject.Domain.Interfaces;
using NasijGradProject.Domain.Localization;

namespace NasijGradProject.Application.Features.Journey.Measurements;

internal static class MeasurementProfileMapping
{
    public static MeasurementProfileResponse ToResponse(MeasurementProfile p) => new(
        JourneyEnumText.ToApi(p.Method),
        p.Unit is null ? null : JourneyEnumText.ToApi(p.Unit.Value),
        p.Garment,
        p.Chest, p.Waist, p.Shoulder, p.Arm, p.Hips, p.Height,
        p.UpdatedAtUtc ?? p.CreatedAtUtc);

    public static void ValidateRange(string field, decimal? value, string unit)
    {
        if (value is null) return;
        var isBody = field is "chest" or "waist" or "hips" or "height";
        var (min, max) = unit == "cm"
            ? (isBody ? 20m : 5m, isBody ? 250m : 150m)
            : (isBody ? 8m : 2m, isBody ? 100m : 60m);

        if (value < min || value > max)
            throw JourneyValidation.Fail(field, $"{field} is outside the plausible range for {unit} ({min}-{max}).");
    }
}

public sealed record GetMeasurementsQuery(Guid CustomerId) : IRequest<MeasurementProfileResponse>;

public sealed class GetMeasurementsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetMeasurementsQuery, MeasurementProfileResponse>
{
    public async Task<MeasurementProfileResponse> Handle(GetMeasurementsQuery request, CancellationToken ct)
    {
        var profile = await db.MeasurementProfiles
            .FirstOrDefaultAsync(p => p.CustomerId == request.CustomerId, ct)
            ?? throw new NotFoundException(ErrorCodes.MeasurementProfileNotFound);

        return MeasurementProfileMapping.ToResponse(profile);
    }
}

public sealed record SaveMeasurementsCommand(Guid CustomerId, MeasurementProfileRequest Request)
    : IRequest<MeasurementProfileResponse>;

public sealed class SaveMeasurementsCommandHandler(IApplicationDbContext db, IDateTime clock)
    : IRequestHandler<SaveMeasurementsCommand, MeasurementProfileResponse>
{
    public async Task<MeasurementProfileResponse> Handle(SaveMeasurementsCommand command, CancellationToken ct)
    {
        var request = command.Request;

        if (!JourneyEnumText.TryParse<MeasurementProfileMethod>(request.Method, out var method))
            throw JourneyValidation.Fail("method", "method must be guided or deferred.");

        SizingUnit? unit = null;
        if (request.Unit is not null)
        {
            if (!JourneyEnumText.TryParse<SizingUnit>(request.Unit, out var parsedUnit))
                throw JourneyValidation.Fail("unit", "unit must be cm or in.");
            unit = parsedUnit;
        }

        if (request.Garment is not null && !JourneyCatalog.IsGarment(request.Garment))
            throw JourneyValidation.Fail("garment", "garment must be blazer, dress or shirt.");

        var hasValues = request.Chest is not null || request.Waist is not null || request.Shoulder is not null ||
                        request.Arm is not null || request.Hips is not null || request.Height is not null;

        if (hasValues && unit is null)
            throw JourneyValidation.Fail("unit", "unit is required when measurements are provided.");

        if (method == MeasurementProfileMethod.Guided)
        {
            if (JourneyCatalog.IsShirt(request.Garment))
                throw new BadRequestException(ErrorCodes.ShirtSizingRequiresApproval);
            if (request.Garment is null)
                throw JourneyValidation.Fail("garment", "garment is required for guided measurements.");
            if (unit is null)
                throw JourneyValidation.Fail("unit", "unit is required for guided measurements.");

            var required = JourneyCatalog.RequiredMeasurementFields[request.Garment];
            foreach (var field in required)
            {
                var value = field switch
                {
                    "chest" => request.Chest,
                    "waist" => request.Waist,
                    "shoulder" => request.Shoulder,
                    "arm" => request.Arm,
                    "hips" => request.Hips,
                    "height" => request.Height,
                    _ => null
                };
                if (value is null)
                    throw JourneyValidation.Fail(field, $"{field} is required for guided measurements.");
            }
        }
        else if (hasValues && JourneyCatalog.IsShirt(request.Garment))
        {
            throw new BadRequestException(ErrorCodes.ShirtSizingRequiresApproval);
        }

        var unitText = JourneyEnumText.ToApi(unit ?? SizingUnit.Cm);
        if (hasValues)
        {
            MeasurementProfileMapping.ValidateRange("chest", request.Chest, unitText);
            MeasurementProfileMapping.ValidateRange("waist", request.Waist, unitText);
            MeasurementProfileMapping.ValidateRange("shoulder", request.Shoulder, unitText);
            MeasurementProfileMapping.ValidateRange("arm", request.Arm, unitText);
            MeasurementProfileMapping.ValidateRange("hips", request.Hips, unitText);
            MeasurementProfileMapping.ValidateRange("height", request.Height, unitText);
        }

        var profile = await db.MeasurementProfiles
            .FirstOrDefaultAsync(p => p.CustomerId == command.CustomerId, ct);

        if (profile is null)
        {
            profile = new MeasurementProfile
            {
                CustomerId = command.CustomerId,
                CreatedAtUtc = clock.UtcNow
            };
            db.MeasurementProfiles.Add(profile);
        }

        profile.Method = method;
        profile.Unit = unit;
        profile.Garment = request.Garment;
        profile.Chest = request.Chest;
        profile.Waist = request.Waist;
        profile.Shoulder = request.Shoulder;
        profile.Arm = request.Arm;
        profile.Hips = request.Hips;
        profile.Height = request.Height;

        await db.SaveChangesAsync(ct);
        return MeasurementProfileMapping.ToResponse(profile);
    }
}

public sealed record DeleteMeasurementsCommand(Guid CustomerId) : IRequest<Unit>;

public sealed class DeleteMeasurementsCommandHandler(IApplicationDbContext db)
    : IRequestHandler<DeleteMeasurementsCommand, Unit>
{
    public async Task<Unit> Handle(DeleteMeasurementsCommand request, CancellationToken ct)
    {
        var profile = await db.MeasurementProfiles
            .FirstOrDefaultAsync(p => p.CustomerId == request.CustomerId, ct);

        if (profile is not null)
        {
            db.MeasurementProfiles.Remove(profile);
            await db.SaveChangesAsync(ct);
        }

        return Unit.Value;
    }
}
