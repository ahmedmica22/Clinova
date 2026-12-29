# Clinova repository structure

This is the target structure, not a request to create empty folders/files prematurely. Keep generated template-required files in their appropriate locations. Use one production .NET project/assembly for the web and API. The mobile workspace is separate.

## Immediately after extracting the handoff

```text
Clinova/
├── AGENTS.md
├── README.md
├── START_CODEX.txt
└── docs/
    ├── REQUIREMENTS.md
    ├── ARCHITECTURE.md
    ├── DATABASE.md
    ├── FOLDER_STRUCTURE.md
    ├── IMPLEMENTATION_PLAN.md
    ├── PROGRESS.md
    └── database/
        ├── Clinova_Complete_ERD_V1_1.pdf
        ├── Clinova_Entities_Data_Dictionary_V1_1.pdf
        └── Clinova_ERD_Source_V1_1.dbml
```

## Target repository after implementation

```text
Clinova/
├── AGENTS.md
├── README.md
├── START_CODEX.txt
├── .editorconfig
├── .gitignore
├── Clinova.sln
├── docs/
│   ├── REQUIREMENTS.md
│   ├── ARCHITECTURE.md
│   ├── DATABASE.md
│   ├── FOLDER_STRUCTURE.md
│   ├── IMPLEMENTATION_PLAN.md
│   ├── PROGRESS.md
│   └── database/
├── src/
│   └── Clinova/
│       ├── Clinova.csproj
│       ├── Program.cs
│       ├── appsettings.json
│       ├── appsettings.Development.json
│       ├── Properties/
│       ├── Domain/
│       │   ├── Entities/
│       │   ├── Enums/
│       │   ├── ValueObjects/
│       │   └── Exceptions/
│       ├── Application/
│       │   ├── Interfaces/
│       │   ├── Services/
│       │   ├── DTOs/
│       │   └── Mapping/
│       ├── Infrastructure/
│       │   ├── Persistence/
│       │   │   ├── ApplicationDbContext.cs
│       │   │   ├── Configurations/
│       │   │   ├── Migrations/
│       │   │   └── Seeding/
│       │   ├── Identity/
│       │   ├── Payments/
│       │   ├── Notifications/
│       │   ├── AI/
│       │   └── BackgroundServices/
│       ├── Presentation/
│       │   ├── Controllers/
│       │   ├── Hubs/
│       │   ├── Authorization/
│       │   └── Middleware/
│       ├── Components/
│       │   ├── App.razor
│       │   ├── Routes.razor
│       │   ├── _Imports.razor
│       │   ├── Layout/
│       │   ├── Pages/
│       │   │   ├── Account/
│       │   │   ├── Admin/
│       │   │   ├── Doctor/
│       │   │   └── Receptionist/
│       │   └── Shared/
│       ├── Extensions/
│       ├── Options/
│       └── wwwroot/
└── mobile/                      # React Native, created in Phase 11
    ├── package.json
    └── src/                     # feature-based organization as needed
```

An SDK-generated .slnx may be used instead of .sln only after reporting the template/SDK choice; keep one solution. A dedicated test project under tests/ can be proposed when needed; it is not a production assembly and requires the user's approval before creation. Keep framework-generated Identity account components/endpoints in the required location, even if it differs from the illustrative Account folder above. Do not create empty placeholders for phases not yet started.

## Official naming
- Product: Clinova; tagline: Connected Care. Simplified.
- Production application assembly: Clinova.dll; project: Clinova.csproj; root namespace: Clinova.
- Database name: ClinovaDb; DbContext: ApplicationDbContext.
- Namespaces: Clinova.Domain.Entities, Clinova.Application.Services, Clinova.Infrastructure.Persistence, Clinova.Presentation.Controllers.
- Web: Clinova Dashboard; patient app: Clinova. Suggested repository name: clinova.
