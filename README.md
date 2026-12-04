# Placement Management System

An ASP.NET Core 8 MVC application on **SQL Server** that manages campus placement drives, student applications, placement outcomes and company feedback.
Data access is **ADO.NET (`Microsoft.Data.SqlClient`) + Dapper** with parameterised SQL. **There is no Entity Framework anywhere** (no EF packages, no `DbContext`, no migrations).

> **Build note:** the code was written without access to a .NET SDK or NuGet in the authoring environment, so it has not been compiled there. It was cross-checked statically (interface/implementation parity, controller-action/view-link resolution, brace balance). Run `dotnet build` once on your machine; if the compiler reports anything, it should be a small fix.

---

## 1. Project abstract

The system manages company placement drives, student registrations and placement records. Placement officers publish drives with eligibility criteria and deadlines; students register, maintain a profile, apply to drives they are eligible for and track their applications through each stage; officers record outcomes (package, joining date) and keep a searchable placement history; students review companies whose drives they attended and admins moderate those reviews.

## 2. Feature list

**Company drives**
- Create / edit / open-close / deactivate drives (company, role, description, location, package, min CGPA, eligible branches, graduation year, drive date, application deadline).
- Students browse and filter drives by text, company, branch, CGPA range, drive-date range, open/closed, and "only drives I'm eligible for".

**Student registrations & applications**
- Self-registration, login, profile (branch, CGPA, graduation year, phone, skills, resume reference).
- Apply to eligible open drives (server-side eligibility check: CGPA, branch, batch, deadline, open flag), optional cover note.
- View applications, withdraw before the drive closes, re-apply after withdrawal while the drive is still open.
- Status lifecycle: `Applied -> Shortlisted -> Selected | Rejected`, plus `Withdrawn`.
- **Audit trail** of every status change (who, when, from, to, note), visible to the student and to staff.

**Placement records**
- Officers record Selected/Rejected with package (LPA), joining date and remarks; the application status and audit trail update in the same transaction.
- Searchable placement history (per student, per company, or global) filtered by company, branch, CGPA range, outcome and date range.

**Feedback**
- Students rate (1-5) and review a company only for drives they attended (non-withdrawn application, drive date passed), one review per drive.
- Admins approve/reject reviews; only approved reviews are public (shown on drive details with average rating).

**Platform**
- Role-based authorization (Admin / Placement Officer / Student), cookie authentication, PBKDF2 password hashing, login lockout.
- Anti-forgery on all forms (global `AutoValidateAntiforgeryToken` + form tag helpers).
- Data-annotation validation server-side + jQuery unobtrusive client-side validation.
- Repository layer, services, dependency injection.
- Centralised exception handling (`UseExceptionHandler`) + status-code pages + `ILogger` logging.
- Pagination on every listing; advanced filtering everywhere.

## 3. Technology stack

| Layer | Choice |
|---|---|
| Runtime | .NET 8, ASP.NET Core MVC (Razor views, Areas) |
| Database | SQL Server 2017+ / Azure SQL / LocalDB |
| Data access | `Microsoft.Data.SqlClient` + Dapper 2.1 (parameterised SQL, explicit transactions) |
| Auth | Custom cookie authentication, PBKDF2-HMAC-SHA256 (100k iterations, 16-byte salt) |
| UI | Bootstrap 5.3, jQuery 3.7, jquery-validation (all via CDN) |

## 4. Architecture and folder structure

Layering: **Controller -> Service -> Repository -> SQL Server**. Controllers stay thin; business rules (eligibility, status transitions, lockout) live in services; repositories only run SQL.

```
PlacementManagementSystem/
├── README.md
├── database/
│   └── PlacementManagement.sql          # schema, indexes, constraints, seed data
└── src/PlacementManagement/
    ├── PlacementManagement.csproj
    ├── Program.cs                        # DI, auth, error handling, routing
    ├── GlobalUsings.cs
    ├── appsettings.json                  # connection string placeholder
    ├── Common/                           # constants/roles/statuses, PagedResult, ServiceResult, claims helpers
    ├── Data/                             # IDbConnectionFactory, paging helper (OFFSET/FETCH)
    ├── Models/
    │   ├── Entities/                     # AppUser, Student, Company, Drive, JobApplication, ...
    │   ├── Filters/                      # DriveFilter, ApplicationFilter, PlacementFilter, FeedbackFilter
    │   └── ViewModels/                   # validated form / page models
    ├── Repositories/                     # Interfaces.cs + one ADO.NET/Dapper repository per aggregate
    ├── Services/                         # AuthService, ApplicationService, PlacementService, FeedbackService, hasher, lookups
    ├── Controllers/                      # Home, Account, Drives (public), Student, Feedback (student)
    ├── Areas/Admin/
    │   ├── Controllers/                  # Dashboard, Companies, Drives, Applications, Placements, Feedback, Users
    │   └── Views/
    ├── Views/                            # Home, Account, Drives, Student, Feedback, Shared (layout, pager, badges, error)
    └── wwwroot/css/site.css
```

### Design decisions / defaults (where the brief was open)

| Topic | Choice |
|---|---|
| Authentication | **Custom cookie auth** rather than ASP.NET Core Identity: Identity's stores are EF-oriented, and a custom ADO.NET store would mean re-implementing most of Identity anyway. Hashing is PBKDF2-SHA256 with per-user salt, constant-time compare; 5 failed logins lock the account for 15 minutes. |
| Branch eligibility | Stored as `ALL` or a comma list (`CSE,IT`) on the drive; matched with a delimiter-safe `LIKE`. |
| Eligibility rule | CGPA >= drive minimum, branch allowed, graduation year equals drive batch, drive active + open + before deadline. |
| Resume | A text "resume reference" (URL or file name); no file upload. |
| "Attended" a drive | Student has a non-withdrawn application and the drive date has passed. |
| Feedback visibility | New reviews are `Pending`; only `Approved` reviews appear publicly. Moderation is **Admin-only**. |
| Selected / Rejected | Set only via the *placement record* form (so package/joining date are captured). Officers can directly **Shortlist**. Selected, Rejected, Withdrawn are terminal. |
| Withdrawn | Student only, while drive is active, open and before the deadline. Re-applying revives the same row (unique per drive+student); both events remain in the audit trail. |
| Concurrency | Status changes use `UPDATE ... WHERE Status = @old` (optimistic); a lost race is reported to the user. |
| Time | App and DB timestamps are server-local time (`DateTime.Now`); run both in the same time zone. |
| Culture | Fixed `en-US` so decimals (`8.5`) and ISO dates bind predictably. |
| Page size | 10 (clamped 5-50 via `?pageSize=`). |
| Password policy | >= 8 chars with upper-case, lower-case and a digit. |
| Static assets | Bootstrap/jQuery from CDN (needs internet access in the browser). |
| Logging | Built-in `ILogger` (console/debug). Add a file provider (e.g. Serilog) if you need log files. |

## 5. Database setup

1. Have a SQL Server instance (Express, Developer, LocalDB, Docker, or Azure SQL).
2. Run `database/PlacementManagement.sql` using SSMS / Azure Data Studio, or
   `sqlcmd -S localhost -E -i database/PlacementManagement.sql`
   (add `-U <user> -P <password>` for SQL authentication).
3. The script creates database `PlacementManagementDB` if missing, **drops and recreates all application tables**, then seeds roles, users, students, companies, drives, applications, audit history, placement records and feedback. Seed dates are relative to the day it runs, so there are always open drives.
   *On Azure SQL, create the database in the portal and run the script from the `USE` line onward.*

Schema summary: `Roles`, `Users`, `Students`, `Companies`, `Drives`, `Applications` (unique per drive+student), `ApplicationHistory` (audit), `PlacementRecords` (unique per application), `Feedback` (unique per drive+student). All FKs, `CHECK` constraints (CGPA range, status domains, rating 1-5, deadline <= drive date) and supporting indexes are in the script.

## 6. Configure and run

1. Install the **.NET 8 SDK**.
2. Edit `src/PlacementManagement/appsettings.json`:
   ```json
   "ConnectionStrings": {
     "PlacementDb": "Server=localhost;Database=PlacementManagementDB;Trusted_Connection=True;TrustServerCertificate=True;"
   }
   ```
   (For secrets use `dotnet user-secrets set "ConnectionStrings:PlacementDb" "..."` or an environment variable `ConnectionStrings__PlacementDb`.)
3. Run:
   ```bash
   cd src/PlacementManagement
   dotnet restore
   dotnet run
   ```
4. Open `https://localhost:7080` (or `http://localhost:5080`).

## 7. Seeded credentials

| Role | Email | Password |
|---|---|---|
| Admin | `admin@placement.local` | `Admin@123` |
| Placement Officer | `officer1@placement.local` / `officer2@placement.local` | `Officer@123` |
| Student | `student1@student.local` ... `student8@student.local` | `Student@123` |

Change these before any real deployment. Useful scenarios: `student1` (CSE, 8.9) can apply to the Nimbus/Orion/BlueLeaf drives; `student2` has a *Shortlisted* application; `student3` has a *Pending* review waiting for moderation (log in as admin); `student6` can review the Helix drive.

## 8. Roles

| Capability | Student | Placement Officer | Admin |
|---|:--:|:--:|:--:|
| Register, profile, browse drives | ✔ | - | - |
| Apply / withdraw / track own applications | ✔ | - | - |
| Review attended companies | ✔ | - | - |
| Manage companies and drives | - | ✔ | ✔ |
| View applications, shortlist | - | ✔ | ✔ |
| Record outcomes, search placement history | - | ✔ | ✔ |
| Admin dashboard | - | ✔ | ✔ |
| Moderate feedback | - | - | ✔ |
| Create / deactivate officer accounts | - | - | ✔ |

## 9. Key workflows

**Application lifecycle**
1. Student opens *Drives*, filters (optionally "only drives I'm eligible for") and opens a drive. The details page shows eligibility with reasons if not eligible.
2. *Apply now* -> application form (profile snapshot + optional cover note) -> submit. Service re-checks eligibility, inserts the application (`Applied`) and the first audit row in one transaction.
3. Officer opens the application, optionally adds a note and **Shortlists** it (`Applied -> Shortlisted`, audited).
4. The student can **Withdraw** while the drive is open (`-> Withdrawn`, audited) and may re-apply before the deadline.
5. Final result comes from the placement record (below). Students see the timeline and, if selected, the offer details.

**Placement record entry**
1. Officer opens an application (typically `Shortlisted`) -> *Record outcome*.
2. Choose *Selected* (package LPA and joining date required) or *Rejected* (remarks only).
3. On save, one transaction updates the application status, writes the audit row and upserts the placement record. Editing later (e.g. correcting the package) is allowed; changing Selected <-> Rejected is blocked.
4. *Placements* gives a searchable history; click a student or company name for per-student / per-company history.

**Feedback moderation**
1. After a drive date passes, a student with a non-withdrawn application sees "Write review" (dashboard / Feedback page); one review per drive, rating 1-5 plus text.
2. The review is saved as `Pending`.
3. Admin opens *Moderation* (defaults to Pending), approves or rejects with an optional note.
4. Approved reviews appear on drive details together with the company's average rating.

## 10. Sample pages and layouts

### 10.1 Home page (`/`)

Hero banner with calls to action, four headline statistics, and the next six open drives as cards.

```
┌──────────────────────────────────────────────────────────────────────────┐
│ PlacementHub   Drives                          Login  [Student sign-up]  │
├──────────────────────────────────────────────────────────────────────────┤
│ ┌──────────────────────────────────────────────────────────────────────┐ │
│ │  Campus placements, organised.                                       │ │
│ │  Browse drives, apply in a click, track every stage.                 │ │
│ │  [Browse open drives]  [Create student account]                      │ │
│ └──────────────────────────────────────────────────────────────────────┘ │
│  ┌──────────┐  ┌──────────┐  ┌──────────────┐  ┌────────────────────┐   │
│  │    5     │  │    6     │  │      3       │  │       7.5          │   │
│  │Open drvs │  │Recruiters│  │Students placed│ │Highest pkg (LPA)   │   │
│  └──────────┘  └──────────┘  └──────────────┘  └────────────────────┘   │
│  Upcoming drives                                              View all   │
│  ┌────────────────┐ ┌────────────────┐ ┌────────────────┐               │
│  │ Vertex Mfg     │ │ Quantum Circ.  │ │ Nimbus Cloud   │               │
│  │ GET            │ │ Embedded Eng.  │ │ Software Eng.  │               │
│  │ 5.5 LPA        │ │ 9.0 LPA        │ │ 12.0 LPA       │               │
│  │ Min 6.00 MECH..│ │ Min 7.50 ECE.. │ │ Min 7.50 CSE.. │               │
│  │ [View details] │ │ [View details] │ │ [View details] │               │
│  └────────────────┘ └────────────────┘ └────────────────┘               │
└──────────────────────────────────────────────────────────────────────────┘
```

### 10.2 Drive listing (`/Drives`)

```
┌──────────────────────────────────────────────────────────────────────────┐
│ Placement drives                                                         │
│ ┌ Filters ─────────────────────────────────────────────────────────────┐ │
│ │ [Search company/role/location____] [All companies ▾] [All branches ▾]│ │
│ │ [CGPA ≥] [CGPA ≤]  Drive date [from____] [to______]                  │ │
│ │ [ ] Include closed drives  [ ] Only drives I'm eligible for  [Filter]│ │
│ └──────────────────────────────────────────────────────────────────────┘ │
│ Company   Role        Package  MinCGPA Branches  Batch Drive date  Apply │
│ ───────── ──────────── ──────── ─────── ───────── ───── ──────────── ──── │
│ Vertex    GET          5.5 LPA  6.00    MECH,EEE  2027  19 Dec 2026  Open │
│ Quantum   Embedded Eng 9.0 LPA  7.50    ECE,EEE   2027  22 Dec 2026  Open │
│ Nimbus    Software Eng 12.0 LPA 7.50    CSE,IT    2027  24 Dec 2026  Open │
│ ...                                                       [Details]      │
│                                                                          │
│ 5 results - page 1 of 1                    [Previous] [1] [Next]         │
└──────────────────────────────────────────────────────────────────────────┘
```

### 10.3 Drive details (`/Drives/Details/{id}`)

```
┌──────────────────────────────────────────────────────────────────────────┐
│ Drives › Nimbus Cloud Systems                                            │
│ ┌─────────────────────────────────────────┐ ┌──────────────────────────┐ │
│ │ Software Engineer              [Open]   │ │ Eligibility              │ │
│ │ Nimbus Cloud Systems                    │ │  Min CGPA: 7.50          │ │
│ │ ─────────────────────────────────────── │ │  Branches: CSE,IT        │ │
│ │ Build and operate cloud services ...    │ │  Graduation year: 2027   │ │
│ │ Package      12.0 LPA                   │ ├──────────────────────────┤ │
│ │ Location     Chennai                    │ │ Apply                    │ │
│ │ Drive date   Thursday, 24 Dec 2026 10:00│ │  You meet all criteria.  │ │
│ │ Deadline     Thursday, 18 Dec 2026 17:00│ │  [ Apply now ]           │ │
│ └─────────────────────────────────────────┘ │  (or: reasons you can't, │ │
│ ┌─────────────────────────────────────────┐ │   or "Applied: Shortlist-│ │
│ │ Student reviews  ★ 4.5 (2)              │ │   ed" + [View application]│ │
│ │ ★★★★★ Aarav - Cloud Support ...         │ └──────────────────────────┘ │
│ │ ★★★★☆ Diya  - Cloud Support ...         │                              │
│ └─────────────────────────────────────────┘                              │
└──────────────────────────────────────────────────────────────────────────┘
```

### 10.4 Student application form (`/Student/Apply?driveId=n`)

```
┌──────────────────────────────────────────────────────────────────────────┐
│ Apply: Software Engineer  Nimbus Cloud Systems                           │
│ ──────────────────────────────────────────────────────────────────────── │
│  Drive                              Your profile (submitted)             │
│  Package: 12.0 LPA                  Aarav Mehta (23CSE001)               │
│  Min CGPA: 7.50                     Branch: CSE | Batch: 2027            │
│  Branches: CSE,IT                   CGPA: 8.90                           │
│  Batch: 2027                        Resume: https://resumes...pdf        │
│  Deadline: 18 Dec 2026 17:00        Update profile                       │
│                                                                          │
│  Cover note (optional)                                                   │
│  ┌────────────────────────────────────────────────────────────────────┐  │
│  │ Why are you a good fit for this role?                              │  │
│  └────────────────────────────────────────────────────────────────────┘  │
│  [ Submit application ]   Cancel                                         │
│                                                                          │
│  If ineligible, this block is replaced by a red list of reasons          │
│  (CGPA too low, wrong branch/batch, deadline passed, drive closed).      │
└──────────────────────────────────────────────────────────────────────────┘
```

### 10.5 Student dashboard (`/Student/Dashboard`)

```
┌──────────────────────────────────────────────────────────────────────────┐
│ Welcome, Aarav Mehta                                    [Edit profile]   │
│ 23CSE001 | CSE | Batch 2027 | CGPA 8.90                                  │
│ ⚠ Your profile is incomplete ... (only when skills/resume missing)       │
│ ┌────────┐┌───────────┐┌─────────┐┌─────────┐┌───────────┐              │
│ │   2    ││     0     ││    1    ││    0    ││     0     │              │
│ │Applied ││Shortlisted││Selected ││Rejected ││ Withdrawn │              │
│ └────────┘└───────────┘└─────────┘└─────────┘└───────────┘              │
│ ┌ Recent applications ───────────────────┐ ┌ Eligible drives ──────────┐ │
│ │ Company  Role     Applied  Status      │ │ Nimbus - Software Eng [View]│
│ │ Nimbus   SoftEng  01 Dec   Applied [Track]│ BlueLeaf - Backend    [View]│
│ │ Orion    DataAn.  02 Dec   Applied [Track]│ Orion - Data Analyst  [View]│
│ │ ...                         View all   │ ├ Share your feedback ───────┤ │
│ └────────────────────────────────────────┘ │ Nimbus - Cloud Support[Review]
│                                            └────────────────────────────┘ │
└──────────────────────────────────────────────────────────────────────────┘
```

### 10.6 Admin dashboard (`/Admin`)

```
┌──────────────────────────────────────────────────────────────────────────┐
│ PlacementHub  Dashboard Companies Manage drives Applications Placements  │
│               Moderation Staff                       Asha Verma [Admin]  │
├──────────────────────────────────────────────────────────────────────────┤
│ Placement cell dashboard                    [+ New drive] [+ New company]│
│ ┌────────────┐┌──────────────┐┌─────────────────────┐┌────────────────┐ │
│ │     5      ││      14      ││     4 / 8           ││      6.2       │ │
│ │ Open drives││ Applications ││ Students placed 50% ││ Avg pkg (max 7.5)│
│ └────────────┘└──────────────┘└─────────────────────┘└────────────────┘ │
│ ⚠ 1 review(s) awaiting moderation. Review now                            │
│ ┌ Applications by status ─┐ ┌ Recent applications ───────────────────────┐│
│ │ Applied        7        │ │ Student      Company/Role   Applied Status ││
│ │ Shortlisted    2        │ │ Diya Nair    BlueLeaf/Backend 03 Dec  Applied [Open]
│ │ Selected       3        │ │ Vikram Rao   Vertex/GET       03 Dec  Applied [Open]
│ │ Rejected       2        │ │ ...                                        ││
│ │ Withdrawn      1        │ ├ Upcoming open drives ──────────────────────┤│
│ ├ Branch-wise placement ──┤ │ Vertex - GET (19 Dec)        1 applicants  ││
│ │ Branch Students Placed  │ │ Quantum - Embedded (22 Dec)  2 applicants  ││
│ │ CSE      4      2       │ │ ...                                        ││
│ │ ...                     │ └────────────────────────────────────────────┘│
│ └─────────────────────────┘                                              │
└──────────────────────────────────────────────────────────────────────────┘
```

## 11. Security notes

- Parameterised SQL everywhere; dynamic `WHERE` clauses are assembled from fixed fragments only, user input is always a parameter; `LIKE` input is escaped.
- `[ValidateAntiForgeryToken]` equivalent applied globally; logout is a POST.
- Student-scoped actions always use the `StudentId` claim, never a client-supplied id.
- Login errors are generic; lockout after 5 failures; deactivated accounts cannot sign in (an already-issued cookie lasts until it expires, max 8 h - add `OnValidatePrincipal` if you need instant revocation).
- Open-redirect protection on `returnUrl` (`Url.IsLocalUrl`).

## 12. Extending

- File upload for resumes: add a storage service and replace `ResumeReference`.
- Email notifications: hook into `ApplicationService`/`PlacementService`.
- Export to CSV/Excel: add an action reusing the repository search methods with a large page size.
