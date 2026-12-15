# ASP.NET Core MVC Application Project Report

## Student Information

| Field | Details |
| :--- | :--- |
| **Student Name** | Jospin SHYAKA *(update if needed)* |
| **Student ID** | `[Enter Student ID]` |
| **Group** | `[Enter Group]` |
| **Project Title** | **VitalCheck: Health & Fitness Diagnostic** |
| **Database Name** | `VitalCheckDB` (Microsoft SQL Server LocalDB) |
| **Technology Stack** | ASP.NET Core MVC (.NET 10), C#, Razor Views, Entity Framework Core, SQL Server LocalDB, Bootstrap 5 |

---

## 1. Problem Description, Purpose, and Intended Users

### Problem Statement
Individuals tracking personal fitness and independent fitness instructors managing multiple clients frequently rely on disconnected spreadsheets or static online BMI calculators. Those ad-hoc tools suffer from four practical limitations:
1. **No Longitudinal Persistence:** Historical body measurements, sleep patterns, and hydration metrics are lost rather than tracked over time.
2. **Unsafe Pediatric Classification:** Basic calculators mistakenly apply adult WHO BMI cutoffs (18.5 / 25.0 / 30.0) to minors under 18 years old.
3. **Disconnected Goal Tracking:** Body-weight and lifestyle targets are not linked to periodic diagnostic checkups.
4. **Lack of Multi-Client Role Separation:** Fitness instructors need a structured workspace to register, search, switch between, and monitor multiple clients without mixing records.

### Purpose of the Application
**VitalCheck: Health & Fitness Diagnostic** is a database-driven ASP.NET Core MVC web application built to centralize physical assessments, rule-based wellness feedback, fitness goal management, and historical progress analytics within a single relational database (`VitalCheckDB`).

### Intended Users
- **Individual Users (`Individual` role):** Track personal health metrics via an automatically created linked health profile, log diagnostic checkups, receive wellness guidance, and manage personal fitness goals.
- **Fitness Instructors (`Instructor` role):** Maintain a searchable multi-client directory, switch active client context, log assessments across clients, assign quantifiable milestones, and compare longitudinal progress trends.

---

## 2. Project Objectives & Core Functionalities

1. **MVC Web Architecture:** Separate domain entities (`Models`), presentation templates (`Views` with shared `_Layout.cshtml`), and HTTP request handlers (`Controllers`) using ASP.NET Core MVC conventions.
2. **Relational Database Persistence:** Connect to SQL Server LocalDB (`VitalCheckDB`) through Entity Framework Core using parameterized queries and configuration in `appsettings.json`.
3. **Full CRUD Operations:** Provide Create, Read (List & Details), Update, and Delete workflows across **Client Profiles**, **Health Assessments**, and **Fitness Goals**, backed by database persistence.
4. **Health & Fitness Diagnostic Engine:**
   - Compute Body Mass Index: $\text{BMI} = \frac{\text{Weight (kg)}}{[\text{Height (m)}]^2}$.
   - Apply adult WHO BMI categories (`Underweight`, `Normal weight`, `Overweight`, `Obese`) while enforcing a **pediatric safeguard** for clients under 18 years old.
   - Calculate Basal Metabolic Rate (Mifflin-St Jeor), Total Daily Energy Expenditure (TDEE), WHO ideal reference weight range, and personalized daily hydration targets (~35 ml/kg).
   - Generate rule-based wellness guidance that explicitly includes a non-medical disclaimer.
5. **Input Validation & Security:** Enforce Data Annotations, client-side unobtrusive validation, server-side `ModelState.IsValid` checks, duplicate prevention, SHA-256 password hashing, Cookie Authentication, and Anti-Forgery tokens.

---

## 3. ASP.NET Core MVC Architecture

The web application resides in `VitalCheck.Web/` inside `VitalCheck.sln` and follows strict MVC separation:

- **Configuration & Startup (`Program.cs`, `appsettings.json`):**
  - Registers `VitalCheckDbContext` via Dependency Injection reading `ConnectionStrings:DefaultConnection` from `appsettings.json`.
  - Configures Cookie Authentication (`Account/Login`), HTTP Session (storing the instructor's active client context), conventional routing (`{controller=Home}/{action=Index}/{id?}`), and automatic database initialization/seeding (`DbInitializer.Initialize`).
- **Models (`VitalCheck.Web/Models/`):** `User`, `ClientProfile`, `Assessment`, and `FitnessGoal` with Data Annotations and domain logic.
- **ViewModels (`VitalCheck.Web/ViewModels/`):** `LoginViewModel`, `RegisterViewModel`, `DashboardViewModel`, and `ProgressViewModel` for clean form binding and dashboard aggregation.
- **Controllers (`VitalCheck.Web/Controllers/`):**
  - `VitalCheckControllerBase` (shared user identity, ownership authorization, and active-client session helpers)
  - `AccountController` (Register, Login, Logout)
  - `HomeController` (Public landing & role-aware Dashboard, About, Error)
  - `ClientsController` (Full CRUD + Search + Active Client switcher)
  - `AssessmentsController` (Full CRUD + automatic BMI/BMR/TDEE computation + profile/goal synchronization)
  - `GoalsController` (Full CRUD + status filter + one-click Mark Completed)
  - `ProgressController` (Weight/BMI delta comparisons, lifestyle averages, stored report viewer)
- **Views (`VitalCheck.Web/Views/`):** Razor `.cshtml` templates sharing `_Layout.cshtml`, `_ValidationScriptsPartial.cshtml`, Bootstrap 5, and custom `wwwroot/css/site.css`.

---

## 4. Database Design (`VitalCheckDB`)

`VitalCheckDB` uses **four normalized relational tables** in Microsoft SQL Server LocalDB:

```mermaid
erDiagram
    USERS ||--o{ CLIENT_PROFILES : "owns personal profile (UserID)"
    USERS ||--o{ CLIENT_PROFILES : "manages clients (InstructorID)"
    CLIENT_PROFILES ||--o{ ASSESSMENTS : "has checkups (CASCADE)"
    CLIENT_PROFILES ||--o{ FITNESS_GOALS : "has goals (CASCADE)"

    USERS {
        int UserID PK
        nvarchar FullName
        nvarchar Email UK
        nvarchar PasswordHash
        nvarchar UserRole
        datetime DateRegistered
    }
    CLIENT_PROFILES {
        int ClientID PK
        int UserID FK
        int InstructorID FK
        nvarchar FullName
        int Age
        nvarchar Sex
        decimal Height
        decimal Weight
        datetime DateCreated
    }
    ASSESSMENTS {
        int AssessmentID PK
        int ClientID FK
        datetime AssessmentDate
        int Age
        decimal Height
        decimal Weight
        decimal BMI
        nvarchar BMICategory
        nvarchar ActivityLevel
        decimal SleepHours
        decimal WaterIntake
        nvarchar Feedback
    }
    FITNESS_GOALS {
        int GoalID PK
        int ClientID FK
        nvarchar GoalDescription
        decimal TargetValue
        decimal CurrentValue
        nvarchar Unit
        date TargetDate
        nvarchar Status
        datetime DateCreated
    }
```

### Table Summary & Integrity Constraints
| Table | Primary Key | Foreign Keys / Constraints | Purpose |
| :--- | :--- | :--- | :--- |
| `Users` | `UserID` (`IDENTITY`) | `UNIQUE (Email)` | Stores user accounts (`Individual` or `Instructor`) and SHA-256 password hashes. |
| `ClientProfiles` | `ClientID` (`IDENTITY`) | `UserID -> Users(UserID)` (`SET NULL`); `InstructorID -> Users(UserID)` (`NO ACTION`) | Stores baseline demographics and body measurements. `NO ACTION` avoids SQL Server multiple-cascade-path conflicts. |
| `Assessments` | `AssessmentID` (`IDENTITY`) | `ClientID -> ClientProfiles(ClientID)` (`ON DELETE CASCADE`) | Stores diagnostic checkups, calculated BMI/category, lifestyle metrics, and generated wellness feedback. |
| `FitnessGoals` | `GoalID` (`IDENTITY`) | `ClientID -> ClientProfiles(ClientID)` (`ON DELETE CASCADE`) | Stores quantifiable targets, current progress values, units, deadlines, and status (`In Progress`, `Completed`, `Cancelled`). |

### Safe Database Access & Sample Data
All database reads and writes execute through Entity Framework Core LINQ queries and tracked entity updates, which compile to **parameterized SQL statements** (no string concatenation of user input). On startup, `DbInitializer.Initialize()` ensures the database exists and seeds two demo accounts (`coach@vitalcheck.com` and `alex@vitalcheck.com`, password `Password123`), four sample client profiles (including a 15-year-old adolescent to demonstrate the pediatric rule), historical assessments, and fitness goals.

---

## 5. Application Features & CRUD Summary

| Page / Module | Route | Operations Implemented |
| :--- | :--- | :--- |
| **Home / Dashboard** | `/` | Displays project identity and demo access when signed out; shows active client BMI, measurements, BMR/TDEE, active goals, recent checkups, and latest wellness guidance when signed in. |
| **About / Overview** | `/Home/About` | Presents problem statement, intended users, and MVC + SQL Server architecture summary. |
| **Authentication** | `/Account/Login`, `/Account/Register` | Cookie-based sign-in, role-aware registration (auto-creates `ClientProfile` for Individuals), duplicate email blocking, and secure sign-out. |
| **Client Profiles** | `/Clients/*` | **Read** searchable table & detail view; **Create** new client (Instructors); **Update** baseline profile; **Delete** with confirmation page and cascade notice; **Set Active** client switcher. |
| **Health Assessments** | `/Assessments/*` | **Read** client history & full Wellness Report; **Create** with live JS BMI preview, server-side computation, and automatic sync to `ClientProfiles` and active `kg` goals; **Update** with automatic recalculation; **Delete** with confirmation. |
| **Fitness Goals** | `/Goals/*` | **Read** table with status filter, progress bars, and overdue badges; **Create** quantifiable target; **Update** progress/status + one-click **Mark Completed**; **Delete** with confirmation. |
| **Progress Analytics** | `/Progress` | Computes total checkups, initial-vs-latest Weight Delta ($\pm\text{kg}$), BMI Delta, sleep & water averages, and lets users inspect stored historical wellness reports. |

---

## 6. Validation, Error Handling & Security

- **Declarative Data Annotations:** Enforced across all models (`[Required]`, `[StringLength]`, `[EmailAddress]`, `[Range]` for Age `5–120`, Height `50–260 cm`, Weight `20–350 kg`, Sleep `0–24 hrs`, Water `0–15 L`, TargetValue `> 0`).
- **Dual-Layer Validation:** Unobtrusive jQuery validation gives instant browser feedback; every `POST` action enforces `ModelState.IsValid` server-side before touching the database.
- **Duplicate & Business Rule Handling:**
  - Duplicate email addresses on registration are rejected with an inline error.
  - Duplicate client profiles (same name & age under the same instructor) and duplicate active goals are prevented.
  - Past target deadlines are rejected when creating new goals.
- **Security Controls:** SHA-256 password hashing with fixed-time hash comparison, `[Authorize]` attributes, strict ownership checks (`CanAccessClientAsync`), `[ValidateAntiForgeryToken]` on every `POST` form, and `TempData` confirmation/error alerts.

---

## 7. Testing & Verification Results

The application was compiled (`dotnet build VitalCheck.sln`: 0 errors) and verified end-to-end against live SQL Server LocalDB (`VitalCheckDB`) via HTTP workflow tests and database inspection:

| Test ID | Scenario | Input / Action | Expected Result | Outcome |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | Public Landing & About | `GET /`, `GET /Home/About` | HTTP 200; renders project title, purpose, navigation menu. | **PASS** |
| **TC-02** | Duplicate Email Prevention | `POST /Account/Register` with `coach@vitalcheck.com` | Rejected with inline message `"already exists"`; no duplicate row inserted. | **PASS** |
| **TC-03** | Instructor Authentication | `POST /Account/Login` with `coach@vitalcheck.com` / `Password123` | Auth cookie issued; redirects to personalized Dashboard showing seeded clients. | **PASS** |
| **TC-04** | Invalid Input Validation | `POST /Clients/Create` with `Age = 2` | Rejected by `ModelState`; displays `"Age must be between 5 and 120 years."` | **PASS** |
| **TC-05** | Client Create & Persistence | `POST /Clients/Create` with valid profile | Saved to `ClientProfiles`; TempData success banner displayed. | **PASS** |
| **TC-06** | Client Update | `POST /Clients/Edit/{id}` updating name & weight | Updated row persisted in `ClientProfiles`; reflected immediately on list page. | **PASS** |
| **TC-07** | Assessment Create & BMI Logic | `POST /Assessments/Create` (`166 cm`, `62 kg`, Age `30`) | Computes `BMI = 22.5` (`Normal weight`), generates full Wellness Report, persists to `Assessments`, and syncs profile. | **PASS** |
| **TC-08** | Pediatric Safeguard (`<18`) | Inspect seeded client `Liam Chikwanda` (Age 15) | Classified as `Pediatric / Adolescent`; adult BMI cutoffs explicitly excluded. | **PASS** |
| **TC-09** | Fitness Goal Create & Display | `POST /Goals/Create` (`10,000 steps`, future date) | Saved to `FitnessGoals`; displayed with calculated progress bar (`40%`). | **PASS** |
| **TC-10** | Progress Analytics | `GET /Progress` | Displays checkup count, weight/BMI deltas, lifestyle averages, and stored feedback. | **PASS** |
| **TC-11** | Delete Confirmation & Cascade | `GET /Clients/Delete/{id}` then `POST /Clients/Delete/{id}` | Confirmation shown; on submit, client and child assessments/goals removed cleanly. | **PASS** |
| **TC-12** | Database Integrity Check | Direct `sqlcmd` query on `VitalCheckDB` | All 4 tables, PKs, FKs, and seeded/persisted rows verified directly in SQL Server LocalDB. | **PASS** |
