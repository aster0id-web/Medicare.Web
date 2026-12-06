# 🏥 MediCare — 3-Tier Clinic Management & AI Triage Platform

> **DEPI Graduation Project (Full Stack .NET Track)** — Built by **Shehab, Rahaf, Shahd, Amr, Omar, and Abdelrahman**.

<img width="100%" alt="MediCare DEPI Project Infographic" src="https://github.com/user-attachments/assets/cacf558c-eaba-4392-8344-ea66029557ef" />

## 📸 UI Highlights (Dark Mode)

| Master Admin Analytics | Doctor Workspace (FullCalendar & SignalR) |
| :---: | :---: |
| <img width="100%" alt="Master Admin Analytics" src="https://github.com/user-attachments/assets/b262b2f2-cb18-446c-afa3-f7d6a411ef95" /> | <img width="100%" alt="Doctor Workspace" src="https://github.com/user-attachments/assets/e577bbc9-972d-48cf-adf3-fbe1eee13e6b" /> |

| Smart 3-Step Booking | Gemini AI Symptom Triage |
| :---: | :---: |
| <img width="340" alt="Smart 3-Step Booking Engine" src="https://github.com/user-attachments/assets/315f9b23-fd77-4e0b-b5da-77e11cc239c2" /> | <img width="340" alt="Gemini AI Symptom Triage" src="https://github.com/user-attachments/assets/6ca55e8c-e372-4c19-900e-35506df62447" /> |
## 3-Tier Architecture & Testing
- **MediCare.Data** – Entity Framework Core data layer targeting **SQL Server**. Contains `MediCareDbContext`, entity definitions, repositories/unit of work (`IUnitOfWork`), and EF Core migrations.
- **MediCare.Services** – Business-logic layer. Exposes service interfaces (e.g., `IAdminService`, `IAppointmentService`, `IDashboardService`, `IDoctorService`, `IMedicalRecordService`, `IAiAssistantService`, `IRegistrationService`) that are injected into controllers.
- **MediCare.Web** – ASP.NET Core MVC presentation layer running on **.NET 9**. Controllers live under `MediCare.Web/Controllers` and interact with the service layer.
- **MediCare.Tests** – Unit test project containing **6 xUnit & Moq unit tests** covering `AppointmentService` scheduling, slot availability, and validation rules.

## Key Features by Role
- **Admin**
  - Revenue & profit analytics (EGP) with 30% clinic share calculations.
  - Interactive **Chart.js** analytics: Appointments by Department bar chart, Appointment Status doughnut chart, and Monthly Appointment Trends line chart.
  - User management (doctors, patients) and specializations.
  - Filterable appointments table with CSV export.
- **Doctor**
  - FullCalendar-based schedule view with configurable working hours, available days, and consultation fees.
  - Upload medical records for patients and view patient clinical history across doctors.
  - Real-time notifications via **SignalR** (appointment bookings, reschedules, and cancellations).
- **Patient**
  - Searchable **Doctors Directory** with name search, specialization filtering, EGP fees, and working hours.
  - Three-step appointment booking (select doctor → choose slot → confirm) with online & offline payment options.
  - Reschedule or cancel upcoming appointments and print confirmation slips.
  - View & download medical records securely, and edit personal **Medical History & Allergies**.
- **Platform & AI Assistant**
  - Gemini-powered triage chat (`AiAssistantController`) for symptom guidance and specialty recommendations.
  - Persistent **Light / Dark mode** theme toggle across all dashboards and charts.

## Setup & Run Instructions
1. **Clone the repository** (if not already present).
2. Open `MediCare.slnx` in Visual Studio 2022 or use the .NET CLI from the solution root.
3. Restore packages and build the solution:
   ```powershell
   dotnet restore MediCare.slnx
   dotnet build MediCare.slnx
   ```
4. Run the unit tests:
   ```powershell
   dotnet test MediCare.slnx
   ```
5. Run the web application:
   ```powershell
   dotnet run --project MediCare.Web
   ```
   - Browse to `https://localhost:5001` (or the URL shown in the console).
   - **No manual `dotnet ef database update` is required** — `Program.cs` automatically applies EF Core migrations (`MigrateAsync()`) and runs `DbSeeder.SeedAsync(...)` on startup to populate roles, specializations, demo accounts, appointments, and sample medical records.

## Demo Accounts (seeded by `DbSeeder`)

### Admin
| Role | Name | Email | Password | Notes |
|------|------|-------|----------|-------|
| Admin | Admin MediCare | `admin@medicare.com` | `@Admin1206` | Full access to analytics, charts, and user management |

### Doctors
| Name | Email | Password | Specialization | Consultation Fee | Working Days & Hours |
|------|-------|----------|----------------|------------------|----------------------|
| Dr. Jana Mohamed | `jana.mohamed@medicare.com` | `@Jana1206` | Cardiology | 500 EGP | Sun–Thu, 9:00 AM – 5:00 PM |
| Dr. Kamal Zaki | `kamal.zaki@medicare.com` | `@Kamal1206` | Orthopedics | 450 EGP | Sun–Thu, 10:00 AM – 6:00 PM |
| Dr. Arwa Waleed | `arwa.waleed@medicare.com` | `@Arwa1206` | Pediatrics | 350 EGP | Sat–Wed, 9:00 AM – 3:00 PM |
| Dr. Shehab Ahmed | `shehab.ahmed@medicare.com` | `@Shehab1206` | Internal Medicine | 400 EGP | Sun–Thu, 8:00 AM – 4:00 PM |
| Dr. Ziad Negm | `ziad.negm@medicare.com` | `@Ziad1206` | Dermatology | 550 EGP | Sun–Thu, 11:00 AM – 7:00 PM |
| Dr. Nourhan Tarek | `nourhan.tarek@medicare.com` | `@Nourhan1206` | Cardiology | 600 EGP | Sat–Wed, 9:00 AM – 5:00 PM |

### Patients
| Name | Email | Password |
|------|-------|----------|
| Yassin Ghanim | `yassin.ghanim@medicare.com` | `@Yassin1206` |
| Tantawi Mohamed | `tantawi.mohamed@medicare.com` | `@Tantawi1206` |
| Seif Elma3ellem | `seif.elma3ellem@medicare.com` | `@Seif1206` |
| Lamy Mohamed | `lamy.mohamed@medicare.com` | `@Lamy1206` |
| Elsabagh Yousef | `elsabagh.yousef@medicare.com` | `@Elsabagh1206` |
| Shaker Hamed | `shaker.hamed@medicare.com` | `@Shaker1206` |
| Mariam Hassan | `mariam.hassan@medicare.com` | `@Mariam1206` |
| Omar Khaled | `omar.khaled@medicare.com` | `@Omar1206` |

## Security & Data Storage Notes
- **Medical records** are stored under the application root in `App_Data/MedicalRecords`, **outside `wwwroot`**, ensuring they are never served as static files.
- Access to records is gated through `MedicalRecordsController.Download`, which:
  1. Verifies the requesting user (patient, doctor, or admin).
  2. Confirms the file resides within the permitted directory.
  3. Returns the file via `PhysicalFile` with the proper MIME type.
