# University Tasks – REST API (EF Core Database First)

An ASP.NET Core Web API (controllers) built **on top of an existing SQL Server database**.
The database schema is the source of truth; the EF Core `DbContext` and entity classes are
generated with the **Database First** workflow (scaffolding). **No EF Core migrations are used.**

The API manages students, courses, enrollments, assignments and submitted solutions.

---

## 1. Run SQL Server and create the database

The database is `ApbdLecture9DbFirstTask`, created and seeded by
[`zadanie_1_db_first_university_tasks_setup.sql`](../zadanie_1_db_first_university_tasks_setup.sql)
(in the parent folder).

### Option A — SQL Server in Docker (as in the assignment)

```yaml
services:
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    container_name: apbd_lecture9_db_first
    environment:
      ACCEPT_EULA: "Y"
      MSSQL_SA_PASSWORD: "YourStrongPassword123!"
    ports:
      - "14333:1433"
```

```bash
docker compose up -d
docker cp zadanie_1_db_first_university_tasks_setup.sql apbd_lecture9_db_first:/tmp/setup.sql
docker exec -it apbd_lecture9_db_first /opt/mssql-tools18/bin/sqlcmd \
  -S localhost -U sa -P "YourStrongPassword123!" -C \
  -i /tmp/setup.sql
```

This matches the connection string already configured in
[`appsettings.json`](appsettings.json):

```
Server=localhost,14333;Database=ApbdLecture9DbFirstTask;User Id=sa;Password=YourStrongPassword123!;TrustServerCertificate=True
```

### Option B — local SQL Server / LocalDB

Run the same SQL script in SSMS / Azure Data Studio, or with `sqlcmd` against your instance.
This project was developed and verified against **SQL Server LocalDB**. To use LocalDB,
override the connection string at run time (no file changes needed):

```powershell
$env:ConnectionStrings__DefaultConnection = 'Server=(localdb)\MSSQLLocalDB;Database=ApbdLecture9DbFirstTask;Trusted_Connection=True;TrustServerCertificate=True'
dotnet run
```

## 2. Run the API

```bash
cd UniversityTasksDbFirstApi
dotnet run
```

Open Swagger at the printed URL, e.g. `http://localhost:5118/swagger`.

## 3. How the EF Core model was generated (scaffolding)

```bash
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
dotnet add package Microsoft.EntityFrameworkCore.Design
dotnet tool install --global dotnet-ef   # if missing

dotnet ef dbcontext scaffold \
  "Server=localhost,14333;Database=ApbdLecture9DbFirstTask;User Id=sa;Password=YourStrongPassword123!;TrustServerCertificate=True" \
  Microsoft.EntityFrameworkCore.SqlServer \
  --context UniversityTasksDbContext \
  --context-dir Data \
  --output-dir Models \
  --no-onconfiguring
```

- `--no-onconfiguring` keeps the connection string **out of the generated code**; it is read
  from `appsettings.json` and applied in `Program.cs` via `AddDbContext`.
- Re-run with `--force` to regenerate after a schema change. **Generated files are never
  edited by hand** — custom logic lives in partial classes (see below).

## Project structure / where things are

| Item | Location |
|------|----------|
| Scaffolded **DbContext** | [Data/UniversityTasksDbContext.cs](Data/UniversityTasksDbContext.cs) |
| Scaffolded **entities** | [Models/](Models/) (`Student`, `Course`, `Enrollment`, `Assignment`, `Submission`) |
| **Custom logic (partial classes)** | [ModelExtensions/Student.Partial.cs](ModelExtensions/Student.Partial.cs), [ModelExtensions/Assignment.Partial.cs](ModelExtensions/Assignment.Partial.cs) |
| **DTOs** | [DTOs/](DTOs/) |
| **Business rules (service)** | [Services/SubmissionService.cs](Services/SubmissionService.cs) (+ [ISubmissionService.cs](Services/ISubmissionService.cs), [ServiceResult.cs](Services/ServiceResult.cs)) |
| **Controllers** | [Controllers/](Controllers/) (`Courses`, `Students`, `Submissions`) |
| DI registration + Swagger | [Program.cs](Program.cs) |
| Connection string | [appsettings.json](appsettings.json) |

## Endpoints

| Method | Endpoint | Notes |
|--------|----------|-------|
| GET | `/api/courses?activeOnly=true` | Courses + assignment counts. `AsNoTracking()` + projection. |
| GET | `/api/courses/{idCourse}/assignments?publishedOnly=true` | Assignments + submission counts. 404 if course missing. |
| GET | `/api/students/{idStudent}/dashboard` | Student + enrollments + submissions in one projected query (no N+1). |
| POST | `/api/submissions` | Create a submission (business rules below). 201 / 400 / 404 / 409. |
| PUT | `/api/submissions/{idSubmission}/grade` | Grade via the Change Tracker (load → mutate → `SaveChangesAsync`). 200 / 400 / 404. |
| DELETE | `/api/submissions/{idSubmission}` | 204 on success; 400 if already graded; 404 if missing. |

### Business rules

**Create submission:** student must exist and be active; assignment must exist and be
published; student must be enrolled (status `Active`/`Completed`) in the assignment's course;
no duplicate submission per (student, assignment); `RepositoryUrl` not blank and starts with
`https://`; status becomes `Late` if past `DueDate`, otherwise `Submitted`.

**Grade submission:** submission must exist; `0 <= Score <= Assignment.MaxPoints`; status set
to `Graded`.

**Delete submission:** must exist; a `Graded` submission cannot be deleted.

### Example bodies

```jsonc
// POST /api/submissions
{ "assignmentId": 3, "studentId": 5, "repositoryUrl": "https://github.com/student/performance-review" }

// PUT /api/submissions/{id}/grade
{ "score": 23, "feedback": "Correct use of projections and AsNoTracking." }
```

## EF Core techniques demonstrated

- **Database First scaffolding** for the context and entities (no migrations).
- **Partial classes** for custom logic, separate from generated files
  (`Student.FullName`, `Student.HasAcademicEmail()`, `Assignment.IsOverdue(now)`).
- **`AsNoTracking()`** on read-only list/projection queries.
- **Projection + `Include`/`ThenInclude`** to avoid the N+1 problem (student dashboard).
- **Change Tracker**: grading loads a tracked entity, changes properties, and calls
  `SaveChangesAsync()` so EF issues a targeted `UPDATE`.
- **Async EF methods**: `ToListAsync`, `FirstOrDefaultAsync`, `AnyAsync`, `SaveChangesAsync`.
- **DTOs** for all responses and request bodies — scaffolded entities are never exposed.
- Meaningful HTTP statuses: **200, 201, 204, 400, 404, 409**.

> Note: the sample SA password in `appsettings.json` is the throwaway value from the
> assignment's Docker setup, not a production secret.
