# Study Abroad Guidance and Eligibility System

**Course:** CSE 4339/4340-D — Final Year Design Project · Department of CSE, IUBAT
**Submitted to:** Anamika Rani Nath  **·  Submitted by:** Musaffa (ID: 24103069) — individual project

A web-based system where a Bangladeshi student enters their academic profile (CGPA, language test, budget), selects a destination country, and instantly gets the **requirements, eligible universities, estimated costs and required documents** for studying there — plus a shortlist/compare tool and a visa-document application tracker. An **admin panel** lets the dataset be maintained at any time.

---

## Features (as per proposal)

| # | Proposal feature | Implementation |
|---|------------------|----------------|
| 1 | User authentication (Student / Admin roles) | ASP.NET Core Identity, cookie auth, role-based authorization |
| 2 | Student profile (CGPA, last degree, IELTS/TOEFL, budget, program, intake) | `/Profile` — saved once, reused everywhere |
| 3 | Country selection → visa requirements, funds, language score, document checklist | `/Countries` — 8 countries fully detailed |
| 4 | University listing with filters | `/Universities` — filter by country, program, max tuition, sort, "hide not eligible" |
| 5 | Eligibility checker (Eligible / Borderline / Not Eligible + gaps) | Rule-based `EligibilityService` — `/Eligibility` |
| 6 | Cost estimator (tuition + living + visa fee) | `/Cost` — yearly & full-program totals, USD + BDT, budget check |
| 7 | Shortlist and side-by-side compare | `/Shortlist` — select up to 4, compare table with best-value highlighting |
| 8 | Application tracker (document checklist + deadline reminders) | `/Tracker` — auto-generated checklist (country visa docs + common set), status pipeline, progress bar, due-soon/overdue alerts |
| 9 | Admin panel (CRUD for countries, universities, programs, requirements) | `/Admin` area — full CRUD + dashboard with stats & deadlines |

## Tech stack

- **Frontend:** HTML5, CSS3, JavaScript, Bootstrap 5, Razor Views, inline SVG icons (no CDN needed — fully offline-capable)
- **Backend:** C#, ASP.NET Core 8 MVC, Entity Framework Core 8
- **Database:** Microsoft SQL Server (production default; set `DatabaseProvider: SqlServer`) · SQLite (zero-install default for demos)
- **IDE:** Visual Studio 2022 / VS Code / Rider

## Quick start

### Option A — zero install (SQLite, works out of the box)

```bash
dotnet restore
dotnet run --urls http://localhost:5000
```

The database (`studyabroad.db`) is **created and seeded automatically** on first run: 8 countries, 24 universities, 8 programs, 48 admission requirements, visa document checklists, an admin account and a demo student.

### Option B — Visual Studio + SQL Server (LocalDB, as proposed)

1. Open `StudyAbroad.sln` (or the folder) in Visual Studio 2022.
2. In `appsettings.json` set:

   ```json
   "DatabaseProvider": "SqlServer"
   ```

   Default connection string targets LocalDB:

   ```
   Server=(localdb)\mssqllocaldb;Database=StudyAbroadDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
   ```

   To use a full SQL Server instance, edit `ConnectionStrings:SqlServer`.
3. Press **F5**. On first run the database is created and seeded automatically (no migrations needed).

> The schema is created with `Database.EnsureCreated()` and seeded by `Data/DbSeeder.cs`.

## Demo accounts

| Role | Email | Password |
|------|-------|----------|
| Student (pre-filled profile: CGPA 3.10, IELTS 6.5, budget $35,000) | `demo@iubat.edu` | `Student@123` |
| Admin | `admin@iubat.edu` | `Admin@123` |

Registering a new account always creates a **Student**; promote a user to admin by updating the `AspNetUserRoles` table or asking an existing admin.

## How the eligibility checker works

`Services/EligibilityService.cs` compares the student's profile to each stored `Requirement`:

| Aspect | Pass | Borderline (≤ tolerance) | Fail |
|--------|------|---------------------------|------|
| CGPA (4.00 scale) | ≥ minimum | within 0.30 below | more than 0.30 below |
| IELTS | ≥ minimum | within 0.5 band below | more than 0.5 band below |
| TOEFL iBT | ≥ minimum | within 10 points below | more than 10 points below |
| Budget (tuition) | ≥ tuition/yr | ≥ 85 % of tuition/yr | < 85 % of tuition/yr |

- Any **Fail** → `Not Eligible` · any **Borderline** (no fails) → `Borderline` · otherwise → `Eligible`
- Every gap is reported with Required vs Yours, e.g. *“IELTS: required 7.0, yours 6.5 — 0.5 band(s) below the requirement”*

## Cost estimator

`Yearly = tuition + living(country)` · `First year = yearly + visa fee (one-time)` · `Program total = yearly × duration + visa fee`
Compares the result against the student's saved budget and shows an approximate **BDT** figure (rate configurable via `Currency:BdtRatePerUsd`, default 122). Also lists the **8 cheapest programs overall** for comparison.

## Application tracker

Adding an application auto-creates its document checklist =
**country-specific visa documents** (e.g. US: I-20, SEVIS, DS-160) **+ 10 common documents** (transcripts, SOP, LORs, passport…).
Features: per-document tick-off, custom document add/remove, progress bar, 7-stage status pipeline (Planning → Preparing Documents → Applied → Awaiting Decision → Offer Received → Visa Processing → Completed), deadline override, and **overdue / due-within-30-days** reminders on the tracker page and home page.

## Project structure

```
StudyAbroad/
├── Controllers/            # Home, Account, Profile, Countries, Universities,
│                           #   Eligibility, Cost, Shortlist, Tracker
├── Areas/Admin/            # /Admin area — Dashboard, Countries, Universities,
│                           #   Programs, Requirements (full CRUD + documents)
├── Models/                 # EF entities (+ ApplicationTracker status enum)
│   └── ViewModels/
├── Services/               # EligibilityService, DocumentCatalog (checklist builder)
├── Data/                   # ApplicationDbContext, DbSeeder (roles + sample dataset)
├── Views/                  # Razor views (Bootstrap 5, custom design system in wwwroot/css/site.css)
├── docs/                   # ERD.png, screenshots/ (18 pages)
└── studyabroad.db          # SQLite database (auto-created & seeded; git-ignored)
```

## ERD

See **`docs/ERD.png`** — entities: `ApplicationUser, StudentProfile, Country, CountryDocument, University, StudyProgram, Requirement, Shortlist, ApplicationTracker, TrackerDocument` (+ ASP.NET Identity tables).

## Sample dataset

Universities, tuition fees, rankings, deadlines, visa fees and living costs are a **built-in sample dataset** for guidance and demo purposes. The **admin can edit everything** from `/Admin` (countries, universities, programs, requirements, visa document checklists). Always verify against the official university and embassy sources before applying.

## Privacy note

All data is stored locally in the project database. Nothing is sent to external services. Passwords are hashed by ASP.NET Core Identity. Student data is visible only to the student and the administrator.

## License / academic use

Built for IUBAT CSE 4339/4340-D. Academic demonstration project — not legal or admission advice.
