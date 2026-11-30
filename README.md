# Kursplassen.API

ASP.NET Core 10 REST API for a course catalogue and participant registrations. Participants can register, log in, view published courses and manage their own registrations. Instructors can create and manage courses they own. Controllers use request and response DTOs and delegate business rules and asynchronous EF Core access to services.

## Prerequisites

- Docker Desktop with Docker Compose, running locally.
- .NET 10 SDK to run the tests outside Docker.
- PowerShell 7 for the example calls below.

## Database

This project uses a **database-first, SQL-managed approach**: `schema.sql` defines the MySQL tables and relationships, and the entity classes and `AppDbContext` manually map that schema for EF Core. The model was not scaffolded from the database, and EF Core migrations are not used; keep the SQL schema and EF mappings in sync when making changes.

Run the API and MySQL together with Docker Compose; installing MySQL or `mysql.exe` on Windows is not required. From the project root, create `.env` and a random JWT key if the file does not already exist. In the editor, set unique local database passwords and a demo password; the current demo password must be 5–10 characters. If reusing an existing `.env`, verify its JWT key is private and at least 32 bytes:

```powershell
if (-not (Test-Path .env)) {
    Copy-Item .env.example .env
    $jwtBytes = New-Object byte[] 32
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    $rng.GetBytes($jwtBytes)
    $jwtKey = [Convert]::ToBase64String($jwtBytes)
    $rng.Dispose()
    (Get-Content .env) -replace '^JWT_KEY=.*$', "JWT_KEY=$jwtKey" | Set-Content .env
}
notepad .env
docker compose up --build -d
docker compose ps
```

Do not overwrite an existing `.env` unless you intend to replace its settings. Keep `.env`, database passwords, and the JWT key private.

The API is available at `http://localhost:5000` and Swagger at `http://localhost:5000/swagger`. MySQL is available to Rider and other host tools at `localhost:3307`; inside Compose, the API connects to MySQL using the service name `db`. Port `3307` avoids conflicting with a local MySQL service on port `3306`. The named volume preserves database data when containers stop. `schema.sql` is automatically applied only when MySQL initializes a new, empty volume.

The schema is managed as SQL rather than EF migrations; apply SQL changes to the existing database yourself. The API does not modify the schema automatically. The application targets .NET 10 and uses the Microting MySQL EF Core provider, the Pomelo-compatible EF Core 10 fork recommended by the Pomelo project. Registration creation locks the course row while checking capacity so concurrent sign-ups cannot exceed the limit. Use `docker compose down` to stop the stack without deleting database data. Avoid `docker compose down -v` unless you intend to delete the database volume.

For an existing database created before the `participant_user_id` column rename, back up the database and run `Database\rename_registration_participant_column.sql` once against the `kursplassen` database using a MySQL client with schema-alteration privileges, before deploying the updated API. The script renames the existing column without deleting registrations. It is not needed for a new database initialized from the current `schema.sql` and will fail if the rename has already been applied.

## Test data

With the default `SEED_DEMO_DATA=true`, the API seeds two demo accounts and one published and one draft course on first startup. Seeding is enabled only in the Compose Development environment and is safe to repeat. Both demo accounts use the `DEMO_PASSWORD` value from `.env`:

- Instructor: `instructor.demo@kursplassen.local`
- Participant: `participant.demo@kursplassen.local`

Change `DEMO_PASSWORD` before starting and use these accounts only for local development. Set `SEED_DEMO_DATA=false` to disable seeding. To inspect MySQL in Rider's Database tool window, connect to host `localhost`, port `3307`, database `kursplassen`, using `MYSQL_USER` and `MYSQL_PASSWORD` from `.env`.

## Tests

Run the xUnit unit and integration tests from the repository root:

```powershell
dotnet test .\Tests\Kursplassen.API.Tests\Kursplassen.API.Tests.csproj
```

The unit tests cover participant account creation and duplicate email rejection. The integration test hosts the API with an isolated EF Core in-memory database and tests registration through HTTP; it does not connect to Docker or a production database. The in-memory test does not verify MySQL locking or concurrency.

Swagger UI is available at `/swagger`, and `/health` checks database connectivity. The login endpoint permits 10 requests per minute per client IP to reduce password-guessing attempts.

## Example API calls

Start the Compose stack with demo data enabled first. Run the following blocks in order in the **same PowerShell 7 session**. They create a participant and a course in the local database. The example uses a unique participant email each time. The demo instructor must exist and its password must match the one used when it was first seeded; changing `.env` does not update an existing account's password.

### Register and log in

```powershell
$base = 'http://localhost:5000'
$email = "example-$([guid]::NewGuid().ToString('N'))@example.com"
$participantPassword = 'Example9'
$instructorPassword = Read-Host 'Demo instructor password from .env'

# Creates a Participant account: 201 Created.
$registerBody = @{
    email = $email
    displayName = 'Example Participant'
    password = $participantPassword
} | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "$base/api/auth/register" `
    -ContentType 'application/json' -Body $registerBody | Select-Object user

# Log in separately as the participant and the seeded instructor: 200 OK.
$participantLogin = @{ email = $email; password = $participantPassword } | ConvertTo-Json
$participant = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" `
    -ContentType 'application/json' -Body $participantLogin
$participantHeaders = @{ Authorization = "Bearer $($participant.accessToken)" }

$instructorLogin = @{
    email = 'instructor.demo@kursplassen.local'
    password = $instructorPassword
} | ConvertTo-Json
$instructor = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" `
    -ContentType 'application/json' -Body $instructorLogin
$instructorHeaders = @{ Authorization = "Bearer $($instructor.accessToken)" }
```

The example password is for local demonstration only. Avoid sharing the returned tokens or real passwords.

### Create, view and update a course

```powershell
# Public course list: 200 OK.
Invoke-RestMethod -Uri "$base/api/courses"

# Create a published course owned by the instructor: 201 Created.
$start = [DateTime]::UtcNow.AddDays(7)
$courseBody = @{
    title = 'Example course'
    description = 'A course created for the API demonstration.'
    startsAtUtc = $start.ToString('o')
    endsAtUtc = $start.AddHours(2).ToString('o')
    location = 'Online'
    capacity = 2
    status = 'published'
}
$course = Invoke-RestMethod -Method Post -Uri "$base/api/courses" `
    -Headers $instructorHeaders -ContentType 'application/json' `
    -Body ($courseBody | ConvertTo-Json)
$course

# Public details include capacity, active registrations and available places.
Invoke-RestMethod -Uri "$base/api/courses/$($course.id)"

# Update the course as its owner: 200 OK.
$courseBody.title = 'Updated example course'
Invoke-RestMethod -Method Put -Uri "$base/api/courses/$($course.id)" `
    -Headers $instructorHeaders -ContentType 'application/json' `
    -Body ($courseBody | ConvertTo-Json)
```

### Register for the course and view registrations

```powershell
# Register the logged-in participant: 201 Created.
$registration = Invoke-RestMethod -Method Post `
    -Uri "$base/api/courses/$($course.id)/registrations" -Headers $participantHeaders
$registration

# View the participant's own registrations and the updated available-place count.
Invoke-RestMethod -Uri "$base/api/registrations/mine" -Headers $participantHeaders
Invoke-RestMethod -Uri "$base/api/courses/$($course.id)"
```

### Authorization and validation errors

```powershell
# A participant cannot create a course: 403 Forbidden.
$response = Invoke-WebRequest -Method Post -Uri "$base/api/courses" `
    -Headers $participantHeaders -ContentType 'application/json' `
    -Body ($courseBody | ConvertTo-Json) -SkipHttpErrorCheck
$response.StatusCode
$response.Content

# An empty title is invalid: 400 Bad Request.
$invalidCourse = $courseBody.Clone()
$invalidCourse.title = ''
$response = Invoke-WebRequest -Method Post -Uri "$base/api/courses" `
    -Headers $instructorHeaders -ContentType 'application/json' `
    -Body ($invalidCourse | ConvertTo-Json) -SkipHttpErrorCheck
$response.StatusCode
$response.Content
```

### Cancel and delete

```powershell
# Cancel the participant's registration, freeing a place: 204 No Content.
Invoke-RestMethod -Method Delete -Uri "$base/api/registrations/$($registration.id)" `
    -Headers $participantHeaders
Invoke-RestMethod -Uri "$base/api/courses/$($course.id)"

# Delete the instructor's course after cancellation: 204 No Content.
# Deleting the course also removes its cancelled registration history.
Invoke-RestMethod -Method Delete -Uri "$base/api/courses/$($course.id)" `
    -Headers $instructorHeaders
```

The example participant account remains in the local database. Swagger UI at `/swagger` provides interactive documentation and further examples. Check health with `Invoke-RestMethod -Uri "$base/health"`.

## AI use and reflection

AI tools, primarily Claude and ChatGPT, supported the project by explaining new concepts, exploring implementation approaches, reviewing code, debugging issues, and improving documentation. Their suggestions were reviewed and adapted to meet the project's requirements, informing the final implementation and design decisions.

## API

- `POST /api/auth/register` creates a Participant account without authentication; `POST /api/auth/login` returns a JWT.
- `GET /api/courses` lists published future courses; `GET /api/courses/{courseId}` returns course details and active registration/available-place counts. Instructors can use the same details route to read their own unpublished courses.
- Instructors create courses with `POST /api/courses`, and can update or delete only their own courses with `PUT /api/courses/{courseId}` and `DELETE /api/courses/{courseId}`. Deletion is rejected while active registrations exist.
- Participants register with `POST /api/courses/{courseId}/registrations`, view their own registrations with `GET /api/registrations/mine`, and cancel only their own with `DELETE /api/registrations/{registrationId}`.
- `GET /health` checks database connectivity. Errors use Problem Details. Login is limited to 10 attempts per minute per client IP to reduce password-guessing attempts.

Send protected requests with `Authorization: Bearer <token>`. Public signup only creates Participants; promote a trusted account to Instructor through an administrative database operation, for example `UPDATE users SET role = 'Instructor' WHERE email = 'instructor@example.com';`. Passwords are hashed with ASP.NET Core's `PasswordHasher<User>`. Registration cancellation preserves the record and clears its active participant key so it can be re-registered without allowing duplicate active registrations.
