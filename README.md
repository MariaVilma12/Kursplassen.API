# Kursplassen API

Kursplassen is an ASP.NET Core REST API for publishing courses and managing participant registrations. Participants can register, log in and manage their own registrations. Instructors can create and manage courses they own.

## Prerequisites

- Docker Desktop with Docker Compose
- .NET 10 SDK for running tests
- PowerShell 7 for the example calls

## Run the application

From the project directory, create `.env` if it does not already exist:

```powershell
if (-not (Test-Path .env)) {
    Copy-Item .env.example .env
    $bytes = [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
    $key = [Convert]::ToBase64String($bytes)
    (Get-Content .env) -replace '^JWT_KEY=.*$', "JWT_KEY=$key" | Set-Content .env
}
notepad .env
```

Set private database passwords and a demo password of 5–10 characters in `.env`. Keep the JWT key and passwords private. Then run:

```powershell
docker compose up --build -d
docker compose ps
```

The API is available at `http://localhost:5000` and Swagger at `http://localhost:5000/swagger`.

With demo data enabled, the instructor account is `instructor.demo@kursplassen.local`. Its password is the `DEMO_PASSWORD` value used when the account was first created.

## Database

The project uses a database-first, SQL-managed approach. `schema.sql` defines the MySQL tables and relationships; EF Core models and mappings are maintained manually. EF Core migrations are not used.

Docker applies `schema.sql` when initializing a new, empty database volume. For an existing database created before the `participant_user_id` rename, back it up and run `Database\rename_registration_participant_column.sql` once against the `kursplassen` database before deploying the updated API.

## Tests

```powershell
dotnet test .\Tests\Kursplassen.API.Tests\Kursplassen.API.Tests.csproj
```

The xUnit unit tests cover participant account creation and duplicate-email rejection. The integration test sends an HTTP registration request to the API using an isolated EF Core in-memory database.

## Example API calls

Start the application with demo data enabled. Run these blocks in order in the same PowerShell 7 session. They create a participant and a course in the local database.

### Register and log in

```powershell
$base = 'http://localhost:5000'
$email = "example-$([guid]::NewGuid().ToString('N'))@example.com"
$password = 'Example9'
$instructorPassword = Read-Host 'Demo instructor password'

# Register a participant: 201 Created.
$body = @{
    email = $email
    displayName = 'Example Participant'
    password = $password
} | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "$base/api/auth/register" `
    -ContentType 'application/json' -Body $body

# Log in as the participant.
$body = @{ email = $email; password = $password } | ConvertTo-Json
$participant = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" `
    -ContentType 'application/json' -Body $body
$participantHeaders = @{ Authorization = "Bearer $($participant.accessToken)" }

# Log in as the demo instructor.
$body = @{
    email = 'instructor.demo@kursplassen.local'
    password = $instructorPassword
} | ConvertTo-Json
$instructor = Invoke-RestMethod -Method Post -Uri "$base/api/auth/login" `
    -ContentType 'application/json' -Body $body
$instructorHeaders = @{ Authorization = "Bearer $($instructor.accessToken)" }
```

### Course and registration flow

```powershell
# List published future courses.
Invoke-RestMethod -Uri "$base/api/courses"

# Create a future course as the instructor: 201 Created.
$start = [DateTime]::UtcNow.AddDays(7)
$courseBody = @{
    title = 'Example course'
    description = 'A course for trying the API.'
    startsAtUtc = $start.ToString('o')
    endsAtUtc = $start.AddHours(2).ToString('o')
    location = 'Online'
    capacity = 2
    status = 'published'
}
$course = Invoke-RestMethod -Method Post -Uri "$base/api/courses" `
    -Headers $instructorHeaders -ContentType 'application/json' `
    -Body ($courseBody | ConvertTo-Json)

# View course details.
Invoke-RestMethod -Uri "$base/api/courses/$($course.id)"

# Register the participant: 201 Created.
$registration = Invoke-RestMethod -Method Post `
    -Uri "$base/api/courses/$($course.id)/registrations" `
    -Headers $participantHeaders

# View the participant's registrations.
Invoke-RestMethod -Uri "$base/api/registrations/mine" -Headers $participantHeaders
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
# Cancel the registration: 204 No Content.
Invoke-RestMethod -Method Delete `
    -Uri "$base/api/registrations/$($registration.id)" -Headers $participantHeaders

# Delete the course: 204 No Content.
Invoke-RestMethod -Method Delete `
    -Uri "$base/api/courses/$($course.id)" -Headers $instructorHeaders
```

Deleting the course also removes its cancelled registration history. The example participant account remains in the local database.

## AI use

I used both **ChatGPT** and **Claude** as support tools to understand error messages, review code, discuss architecture, and suggest improvements.

One example was the registration feature, where AI suggested different ways to prevent duplicate registrations. I compared the suggestions with the assignment requirements and adapted the solution to fit my own project structure and service layer. I also found that some generated code assumed a different project structure or used classes and method names that did not exist in my project, so I rewrote those parts to match my implementation.

Overall, I used AI as a learning and support tool rather than copying solutions directly. I tested and verified all changes myself using Swagger and my automated tests before including them in the final project.