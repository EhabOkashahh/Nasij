# Backend data-access architecture (Specification + Generic Repository + Unit of Work)

All write-side reads and writes go through a single, predictable data-access stack:

```
Controller
  → MediatR handler
    → IUnitOfWork
      → IGenericRepository<TKey, TEntity>
        → SpecificationsEvaluator
          → EF Core (WriteDbContext)
            → PostgreSQL
```

CQRS and MediatR are unchanged. Only the persistence seam inside handlers changed.

---

## Building blocks

| File | Purpose |
|---|---|
| `Domain/Contracts/ISpecifications.cs` | Read-only query description: criteria, order steps, includes, paging. |
| `Domain/Contracts/OrderDescriptor.cs` | One sort step (`LambdaExpression` key + `Descending`). Keeps the real CLR key type so `Guid`/`DateTime` order without a `Convert`-to-`object` node. |
| `Domain/Contracts/IGenericRepository.cs` | Read/write gateway (see API below). |
| `Domain/Contracts/IUnitOfWork.cs` | Caches one repository per entity type and exposes `SaveChangesAsync`. |
| `Application/Specifications/Specifications.cs` | Fluent builder: `OrderBy`, `OrderByDescending`, `ThenBy`, `ThenByDescending`, `AddInclude`, `ApplyPagination(pageIndex, pageSize)`. |
| `Application/Specifications/SpecificationExtensions.cs` | Pure `And`/`Or` composition (returns a new specification; operands are never mutated). Also combines raw predicates. |
| `Infrastructure/Persistence/SpecificationsEvaluator.cs` | Applies the right subset of the specification for each operation. |
| `Infrastructure/Persistence/Repositories/GenericRepository.cs` | EF Core implementation. |
| `Infrastructure/Persistence/UnitOfWork.cs` | Scoped change tracker + repository cache. |

Repositories are registered through `services.AddScoped<IUnitOfWork, UnitOfWork>()` in
`Infrastructure/DependencyInjection.cs`; handlers receive `IUnitOfWork` only.

---

## Repository API and its guarantees

| Method | Applied | Never applied |
|---|---|---|
| `BuildQuery(spec, asNoTracking = true)` | criteria, ordering, includes | **paging** |
| `GetAllAsync(spec, ct, changeTracker)` | criteria, ordering, paging, includes | — |
| `GetAsync(spec, ct, changeTracker)` | criteria, ordering, **includes** | **paging** |
| `GetFirstOrDefaultAsync(spec, ct, changeTracker)` | criteria, ordering | **includes**, **paging** |
| `GetByIdAsync(id, ct, changeTracker)` | primary-key filter | includes, paging |
| `GetCountAsync(spec, ct)` | criteria only | paging, ordering, includes |
| `ExistsAsync(spec, ct)` | criteria only | paging, ordering, includes |
| `AddAsync` / `AddRangeAsync` | stages inserts | — |
| `Update(entity)` | marks modified | — |
| `Delete(entity)` | removes a materialised entity directly (no extra `Find`) | — |
| `Delete(key)` | loads then removes (for callers that only have a key) | — |
| `DeleteRange(entities)` | removes many | — |

### `GetAsync` vs `GetFirstOrDefaultAsync`

They deliberately differ in one observable way:

* `GetAsync` **eager-loads includes** (criteria → ordering → includes). Use it when the
  response needs related data.
* `GetFirstOrDefaultAsync` **never loads includes** (criteria → ordering). Use it for a
  lightweight single-row lookup that only needs the entity itself.

**Both never apply `Skip`/`Take`.** A paged specification handed to either method still
returns its row; pagination is only honoured by `GetAllAsync` and explicit `BuildQuery`
callers. This is covered by `GetAsync_AppliesIncludes_ButNeverPaging` and
`GetFirstOrDefaultAsync_NeverAppliesPagingOrIncludes` in
`tests/NasijGradProject.Tests/Specifications/SpecificationTests.cs`.

### Counts and existence

`GetCountAsync` and `ExistsAsync` apply **criteria only**. Ordering, includes and
`Skip`/`Take` can never change a total or an existence answer. This fixes the previous
implementation, which counted a paged query.

---

## Writing a specification

```csharp
public sealed class DesignByIdSpec : Specifications<Guid, Design>
{
    public DesignByIdSpec(Guid designId, Guid designerId)
        : base(x => x.Id == designId && x.DesignerId == designerId)
    {
        AddInclude(query => query.Include(x => x.Revisions)); // nested: ThenInclude(...)
        OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id);        // deterministic tie-breaker
        // ApplyPagination(pageIndex, pageSize) only for list reads
    }
}
```

* Multiple sort steps are applied in order (`OrderBy` → `ThenBy…`); always add a unique
  tie-breaker for stable pages and cursors.
* Multiple and nested includes are supported:
  `AddInclude(q => q.Include(x => x.Revisions).ThenInclude(r => r.TechPacks))`.
* Composition:

```csharp
var active = new Specifications<Guid, Design>(x => x.Status == DesignStatus.Active);
var owned = new Specifications<Guid, Design>(x => x.DesignerId == designerId);

var either = active.Or(owned);   // new specification
var both = active.And(owned);    // new specification
```

Composition copies criteria, orderings and includes, and keeps paging from the left
operand only. The operands themselves are untouched.

---

## Handlers migrated in this refactor

**22 DB-touching handlers** now use `IUnitOfWork` + specifications:

* **Designs (12):** `CreateDesign`, `AddDesignRevision`, `ArchiveDesign`,
  `UpdateDesign`, `GenerateDesignTechPack`, `GenerateDesignFabricEstimate`,
  `GetDesign`, `GetDesigns`, `GetDesignRevision`, `GetDesignRevisions`,
  `GetDesignTechPacks`, `GetDesignFabricEstimates`.
* **Discovery (3):** `GetCustomerHome`, `GetPublicCreations`, `GetPublicDesigners`.
* **Auth (7):** `RegisterUser`, `ForgotPassword`, `ResendVerification`, `LoginUser`,
  `VerifyEmail`, `VerifyResetOtp`, `ResetPassword`.

### Deliberate exceptions / untouched code

* `RegisterUser` also keeps `IApplicationDbContext`: ASP.NET Identity's `Roles` and
  `UserRoles` are `IdentityRole<Guid>` / `IdentityUserRole<Guid>`, not
  `BaseEntity<TKey>`, so the generic repository cannot serve them. This is the single
  sanctioned dual-injection and is documented on the handler.
* `GetCurrentUser` stays on `IApplicationReadDbContext` (read side, no change).
* **16 AI handlers** (`INasijAiClient`) are untouched — they do not own relational
  query logic.
* No schema, migration, endpoint, authorization or response-shape changes.

### Discovery keyset pagination

`GetPublicCreations` and `GetPublicDesigners` keep their exact keyset/cursor logic.
`BuildQuery(spec)` supplies criteria + ordering + includes **without paging**; the
handlers still own the `Take(batchSize)` loop and the `next` probe, so cursor semantics
and deduplication are unchanged.

---

## Tests

`tests/NasijGradProject.Tests/Specifications/SpecificationTests.cs` covers:

* count/existence ignoring paging and includes,
* `GetAllAsync` honouring paging,
* `BuildQuery` never paging,
* `GetAsync` including relations but not paging,
* `GetFirstOrDefaultAsync` neither paging nor including,
* multi-step deterministic ordering,
* `And`/`Or` composition without mutating operands,
* nested includes,
* `Delete(entity)` on a detached, already-materialised entity.
