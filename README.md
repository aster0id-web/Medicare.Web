# MediCare Solution Overview

## 3‑Tier Architecture
- **MediCare.Data** – Entity Framework Core data layer targeting **SQL Server**. Contains the `MediCareDbContext`, entity definitions, and migrations.
- **MediCare.Services** – Business‑logic layer. Exposes service interfaces (e.g., `IAdminService`, `IDoctorService`, `IMedicalRecordService`, `IAiAssistantService`) that are injected into controllers. All data access is performed via the services; controllers never depend directly on `MediCareDbContext` or repository implementations.
- **MediCare.Web** – ASP.NET Core MVC presentation layer running on **.NET 9**. Controllers live under `MediCare.Web/Controllers` and interact solely with the service interfaces.

## Key Features by Role
- **Admin**
  - Revenue & profit analytics (EGP) with 30 % profit calculations.
  - User management (doctors, patients) and specializations.
  - Export appointments to CSV.
- **Doctor**
  - FullCalendar‑based schedule view with configurable working hours and fees.
  - View patient history across doctors.
  - Real‑time alerts via **SignalR** (appointment changes, cancellations).
- **Patient**
  - Three‑step appointment booking (select doctor → choose slot → confirm).
  - Online & offline payment integration.
  - Ability to reschedule or cancel appointments.
  - Upload and download medical records securely.
- **AI Assistant**
  - Gemini‑powered triage chat (`AiAssistantController`).

## Setup & Run Instructions
1. **Clone the repository** (if not already present).
2. Open the solution `MediCare.slnx` in Visual Studio 2022 or run from the command line.
3. Restore packages:
   ```powershell
   dotnet restore
   ```
4. Apply migrations and seed demo data:
   ```powershell
   dotnet ef database update   # creates the SQL Server DB
   # The application automatically runs `DbSeeder` on startup (Ctrl+F5) which populates:
   #   • Admin account (email: admin@medicare.com, password: Admin123!)
   #   • Demo doctors with EGP fees, availability schedules
   #   • Demo patients
   ```
5. Run the web project:
   ```powershell
   dotnet run --project MediCare.Web
   ```
   - Browse to `https://localhost:5001` (or the port shown in the console).
   - No manual migration steps are needed; the app performs auto‑migration on first launch.

## Demo Accounts (seeded by `DbSeeder`)
| Role   | Email                     | Password      | Notes |
|--------|---------------------------|---------------|-------|
| Admin  | admin@medicare.com        | Admin123!    | Full access to analytics and user management |
| Doctor | dr.smith@medicare.com     | Doctor123!   | Fee: 200 EGP, working hours 9 am‑5 pm |
| Doctor | dr.lee@medicare.com       | Doctor123!   | Fee: 250 EGP, working hours 10 am‑4 pm |
| Patient| patient.jane@medicare.com | Patient123!  | Can book, upload/download records |

## Security & Data Storage Notes
- **Medical records** are stored under the application root in `App_Data/MedicalRecords`, **outside `wwwroot`**, ensuring they are never served as static files.
- Access to records is gated through `MedicalRecordsController.Download`, which:
  1. Verifies the requesting user (patient, doctor, or admin).
  2. Confirms the file resides within the permitted directory.
  3. Returns the file via `PhysicalFile` with proper MIME type.

---
*The solution builds cleanly with `dotnet build MediCare.slnx` (0 errors, 0 warnings). All controllers depend only on service interfaces, and no Twilio/`ISmsService` references remain.*