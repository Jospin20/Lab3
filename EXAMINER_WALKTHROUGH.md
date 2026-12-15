# VitalCheck Presentation Walkthrough, Examiner Q&A & Rubric Self-Marking

> **Purpose:** Use this guide to run a smooth, confident 5-minute demonstration in front of your examiner, answer technical questions clearly, and review your approximate score against the official **40-mark Assessment Criteria** in `ASP.net_student guide.pdf`.

---

## 1. Pre-Presentation Checklist (Do This 2 Minutes Before You Present)

1. **Open Visual Studio** and load `d:\Xkl\.NET\Lab3\VitalCheck.sln`.
2. Right-click **`VitalCheck.Web`** in Solution Explorer and click **Set as Startup Project**.
   - *(Note: `VitalCheck` is the earlier WinForms desktop project; `VitalCheck.Web` is the new ASP.NET Core MVC web application required by the student guide.)*
3. Press **F5** (or run `dotnet run --project VitalCheck.Web\VitalCheck.Web.csproj` in a terminal).
4. Confirm the app opens in the browser (`https://localhost:7142` or `http://localhost:5102`).
5. Keep these **pre-seeded demo accounts** handy (the Login page also has one-click Demo Fill buttons!):
   - **Instructor:** `coach@vitalcheck.com` / `Password123` (3 clients: David Ncube, Grace Banda, and 15-year-old Liam Chikwanda)
   - **Individual:** `alex@vitalcheck.com` / `Password123` (personal health portal)
6. Optional: Have **SQL Server Object Explorer** in Visual Studio open to `(localdb)\MSSQLLocalDB` -> `Databases` -> `VitalCheckDB` -> `Tables` so you can prove live database persistence if asked!

---

## 2. Step-by-Step 5-Minute Live Demo Script

Follow this exact flow so you hit **every single rubric criterion** in one natural story:

### Step 1: Project Identity, Special UI & Live DB Status (30 sec)
- Start on the **Home page** (`/`). Point out the title (**VitalCheck: Health & Fitness Diagnostic**), live database counters, problem summary, and intended user roles (**Individual** and **Fitness Instructor**).
- Click **About** in the navigation bar to show the **live SQL Server LocalDB connection banner** (`Database Connected & Healthy` with live row counts for `Users`, `ClientProfiles`, `Assessments`, and `FitnessGoals`), plus the problem statement and MVC architecture.

### Step 2: Validation & Duplicate Error Handling (45 sec)
- Click **Register** (`/Account/Register`).
- First, submit with empty fields or a short password to show **client-side & server-side validation messages**.
- Next, try registering with `coach@vitalcheck.com` (an existing email) to demonstrate **duplicate email prevention** (`"An account with this email address already exists..."`).

### Step 3: Login & Dashboard (30 sec)
- Go to **Sign In** (`/Account/Login`), click **Instructor Demo** (auto-fills `coach@vitalcheck.com` / `Password123`), and sign in.
- Point out the **Dashboard**: Active Client switcher dropdown, Latest BMI card, Measurements, Mifflin-St Jeor BMR/TDEE, Active Goals progress bars, Recent Assessments table, and Latest Wellness Report.

### Step 4: Client Profiles — Full CRUD & Search (1 min)
- Click **Clients** (`/Clients`).
- Type `"Grace"` into the **Search** box and click Search, then Reset.
- Click **+ Register New Client**:
  - Briefly enter `Age = 2` and submit to show **range validation** (`Age must be between 5 and 120 years`).
  - Now enter a valid client (e.g., `Maya Banda`, Age `26`, Female, `168 cm`, `65 kg`) and click **Save Client Profile**. Point out the green **TempData success banner**.
- Click **Edit** on `Maya Banda`, change weight to `64 kg`, and click **Save Changes**.
- Click **Details** to show the related assessments/goals view.

### Step 5: Assessments — Create, Live BMI Preview, Pediatric Rule, Edit & Delete (1 min 15 sec)
- Click **Assessments** -> **+ New Assessment**.
- Change Weight/Height and point out the **Live Diagnostic Preview** calculating BMI and converting cm to meters in real time.
- Submit the assessment -> lands on the **Diagnostic Assessment Report** showing BMI, WHO category, healthy weight range, BMR/TDEE, personalized hydration target, and the non-medical disclaimer.
- Click **Edit** on that assessment, adjust sleep to `8.0` hours, and click **Update & Recalculate** to show Update working.
- *(Bonus highlight)*: Switch the client dropdown to **Liam Chikwanda (Age 15)** and open his assessment report to show the **Pediatric Safeguard (`Age < 18`)** — adult WHO cutoffs are deliberately NOT applied to minors!

### Step 6: Fitness Goals — Full CRUD & Status Updates (45 sec)
- Click **Fitness Goals** (`/Goals`). Show the status filter buttons (`All`, `In Progress`, `Completed`, `Cancelled`), progress bars, and days-remaining badges.
- Click **+ New Goal**, add a goal (e.g., `"Walk 9,000 steps daily"`, Current `4500`, Target `9000`, Unit `steps`), and save.
- Click **Edit** to update current value, or click **Complete** to mark it completed in one click.
- Click **Delete** on the test goal to demonstrate the **Delete confirmation page** before removal.

### Step 7: Progress Analytics (SVG Chart) & Cascade Delete Proof (30 sec)
- Click **Progress** (`/Progress`) and select **David Ncube** (who has 3 historical checkups). Show the **Weight Delta (`-6.0 kg`)**, **BMI Delta**, lifestyle averages, the **interactive SVG Body Weight Progression Trend Chart**, and click **Inspect** on different dates to view historical stored reports.
- Finally, go back to **Clients** and click **Delete** on the temporary test client (`Maya Banda`) to show the confirmation warning about cascading deletion of child assessments/goals, confirm delete, and point out the success message!

---

## 3. Code Walkthrough Cheat Sheet (Where to Click When Examiner Says "Show Me the Code")

| Examiner Asks About... | File to Open | What to Point Out |
| :--- | :--- | :--- |
| **Connection String** | `VitalCheck.Web/appsettings.json` | `"DefaultConnection"` pointing to `(localdb)\MSSQLLocalDB;Database=VitalCheckDB;Integrated Security=True;...` |
| **Startup, DI & Routing** | `VitalCheck.Web/Program.cs` | `AddDbContext<VitalCheckDbContext>`, `AddAuthentication` (Cookies), `AddSession`, `DbInitializer.Initialize(dbContext)`, and `MapControllerRoute("{controller=Home}/{action=Index}/{id?}")`. |
| **Database Tables & Foreign Keys** | `VitalCheck.Web/Data/VitalCheckDbContext.cs` | 4 `DbSet`s (`Users`, `ClientProfiles`, `Assessments`, `FitnessGoals`), unique `Email` index, `DeleteBehavior.Cascade` for Assessments/Goals, and `DeleteBehavior.NoAction` for Instructor FK to avoid SQL Server multiple cascade paths. |
| **Models & Validation Rules** | `VitalCheck.Web/Models/ClientProfile.cs`, `Assessment.cs`, `FitnessGoal.cs` | `[Key]`, `[Required]`, `[Range]`, `[StringLength]`, `[Column(TypeName = "decimal(...)")]`, plus BMI, BMR, TDEE, and `< 18` pediatric rules in `Assessment.cs`. |
| **CRUD Controller Logic** | `VitalCheck.Web/Controllers/ClientsController.cs` (or `AssessmentsController.cs` / `GoalsController.cs`) | `[Authorize]`, `GET`/`POST` action pairs, `[ValidateAntiForgeryToken]`, `[Bind(...)]` over-posting protection, `ModelState.IsValid`, duplicate checks, `SaveChangesAsync()`, and `TempData["SuccessMessage"]`. |
| **Shared Layout & Nav** | `VitalCheck.Web/Views/Shared/_Layout.cshtml` | Single shared navigation menu, role-aware links, Sign In/Out controls, `TempData` alert banners, and `@RenderBody()`. |
| **Razor Forms & Validation** | `VitalCheck.Web/Views/Clients/Create.cshtml` & `Assessments/Create.cshtml` | Tag Helpers (`asp-action`, `asp-for`, `asp-validation-for`, `asp-validation-summary`), `@Html.AntiForgeryToken()`, and `<partial name="_ValidationScriptsPartial" />`. |
| **Sample Seed Records** | `VitalCheck.Web/Data/DbInitializer.cs` | Idempotent `EnsureCreated()` + seeding of demo Instructor, Individual, 4 clients, assessments, and goals. |

---

## 4. Examiner Viva Q&A Bank (Likely Questions & Concise Model Answers)

### Architecture & MVC
**Q1: Explain the MVC pattern in your project. What does each folder do?**
> **Answer:** **Models** (`Models/`) represent the database tables (`User`, `ClientProfile`, `Assessment`, `FitnessGoal`), validation attributes, and domain calculations like BMI/BMR. **Views** (`Views/`) are Razor `.cshtml` templates using a shared `_Layout.cshtml` to render HTML forms and tables. **Controllers** (`Controllers/`) handle incoming HTTP requests, validate input, query or update SQL Server through `VitalCheckDbContext`, and return the appropriate View or Redirect.

**Q2: How does routing work in your application?**
> **Answer:** In `Program.cs`, conventional routing maps `/{controller=Home}/{action=Index}/{id?}`. For example, `/Clients/Edit/3` invokes `ClientsController.Edit(int? id)` with `id = 3`, and `/` defaults to `HomeController.Index()`.

**Q3: Why do you have both `ViewModels` and `Models`?**
> **Answer:** Entity `Models` map 1-to-1 to SQL Server tables. `ViewModels` (like `LoginViewModel`, `RegisterViewModel`, `DashboardViewModel`, and `ProgressViewModel`) shape data specifically for screens that either don't match a single table (like `ConfirmPassword` on registration) or aggregate multiple tables (like the Dashboard combining ClientProfile, Assessments, and Goals).

---

### Database & SQL Security
**Q4: How does your application connect to the database?**
> **Answer:** The connection string is stored in `appsettings.json` under `ConnectionStrings:DefaultConnection` targeting SQL Server LocalDB (`VitalCheckDB`). In `Program.cs`, `builder.Services.AddDbContext<VitalCheckDbContext>()` registers Entity Framework Core with SQL Server via Dependency Injection, and controllers receive `VitalCheckDbContext` through constructor injection.

**Q5: How do you prevent SQL Injection?**
> **Answer:** I never concatenate user input into SQL strings. All queries and writes use Entity Framework Core LINQ expressions and tracked entities (`Where`, `FirstOrDefaultAsync`, `Add`, `Remove`, `SaveChangesAsync`), which EF Core compiles into strictly **parameterized SQL commands** (`@p0`, `@p1`, etc.) before sending to SQL Server.

**Q6: Explain the relationships between your database tables and what happens when a Client is deleted.**
> **Answer:** `Users` has a one-to-many relationship with `ClientProfiles` via `UserID` (for an Individual's personal profile, `ON DELETE SET NULL`) and `InstructorID` (for clients managed by an Instructor, `ON DELETE NO ACTION` to avoid SQL Server multiple cascade paths). `ClientProfiles` has one-to-many relationships with both `Assessments` and `FitnessGoals` via `ClientID` with `ON DELETE CASCADE`, so deleting a client cleanly deletes all their orphaned assessments and goals without violating foreign key constraints.

**Q7: Why did you choose `VitalCheckDB` with 4 tables instead of 1 or 2?**
> **Answer:** Separating `Users`, `ClientProfiles`, `Assessments`, and `FitnessGoals` achieves Third Normal Form (3NF): user authentication credentials are not repeated in every checkup, a single client can have unlimited historical assessments and goals, and fitness instructors can manage multiple clients cleanly.

---

### CRUD & HTTP Patterns
**Q8: Walk me through how Create, Read, Update, and Delete work in `ClientsController` (or `GoalsController`).**
> **Answer:**
> - **Read:** `Index()` queries authorized records using `ToListAsync()` and passes them to the table view; `Details(int? id)` loads a single record with `.Include(...)`.
> - **Create:** `[HttpGet] Create()` renders an empty/default form; `[HttpPost] Create(...)` validates `ModelState.IsValid`, checks for duplicates, adds the entity via `Db.Add(...)`, calls `await Db.SaveChangesAsync()`, and redirects using the **PRG (Post-Redirect-Get)** pattern so refreshing the page doesn't duplicate the insert.
> - **Update:** `[HttpGet] Edit(int? id)` loads the existing entity into the form; `[HttpPost] Edit(int id, ...)` fetches the tracked entity from the DB, updates only allowed fields, calls `SaveChangesAsync()`, and redirects with a `TempData` confirmation.
> - **Delete:** `[HttpGet] Delete(int? id)` displays a confirmation summary page; `[HttpPost, ActionName("Delete")] DeleteConfirmed(int id)` removes the entity from `Db`, saves changes, and redirects.

**Q9: Why do you use `[Bind(...)]` on POST controller actions?**
> **Answer:** To prevent **over-posting (mass assignment) attacks**. For example, on `ClientsController.Create`, `[Bind("FullName,Age,Sex,Height,Weight")]` ensures an attacker cannot inject `InstructorID` or `UserID` in the form payload; the server assigns `InstructorID` exclusively from the authenticated user's claims.

**Q10: Why is Delete a two-step GET confirmation + POST action instead of a single GET link?**
> **Answer:** First, for usability/safety—users must confirm before permanent deletion (especially when cascade delete removes linked records). Second, for security—HTTP `GET` requests should be safe/idempotent and never mutate database state, whereas `POST` with `[ValidateAntiForgeryToken]` protects against Cross-Site Request Forgery (CSRF).

---

### Validation, Security & Error Handling
**Q11: How does input validation work on both the client and server?**
> **Answer:** Models use C# Data Annotations (`[Required]`, `[Range]`, `[StringLength]`, `[EmailAddress]`, `[Compare]`). In Razor views, `_ValidationScriptsPartial` uses jQuery Unobtrusive Validation to read those attributes and show immediate inline feedback before submission. On the server, every POST action checks `if (!ModelState.IsValid) return View(model);` so validation can never be bypassed even if JavaScript is disabled.

**Q12: How do you handle duplicate data and database errors?**
> **Answer:** Before inserting, controllers explicitly check for duplicates (e.g., `Db.Users.AnyAsync(u => u.Email.ToLower() == normalizedEmail)` on registration, duplicate Name+Age under the same instructor, and duplicate active goal descriptions) and add a clear error to `ModelState`. Database writes are wrapped in `try/catch (DbUpdateException)` so any unexpected database error displays a friendly message instead of crashing with a raw stack trace.

**Q13: How are passwords stored and how does user authorization work?**
> **Answer:** Passwords are never stored in plain text—`PasswordHasher.HashPassword()` hashes them with SHA-256 before storing in `Users.PasswordHash` and verifies them with fixed-time comparison. After login, ASP.NET Core issues an encrypted Cookie containing `NameIdentifier`, `Name`, `Email`, and `Role` claims. Feature controllers have `[Authorize]` and call `CanAccessClientAsync(clientId)` so users can only view or modify records they own or manage.

**Q14: What is the difference between `ViewData` and `TempData` in your app?**
> **Answer:** `ViewData` passes auxiliary data (like dropdown `SelectList`s or search text) from a controller to its immediate view within a single HTTP request. `TempData` survives a single redirect (`RedirectToAction`), which is why I use `TempData["SuccessMessage"]` and `TempData["ErrorMessage"]` to display green/red confirmation banners in `_Layout.cshtml` after Create, Edit, and Delete redirects.

---

### Domain Logic (VitalCheck Specific)
**Q15: Why does VitalCheck handle clients under 18 differently for BMI?**
> **Answer:** Adult WHO BMI cutoffs (18.5, 25.0, 30.0) are medically inappropriate for growing children and teenagers, who require age- and sex-specific growth percentiles. In `Assessment.DetermineBMICategory(bmi, age)`, if `age < 18`, the system returns `"Pediatric / Adolescent"` and provides age-appropriate wellness guidance instead of adult labels.

**Q16: What happens automatically when you save a new Assessment?**
> **Answer:** In `AssessmentsController.Create`:
> 1. `assessment.ComputeDiagnostics(client.Sex)` calculates BMI, Category, and the rule-based Wellness Report (including BMR/TDEE and water target).
> 2. The new `Assessment` row is inserted into SQL Server.
> 3. The parent `ClientProfile`'s `Age`, `Height`, and `Weight` are synchronized automatically.
> 4. Any active (`In Progress`) weight goals (`Unit == "kg"`) for that client automatically update their `CurrentValue` to match the new weight!

**Q17: How does this web app relate to the `VitalCheck` WinForms folder in the solution?**
> **Answer:** The `VitalCheck` WinForms project was our earlier desktop implementation of the VitalCheck domain. `VitalCheck.Web` brings all of those core functionalities to the web using ASP.NET Core MVC, Razor Views, and Entity Framework Core while sharing the exact same `VitalCheckDB` relational schema and SHA-256 hashing scheme.

---

## 5. Self-Assessment Marking Against Official Criteria (40 Marks)

Below is a realistic, criteria-by-criteria evaluation of our work strictly following the **Assessment Criteria – 40 Marks** table on Pages 2–3 of `ASP.net_student guide.pdf`:

| Assessment Component | Official Criteria & Breakdown | Max Marks | Estimated Score | Justification & Evidence |
| :--- | :--- | :---: | :---: | :--- |
| **1. Project definition and database design** | Clear problem and purpose (2); appropriate database/table design, keys and fields (4). | **6** | **6 / 6** | Clear domain identity (*VitalCheck*), problem & intended users shown on Home, About, and `PROJECT_REPORT.md`. 4 normalized relational tables (`Users`, `ClientProfiles`, `Assessments`, `FitnessGoals`) with PKs, FKs, `UNIQUE (Email)`, proper `DECIMAL` precisions, cascade rules, and pre-seeded test data. |
| **2. ASP.NET Core MVC structure** | Correct project setup and use of Models, Views, Controllers and routing (4). | **4** | **4 / 4** | Dedicated `VitalCheck.Web` ASP.NET Core MVC (.NET 10) project added to `VitalCheck.sln`. Clean separation of `Models/`, `ViewModels/`, `Data/`, `Controllers/`, and `Views/` with Razor Tag Helpers and conventional routing in `Program.cs`. |
| **3. Database connectivity** | Correct connection configuration and successful database connection (4). | **4** | **4 / 4** | Connection string properly configured in `appsettings.json`, registered via `AddDbContext<VitalCheckDbContext>` in `Program.cs`, strictly parameterized via EF Core (zero SQL string concatenation), and verified live against SQL Server LocalDB (`VitalCheckDB`). |
| **4. CRUD implementation** | Create/Insert (4); Read/Display (4); Update (4); Delete (4). | **16** | **16 / 16** | Full Create, Read (List + Details + Search/Filter), Update, and Delete (with confirmation page) implemented and verified across **three** main entities (`Clients`, `Assessments`, `FitnessGoals`), far exceeding the minimum requirement of one main entity! |
| **5. Interface and usability** | Consistent layout/navigation (2); clear forms and readable record display (2). | **4** | **4 / 4** | Consistent shared `_Layout.cshtml` with responsive Bootstrap 5 + custom teal/slate theme, clear top navigation menu, role badges, clean forms with labels/placeholders/live BMI preview, readable tables, progress bars, and `TempData` status banners. |
| **6. Validation and error handling** | Appropriate input validation (2); meaningful handling of errors and duplicate/invalid data (2). | **4** | **4 / 4** | Comprehensive Data Annotations (`[Required]`, `[Range]`, `[EmailAddress]`, `[StringLength]`, `[Compare]`), both client-side and server-side (`ModelState.IsValid`) validation, duplicate email/client/goal rejection, `[ValidateAntiForgeryToken]`, ownership authorization, `try/catch (DbUpdateException)`, and friendly Error page. |
| **7. Testing and submission quality** | Demonstrates working features and database persistence (1); organized source code and brief documentation (1). | **2** | **2 / 2** | End-to-end CRUD, validation, cascade deletion, and LocalDB persistence tested and verified; clean organized codebase, updated `README.md`, 3–5 page `PROJECT_REPORT.md`, and this presentation walkthrough. |
| **TOTAL** | | **40** | **38 – 40 / 40** *(~95%–100%)* | **Technical implementation meets 40/40 of every written rubric criterion.** |

### Honest Examiner Notes (How to Protect Your Full 40/40 Score!)
1. **Fill in your Student ID and Group** in [PROJECT_REPORT.md](file:///d:/Xkl/.NET/Lab3/PROJECT_REPORT.md) (top table) before converting/printing it to PDF/Word for submission!
2. **Practice explaining your code out loud** using Section 3 & Section 4 above. Page 1 of `ASP.net_student guide.pdf` explicitly warns: *"Marks may be reduced where a student cannot explain or demonstrate the submitted work."* If you can smoothly run the 5-minute demo and explain `VitalCheckDbContext`, `ClientsController`/`AssessmentsController`, and `ModelState.IsValid`, you are in an ideal position for **38–40 / 40**.
3. **Ensure LocalDB is running before your demo:** Visual Studio starts LocalDB automatically, or you can run `sqllocaldb start MSSQLLocalDB` beforehand so the first page load is instant.
