# Clinova repository structure

This describes the repository as it is. There is one production .NET project and assembly for the
web and the API; the patient app is a separate workspace. Add a folder only when something needs it.

```text
Clinova/
├── AGENTS.md                    # engineering rules
├── README.md
├── Clinova.sln
├── global.json                  # .NET SDK version
├── .editorconfig
├── .gitignore
├── .config/dotnet-tools.json    # the EF Core command-line tool
├── docs/                        # requirements, architecture, database, plan, progress, limits
│   └── database/                # ERD and data dictionary (PDF), editable DBML
├── src/Clinova/
│   ├── Program.cs               # composition root
│   ├── SharedText.cs            # key type of the shared translations
│   ├── appsettings*.json
│   ├── Properties/
│   ├── Extensions/              # service and middleware registration
│   ├── Domain/
│   │   ├── ClinicTime.cs
│   │   ├── Entities/
│   │   └── Enums/
│   ├── Application/
│   │   ├── Common/              # access checks and rules shared by the services
│   │   ├── DTOs/
│   │   ├── Interfaces/          # ports that Infrastructure and Presentation implement
│   │   └── Services/            # use cases
│   ├── Infrastructure/
│   │   ├── Identity/            # accounts, sign-in, tokens
│   │   ├── Notifications/       # mock push sender and the delivery worker
│   │   ├── Payments/            # mock gateway
│   │   ├── Persistence/         # DbContext, Configurations/, Migrations/, Seeding/
│   │   └── Storage/             # protected uploads
│   ├── Presentation/
│   │   ├── Controllers/         # REST API and the management form posts
│   │   └── LiveUpdates/         # in-process refresh of management screens
│   ├── Components/              # Blazor management web
│   │   ├── App.razor, Routes.razor, _Imports.razor
│   │   ├── Layout/
│   │   ├── Dialogs/
│   │   ├── Records/             # medical record card
│   │   ├── Shared/              # reusable components and UI helpers
│   │   └── Pages/               # Admin/, Dashboard/, Doctor/, Staff/ and the single pages
│   ├── Resources/               # Arabic translations
│   └── wwwroot/                 # styles, icon and theme script
└── mobile/                      # Expo (React Native) patient app
    ├── app.json, package.json, tsconfig.json
    ├── assets/                  # app icons
    └── src/
        ├── app/                 # screens; every file is an Expo Router route
        ├── features/            # account, appointments, booking, notifications, push, records, session
        ├── components/          # shared UI, theme and hooks
        ├── api/                 # HTTP client, tokens and server types
        ├── i18n/                # English and Arabic
        └── format.ts            # dates and times
```

Local, ignored folders (`.local/` verification scripts, `bin/`, `obj/`, `App_Data/` uploads,
`node_modules/`, `.expo/`) are not part of the repository.

A test project under `tests/` can be proposed when needed; it is not a production assembly and
requires the user's approval before creation.

## Official naming
- Product: Clinova; tagline: Connected Care. Simplified.
- Production application assembly: Clinova.dll; project: Clinova.csproj; root namespace: Clinova.
- Database name: ClinovaDb; DbContext: ApplicationDbContext.
- Namespaces: Clinova.Domain.Entities, Clinova.Application.Services, Clinova.Infrastructure.Persistence, Clinova.Presentation.Controllers.
- Web: Clinova Dashboard; patient app: Clinova. Suggested repository name: clinova.
