# MediCare Solution Audit

**Audit scope:** `MediCare.Data`, `MediCare.Services`, `MediCare.Web`, and the separately present `MediCare.Tests` folder. This is a source/configuration audit; external service delivery, live database state, and deployed runtime behavior were not exercised. No application code was changed for this audit.

## Executive Summary

- The solution file contains three projects: `MediCare.Data`, `MediCare.Services`, and `MediCare.Web`, all targeting .NET 9. `MediCare.Tests` exists on disk but is not listed in `MediCare.slnx`.
- All six MVC controllers in `MediCare.Web/Controllers` were reviewed. **None injects or references `MediCareDbContext`, `DbContext`, `IUnitOfWork`, or `IGenericRepository` directly.** Data access is performed in Services for MVC flows. However, the Identity `RegisterModel` Razor Page directly injects `MediCareDbContext`, so the strict Web-to-Services boundary is not universal across the Web project.
- Service contracts and implementations are registered in `Program.cs`; generic repository, Unit of Work, SignalR, and the typed AI HttpClient are also registered.
- Core role workflows and FullCalendar, SignalR, and Gemini/fallback AI are present in source. Gemini credentials are an empty placeholder, so the external integration is not enabled by checked-in configuration.
- The full solution build succeeded during this audit with no compiler warnings shown in the captured build output.
- Important follow-ups include an incorrectly placed booking preselection script block, missing anti-forgery protection on two MVC POST actions, public static medical-record uploads without visible validation/size restrictions, inconsistent demo/model seeds, and an out-of-sync login test.

## 1. Solution and Project Inventory

### Solution

`MediCare.slnx` lists:

1. `MediCare.Data/MediCare.Data.csproj`
2. `MediCare.Services/MediCare.Services.csproj`
3. `MediCare.Web/MediCare.Web.csproj`

A `MediCare.Tests` directory and test project are present in the repository, but the project is not included in the solution file.

### MediCare.Data

Key folders/classes:

- `Entities/`
  - `ApplicationUser` — Identity user extending `IdentityUser`, with `NationalId`.
  - `Appointment` and `AppointmentStatus` — appointment fields/status enum.
  - `Doctor` — Identity user ID, name, specialization ID, fee/image fields, appointments navigation.
  - `Patient` — Identity user ID, name, birth date, history/allergies, appointments navigation.
  - `MedicalRecord` — patient/doctor IDs, file name/path, description, upload date.
  - `MedicalSpecialization` — name and description.
- `Repositories/IGenericRepository.cs`, `GenericRepository.cs` — generic list/find/add/update/delete repository.
- `UnitOfWork/IUnitOfWork.cs`, `UnitOfWork.cs` — entity repositories, Identity-user lookup, and save operation.
- `MediCareDbContext.cs` — Identity EF context, DbSets, model relationships and model-managed seed data.
- `Migrations/` — initial schema, appointment validation, medical records, National ID, and model snapshot/designer files.
- `Class1.cs` — placeholder class file.

### MediCare.Services

Service contracts and implementations:

| Contract | Implementation | Responsibility observed |
|---|---|---|
| `IDoctorService` | `DoctorService` | Lists doctors. |
| `IAppointmentService` | `AppointmentService` | Specializations, doctors, available slots, booking, status update, and cancellation. |
| `IDashboardService` | `DashboardService` | Doctor/patient dashboards and Doctor calendar events. |
| `IAdminService` | `AdminService` | Admin statistics, specializations, user management, FK-linked deletion checks. |
| `IMedicalRecordService` | `MedicalRecordService` | Resolves upload target, saves and lists records. |
| `IAiAssistantService` | `AiAssistantService` | Gemini request, specialization/doctor context, fallback triage. |

Additional key files include service DTO/model files (`AdminServiceModels.cs`, `AppointmentServiceModels.cs`, `DashboardServiceModels.cs`, `MedicalRecordServiceModels.cs`, `AiAssistantServiceModels.cs`) and `Class1.cs` placeholder.

### MediCare.Web

Key folders/classes:

- `Controllers/`: `AdminController`, `AiAssistantController`, `AppointmentController`, `DashboardController`, `HomeController`, `MedicalRecordsController`.
- `Hubs/NotificationHub.cs` — authorized SignalR hub.
- `Areas/Identity/Pages/Account/` — scaffolded Identity pages for registration, login, logout, confirmation, password recovery, account management, 2FA and related workflows.
- `Views/`: Home, Admin, Appointment, Dashboard, MedicalRecords and Shared Razor views/layouts.
- `Models/`: admin user view models and error view model.
- `DbSeeder.cs` — startup role/profile/demo-data seeding.
- `Program.cs` — DI and HTTP pipeline.
- `wwwroot/`: CSS/JS, Bootstrap/jQuery validation libraries, uploaded record files and `sample-record.pdf`.
- `Properties/launchSettings.json`, `appsettings.json`, `appsettings.Development.json`.

## 2. N-Tier Architecture and Dependency Injection

### Controller audit

The complete MVC controller list and data-boundary result:

| Controller | Main injected collaborators | Direct `MediCareDbContext`/repository/UoW reference? |
|---|---|---|
| `AdminController` | `IAdminService` | No |
| `AiAssistantController` | `IAiAssistantService` | No |
| `AppointmentController` | `IAppointmentService`, `UserManager<ApplicationUser>`, `IHubContext<NotificationHub>` | No |
| `DashboardController` | `IDashboardService`, `UserManager<ApplicationUser>` | No |
| `HomeController` | `ILogger<HomeController>` | No |
| `MedicalRecordsController` | `IMedicalRecordService`, `UserManager<ApplicationUser>`, `IWebHostEnvironment` | No |

**MVC controller finding:** No MVC controller directly injects or references `MediCareDbContext`, `DbContext`, `IUnitOfWork`, or `IGenericRepository`.

**Boundary caveat:** `Areas/Identity/Pages/Account/Register.cshtml.cs` (`RegisterModel`) directly injects `MediCareDbContext` and directly adds Doctor/Patient profiles and queries specializations. If the architecture rule covers all Web endpoints/Razor Pages (not only MVC controllers), this is an exception that should be moved behind a service.

### Data interfaces

- `IGenericRepository<T>` — `GetAllAsync`, `GetByIdAsync`, `AddAsync`, `Update`, `Delete`.
- `IUnitOfWork` — repositories for Doctor, Patient, Appointment, MedicalRecord and MedicalSpecialization; `GetApplicationUserByIdAsync`; `SaveAsync`.
- `GenericRepository<T>` and `UnitOfWork` implement the respective contracts.

### DI registrations in `MediCare.Web/Program.cs`

Verified registrations:

- `IDoctorService` → `DoctorService` (scoped)
- `IAppointmentService` → `AppointmentService` (scoped)
- `IDashboardService` → `DashboardService` (scoped)
- `IAdminService` → `AdminService` (scoped)
- `IMedicalRecordService` → `MedicalRecordService` (scoped)
- `IAiAssistantService` → `AiAssistantService` using `AddHttpClient`
- `IGenericRepository<>` → `GenericRepository<>` (scoped)
- `IUnitOfWork` → `UnitOfWork` (scoped)
- EF Core `MediCareDbContext`, ASP.NET Core Identity, MVC controllers/views, and SignalR are registered.

**Architecture note:** `AdminService`, `DashboardService`, `MedicalRecordService`, `DoctorService`, and `DbSeeder` use `MediCareDbContext` directly inside their respective non-controller layers. `AppointmentService` uses the Unit of Work. This is compatible with a Web → Services → Data layering rule, but not a requirement that every service must use repositories/UoW.

## 3. Database Model and Seeding

### Entities and relationships

- ASP.NET Core Identity entities are persisted through `IdentityDbContext<ApplicationUser>` (`AspNetUsers`, roles and related Identity tables).
- `Doctor.SpecializationId` → `MedicalSpecialization.Id`: configured as required relationship with `DeleteBehavior.Restrict`.
- `Appointment.DoctorId` → `Doctor.Id`: configured with `DeleteBehavior.Restrict`.
- `Appointment.PatientId` → `Patient.Id`: configured with `DeleteBehavior.Restrict`.
- `Doctor.Appointments` and `Patient.Appointments` are collection navigations for their appointment relationships.
- `Doctor.UserId` and `Patient.UserId` hold Identity IDs in profile data, but the inspected model configuration does not configure explicit Identity-user navigation/FK relationships.
- `MedicalRecord` has required integer `PatientId` and `DoctorId` fields, but its entity has no navigation properties and the inspected `OnModelCreating` does not configure its relationships. The `AddMedicalRecords` migration creates the table without foreign-key constraints. Treat record linkage as application-level IDs rather than DB-enforced FKs in the current schema.
- `MedicalSpecialization` maps to the singular table name `MedicalSpecialization` in current model configuration; migration history contains earlier naming changes.

### Seeder behavior and idempotence

`DbSeeder.SeedAsync` runs from `Program.cs` at application startup. It:

- Ensures `Admin`, `Doctor`, and `Patient` roles exist.
- Ensures five specializations exist by case-insensitive name: Cardiology, Orthopedics, Pediatrics, Internal Medicine, Dermatology.
- Conditionally seeds the demo Admin, six Doctors, eight Patients, their profiles, 16 appointment examples, and medical-record rows pointing at `/uploads/records/sample-record.pdf`.
- Uses `RoleExistsAsync`, user lookup, profile existence checks, appointment matching checks, and existing sample-record checks to avoid duplicate inserts. Password/role/profile maintenance also has idempotent paths.
- Gates demo users/data on `IsDemoDatabaseAsync`; if existing user emails are not all within the demo-email set, demo profile/appointment/record seeding returns early. Roles and missing specializations are processed before this gate.

**Idempotence verdict:** The seed operations are designed to be idempotent for demo data, subject to the email gate and their identity/matching checks.

**Seed consistency risk:** `MediCareDbContext.OnModelCreating` has model-managed specialization and Identity seed rows which do not fully match `DbSeeder` (for example, model data includes Neurology while the runtime seeder includes Internal Medicine). `Program.cs` suppresses `RelationalEventId.PendingModelChangesWarning`; review the migration/model seed drift and confirm intended deployed contents.

## 4. Implemented Features by Role

### Public / Authentication

- Public Home and Privacy MVC actions/views exist.
- ASP.NET Core Identity Razor Pages provide registration, login, logout, account management, confirmation/recovery, and related default account flows.
- Registration collects email, first/last name, password, role, National ID and Doctor specialization; Doctor specialization is checked against current options. National ID has a required exact-length annotation, and Admin service update validates 14 digits and uniqueness. The registration page itself does not visibly perform the digit-only/duplicate National ID checks before account/profile creation.
- Login uses Identity `PasswordSignInAsync`, but `lockoutOnFailure` is explicitly `false` in the inspected handler.
- Shared layout provides a responsive Bootstrap navbar and layouts. Current page includes a SignalR notifications toast for authenticated users; the patient AI widget is conditional on the Patient role.

### Admin

- Dashboard shows Doctor, Patient and Appointment counts and an all-appointments table.
- Specializations page lists specializations and posts an add action.
- Users page lists Doctor and Patient profiles with edit/delete links.
- Edit path updates name/National ID and Doctor specialization or Patient date of birth.
- Delete path checks appointments/medical records and returns `LinkedRecords`; it uses a transaction and catches FK update failure. Database restrict relationships also protect Doctor/Patient appointment deletion and Doctor specialization deletion.
- Admin controller has class-level `[Authorize(Roles = "Admin")]`.

### Doctor

- Dashboard lists appointments with patient details and scheduled appointment Complete/Cancel forms.
- Calendar/Table tabs are present. FullCalendar v6.1.15 loads month/week/day views and opens an appointment details modal.
- Doctor can update status through role-protected POST actions.
- Medical-record upload screen is accessible to Doctor and Admin and associates the upload with the authenticated Doctor.

### Patient

- Dashboard shows appointments and record links.
- Booking filters Doctor choices by selected specialization and loads 30-minute slots from 09:00 through 16:30 (date constrained to non-past in slot service). Booking checks past dates and appointment conflicts.
- Patient can cancel scheduled appointments that have not passed; server-side service additionally checks ownership and status.
- Medical-record file paths are linked from the dashboard for view/download.
- Patient-only AI assistant can suggest a specialization and present a booking link.

## 5. Advanced Integrations Status

### FullCalendar.js

- Doctor-authorized GET endpoint: `DashboardController.GetDoctorCalendarEvents()`.
- Service query in `DashboardService.GetDoctorCalendarEventsAsync` scopes events to the logged-in Doctor, includes Patient, and maps appointment ID/title/start/end/status/notes/color (30-minute duration).
- Doctor view initializes FullCalendar 6.1.15 with `dayGridMonth`, `timeGridWeek`, and `timeGridDay`, 08:00–18:00 visible time range, dynamic event URL, and an event-click Bootstrap modal.
- **Status:** Implemented in source. Runtime CDN availability was not tested.

### SignalR

- `[Authorize] NotificationHub` is registered with `AddSignalR()` and mapped at `/notificationHub`; authentication runs before authorization.
- `AppointmentController` sends `ReceiveNotification` through `Clients.User(...)` after successful patient booking/cancellation and Doctor status update.
- Authenticated shared layout loads SignalR JS 8.0.7, connects to the hub, renders Bootstrap toasts, and invokes `window.doctorCalendar.refetchEvents()` when present.
- **Status:** Server and client hooks are present. Live multi-client delivery was not exercised.

### AI Health Assistant

- `IAiAssistantService` and `AiAssistantService` are registered with `AddHttpClient`.
- Service reads real specialization/Doctor lists through `IUnitOfWork`, includes these in Gemini prompt context, and calls Gemini `generateContent` when `AiSettings:GeminiApiKey` is configured.
- API/config/parse failures in the handled exception set or non-success HTTP responses fall back to keyword routing. Recommendations are reconciled to real DB specialization names and only matching real Doctors are returned.
- Patient-authorized `POST /AiAssistant/Ask`, response disclaimer, responsive Patient-only floating widget, quick prompts, typing state and safe text rendering exist.
- Booking link uses `/Appointment/Book?specializationId=...` and the GET action accepts the optional ID.
- **Status:** Implemented, but Gemini is not enabled in checked-in config (key is empty); keyword fallback is the configured default behavior.
- **Known issue:** `Book.cshtml` places its preselected-specialization initialization inside the asynchronous `specializationSelect` change handler rather than after registering that handler. With the normal query-string preselection, the change event may never be dispatched, so the Doctor dropdown may remain unloaded. This source ordering should be corrected and re-tested.

## 6. Gap Analysis: Missing, Incomplete, or Risky

### High priority

1. **Medical record files are public static assets.** Upload writes to `wwwroot/uploads/records` and Patient views link directly to the file path. No access-controlled download action is present in the inspected controller; any person who obtains a URL may access the file. The upload action checks only non-empty file and has no visible extension/content-type/size allowlist or request-size limit. This is a sensitive medical-data exposure and file-upload hardening risk.
2. **Anti-forgery coverage is incomplete.** `AdminController.AddSpecialization` is `[HttpPost]` but has no `[ValidateAntiForgeryToken]`. `AiAssistantController.Ask` is a cookie-authenticated Patient POST without an anti-forgery attribute/token mechanism. Other inspected MVC mutation POSTs (appointment book/status/cancel, Admin edit/delete, medical-record upload) do have `[ValidateAntiForgeryToken]`.
3. **AI booking preselection has a script-ordering defect** as described above; the automatic specialization change dispatch is nested inside the change handler.

### Medium priority

4. **National ID registration checks are weaker than update checks.** `RegisterModel.InputModel.NationalId` requires a 14-character string but has no digit-only pattern; the inspected registration flow does not check uniqueness before account creation. Admin update enforces 14 digits and uniqueness.
5. **Gemini credentials are unconfigured.** `AiSettings:GeminiApiKey` is empty in `appsettings.json`; the assistant uses its keyword fallback unless a key is provided via secure deployment configuration/environment variables. Do not store production secrets in checked-in settings.
6. **Registration still accesses DbContext directly in a Razor Page.** Controllers meet the audited rule, but a repository-wide strict Web/Data boundary would need to move registration profile/specialization persistence into Services.
7. **Model seeding and runtime seeding differ.** `MediCareDbContext` model data and `DbSeeder` use different specialization sets/table configuration history; pending model changes warning suppression may hide drift. Reconcile model seed data and migrations.
8. **Availability/booking checks are susceptible to concurrency races.** Booking checks for conflicts in application code before insert; no unique constraint or transaction/locking is visible to prevent two simultaneous bookings of the same Doctor/time.
9. **Demo credentials are hard-coded in `DbSeeder`.** They are useful for a demo but should not ship enabled in production. Startup seeding and `IsDemoDatabaseAsync` should be carefully assessed against real database contents.
10. **AI request hardening.** Endpoint has no visible rate limit; prompt includes raw user input; Gemini API key is placed in the URL query string; a narrow exception filter may not fall back for every possible unexpected exception. Apply appropriate rate limits, secure logging/redaction, and robust provider-error handling before production.
12. **SignalR notifications are sent after persistence by the controller.** Hub delivery errors are not visibly caught; a messaging failure could interrupt the redirect response after the appointment mutation already committed.
13. **Identity configuration:** `RequireConfirmedAccount = false`; login has `lockoutOnFailure: false`. Evaluate confirmation and brute-force/lockout policies for production.
14. **Migration FK mismatch:** migrations show restrictive Appointment and Doctor specialization links, but MedicalRecords has no relational FK constraints despite PatientId/DoctorId columns.
15. **Framework package alignment:** `MediCare.Data` references EF/Identity EF Core 9.0.0 while Web/Services use EF Core 9.0.23. The solution currently builds, but package versions should be aligned.

### Low priority / quality

16. **No Azure/deployment configuration discovered.** Repository root contains no Dockerfile, compose file, Azure pipeline, `azure.yaml`, Bicep, Terraform, or publish profile in the scanned inventory. Local launch settings use localhost ports; this is development configuration, not deployment configuration.
17. **Test project is outside the solution.** `MediCare.Tests` contains a `LoginTests` test aligned with the current `DbSeeder` admin credentials. The test project remains outside `MediCare.slnx`, so build it separately.
18. **No TODO/FIXME/NotImplemented markers** were found in the scanned application source. This does not imply all edge cases are complete.
19. **Sample record asset is present:** `wwwroot/uploads/records/sample-record.pdf` exists, along with several other uploaded files. Their presence under public `wwwroot` reinforces the access-control risk noted above.
20. **Build status:** `dotnet build MediCare.slnx --no-restore` succeeded. Captured output showed no compiler warnings. Runtime integrations and database connectivity were not tested.

## Audit Limitations

- Did not authenticate against a live database or exercise external Gemini/SignalR services.
- Did not verify whether the local database has migrations applied or compare production schema state.
- Did not run the separate test project; it is not included in the solution, and no tests were returned by the IDE test-discovery query.
- Cloud deployment status cannot be determined from local source beyond the absence of deployment artifacts in the scanned repository.
