# Invoqs.API

## What this is

.NET 8 Web API, EF Core 9 against PostgreSQL, serving the Blazor Server client that lives
in the sibling `Invoqs` repo. A skip hire and waste management business in Cyprus; the UI
and all user-facing strings are Greek.

Three separate git repos, side by side in one folder:

- `Invoqs` - the Blazor Server client
- `Invoqs.API` - this one
- `Invoqs-Deployment` - compose files, deploy scripts, nginx config

`Documents/` in the parent folder holds per-feature records, one per feature
(`PAYSLIPS.md`, `RECEIPT_INVOICE_BALANCE.md`). It is not a git repo.

## Commands

```
dotnet tool restore                                   once per clone, see below
dotnet run                                            http://localhost:5126
dotnet build
dotnet test Invoqs.API.Tests/Invoqs.API.Tests.csproj
dotnet ef migrations add <Name>
```

`dotnet-ef` is pinned as a **local** tool in `.config/dotnet-tools.json` (8.0.11), not
installed globally. Any `dotnet ef` command fails with "Run 'dotnet tool restore' to make
the 'dotnet-ef' command available" until you run it once in this folder.

The test project lives inside this project's folder, so `Invoqs.API.csproj` excludes
`Invoqs.API.Tests/**` from its own globs. Keep that in mind when adding source folders.

## Adding a feature

Follow this chain in order. `CustomerStatement*` and `Payroll*` are the newest and
cleanest examples to copy from.

1. `Models/<Entity>.cs` - include the audit trio: `CreatedDate`, `UpdatedDate?`, `IsDeleted`
2. `Data/InvoqsDbContext.cs` - a `DbSet` plus a `// Configure <Entity> entity` block
3. `dotnet ef migrations add <Name>` - never applied at startup, see below
4. `DTOs/<Entity>DTO.cs`
5. `Mappings/MappingProfiles.cs` - one `Create<X>Mappings()` method, called from the ctor
6. `Validators/<X>Validators.cs`
7. `Interfaces/I<X>Service.cs` and `Services/<X>Service.cs`
8. `Extensions/ServiceCollectionExtensions.cs` under `AddBusinessServices()`, **not** `Program.cs`
9. `Controllers/<X>Controller.cs` - `[ApiController] [Route("api/[controller]")] [Authorize]`

## Conventions

- Money is `[Column(TypeName = "decimal(10,2)")]`. Percentage rates are `decimal(5,2)`.
- Soft delete everywhere: `IsDeleted` plus `HasQueryFilter(e => !e.IsDeleted)`.
- Foreign keys use `OnDelete(DeleteBehavior.Restrict)`.
- Enums stored with `HasConversion<int>()`.
- `CreatedDate` defaults to `CURRENT_TIMESTAMP` in the entity configuration.
- Controllers validate manually and return the field-level shape:
  `BadRequest(new { errors = result.Errors.Select(e => new { field = e.PropertyName, message = e.ErrorMessage }) })`
- Business refusals throw `InvalidOperationException` with a **Greek** message. The client
  pulls it out and shows it to the user verbatim, so write it for them, not for a log.
- Multi-step writes run inside `BeginTransactionAsync`.
- Deleting a parent that has children is refused rather than cascaded. An employee with
  payslips, or a customer with invoices, is marked inactive instead.

## Migrations are applied by hand

Nothing in this project runs migrations. Not `Program.cs`, not the Dockerfile entrypoint,
not the deploy scripts, not any of the GitHub workflows. Deploying code does not create
tables, and new endpoints will 500 against a database that lacks them.

Apply per database, from this folder, before deploying the code:

```
dotnet ef database update --connection "Host=...;Port=...;Database=...;Username=...;Password=..."
```

Postgres ports: staging **5433**, prod **5432**. The full checklist for a change that adds
a migration, in order:

1. Apply to the staging database
2. Merge to `staging`, which auto-deploys
3. Test on staging
4. Apply to the prod database
5. Run the Deploy to Production workflow, API before client

Migration first, code second, each environment. `Documents/payroll-migration.sql` is an idempotent script of every migration
if you would rather run SQL directly.

## Gotchas

- **Npgsql and DateTime.** It rejects `DateTime` with `Kind=Unspecified` against
  `timestamp with time zone`, which is what a plain date off the wire arrives as. Call
  `.ToUniversalTime()` on incoming dates before saving.
- **Fonts in the container.** `PdfService` asks for Arial, and the aspnet runtime image
  ships no fonts, so QuestPDF silently falls back to its bundled Lato, which has no Greek
  glyphs. The Dockerfile installs `fonts-liberation` and `fontconfig`; fontconfig aliases
  Arial to Liberation Sans. Do not remove that layer.
- **Rounding.** Most of the codebase uses bare `Math.Round`, which is banker's rounding.
  Payroll deliberately uses `MidpointRounding.AwayFromZero`. Match the surrounding code,
  and be explicit in anything that computes money.
- **Docker builds.** The Dockerfile has no separate `dotnet build` step on purpose;
  `dotnet publish` compiles on its own and building twice doubled deploy time.
