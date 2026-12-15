# VitalCheck: Health & Fitness Diagnostic

A database-driven **ASP.NET Core MVC (.NET 10)** web application (alongside the original Windows Forms desktop companion) connected to **Microsoft SQL Server LocalDB (`VitalCheckDB`)** via **Entity Framework Core**.

---

## Key Features

1. **Role-Based Authentication & Session Management:**
   - **Individual Users:** Automatic linked `ClientProfile` creation on registration, personal dashboard, private assessments, and fitness goals.
   - **Fitness Instructors:** Multi-client directory with search, full client CRUD, and active-client context switching via ASP.NET Core Session.
   - SHA-256 password hashing, Cookie Authentication, Anti-Forgery tokens, and duplicate email prevention.

2. **Health & Fitness Diagnostic Assessments (Full CRUD):**
   - Evaluates Age, Biological Sex, Height (cm & m), Weight (kg), Physical Activity Level, Daily Sleep Duration (hrs), and Daily Water Intake (L).
   - Real-time **BMI** calculation ($\text{BMI} = \frac{\text{Weight (kg)}}{[\text{Height (m)}]^2}$) with live form preview and server-side recomputation.
   - **Pediatric Safeguard (`Age < 18`):** Strictly separates children/adolescents from adult WHO BMI categories.
   - **Mifflin-St Jeor BMR & TDEE**, personalized hydration targets (35 ml/kg), and structured rule-based wellness feedback with a non-medical disclaimer.
   - Automatic synchronization of latest measurements back to `ClientProfiles` and active weight (`kg`) goals.

3. **Fitness Goals & Milestones (Full CRUD):**
   - Quantifiable targets (target weight, daily steps, sleep duration, workout sessions, water intake).
   - Status filtering (`All`, `In Progress`, `Completed`, `Cancelled`), progress bars, overdue alerts, and one-click completion.

4. **Progress Tracking & Historical Analytics:**
   - Initial vs. Latest weight change ($\pm\text{kg}$), BMI trend deltas, sleep & water intake averages, and interactive historical Wellness Report viewer.

---

## Solution Structure

```text
d:\Xkl\.NET\Lab3\
├── VitalCheck.sln                         # Visual Studio Solution (Web + Desktop + Tests)
├── PROJECT_REPORT.md                      # 3–5 Page Project Report (per Student Guide)
├── EXAMINER_WALKTHROUGH.md                # Presentation Script, Examiner Q&A & Rubric Self-Marking
├── VitalCheck.Web\                        # ASP.NET Core MVC Web Application (.NET 10 + EF Core)
│   ├── Program.cs                         # DI, EF Core, Cookie Auth, Session, Auto-Seeding
│   ├── appsettings.json                   # SQL Server LocalDB Connection String
│   ├── Data\
│   │   ├── VitalCheckDbContext.cs         # EF Core DbContext (4 relational tables)
│   │   ├── DbInitializer.cs               # Auto DB creation + Demo Seed Data
│   │   └── PasswordHasher.cs              # SHA-256 password hashing
│   ├── Models\                            # User, ClientProfile, Assessment, FitnessGoal
│   ├── ViewModels\                        # Login/Register, Dashboard, Progress ViewModels
│   ├── Controllers\                       # Account, Home, Clients, Assessments, Goals, Progress
│   └── Views\                             # Shared _Layout + Razor CRUD Views
├── VitalCheck\                            # Original Windows Forms Desktop Application
└── VitalCheck.Tests\                      # xUnit Automated Test Suite
```

---

## Running the ASP.NET Core MVC Application

### Option A: Visual Studio
1. Open `VitalCheck.sln` in **Visual Studio 2022/2026**.
2. Right-click **`VitalCheck.Web`** and choose **Set as Startup Project**.
3. Press **F5** (or click **Start**).
4. On startup, `DbInitializer` automatically creates `VitalCheckDB` in `(localdb)\MSSQLLocalDB` (if needed) and seeds demo accounts and records.

### Option B: .NET CLI
```powershell
dotnet run --project VitalCheck.Web\VitalCheck.Web.csproj
```
Then open `https://localhost:7142` or `http://localhost:5102`.

---

## Demo Credentials (Pre-Seeded)

| Role | Email | Password | Seeded Data |
| :--- | :--- | :--- | :--- |
| **Fitness Instructor** | `coach@vitalcheck.com` | `Password123` | 3 clients (including a 15-year-old pediatric case), 5 assessments, 4 goals |
| **Individual User** | `alex@vitalcheck.com` | `Password123` | Linked profile, 2 historical assessments, 2 goals |

---

## Database Schema (`VitalCheckDB`)

- **Engine:** Microsoft SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)
- **Tables & Relationships:**
  - `Users` (`PK: UserID`, `UNIQUE: Email`)
  - `ClientProfiles` (`PK: ClientID`, `FK: UserID -> Users`, `FK: InstructorID -> Users`)
  - `Assessments` (`PK: AssessmentID`, `FK: ClientID -> ClientProfiles`, `ON DELETE CASCADE`)
  - `FitnessGoals` (`PK: GoalID`, `FK: ClientID -> ClientProfiles`, `ON DELETE CASCADE`)
- **SQL Script:** [VitalCheckDB_Schema.sql](file:///d:/Xkl/.NET/Lab3/VitalCheck/Data/VitalCheckDB_Schema.sql)
