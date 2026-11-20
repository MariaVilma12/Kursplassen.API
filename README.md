# Kursplassen.API

ASP.NET Core 8 API for a course catalogue and participant registrations. Controllers use DTOs and delegate business rules and asynchronous EF Core access to services.

## Database

Install MySQL 8+ (including the MySQL command-line client) and make sure `mysql.exe` is on your `PATH`. In PowerShell, verify it is available with `Get-Command mysql`. If it is installed but not on `PATH`, use its full path; for example:

```powershell
Get-Content .\schema.sql | & "C:\Program Files\MySQL\MySQL Server 8.0\bin\mysql.exe" -u root -p
```

Adjust the path to match your MySQL installation. This creates the database and tables from the checked-in schema.

The schema is managed as SQL rather than EF migrations; apply `schema.sql` to a new database and back it up before future schema changes. The API does not modify the schema automatically. Registration creation locks the course row while checking capacity so concurrent sign-ups cannot exceed the limit.

## Run

Set the connection string and a private JWT signing key of at least 32 bytes (do not commit secrets). The configured MySQL connection uses UTC for `DATETIME` values:

```powershell
$env:ConnectionStrings__Kursplassen = "Server=localhost;Port=3306;Database=kursplassen;User=root;Password=your-password;"
$jwtBytes = New-Object byte[] 32
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($jwtBytes)
$env:Jwt__Key = [Convert]::ToBase64String($jwtBytes)
$rng.Dispose()
dotnet run
```

Swagger UI is available at `/swagger`, and `/health` checks database connectivity. The login endpoint permits 10 requests per minute per client IP to reduce password-guessing attempts.

## API

- `POST /api/auth/register` creates a Participant account without authentication; `POST /api/auth/login` returns a JWT.
- `GET /api/courses` lists published courses that have not started; `GET /api/courses/{courseId}` returns published course details, including active participant count and available places. Instructors can list their courses at `GET /api/courses/mine`, create with `POST /api/courses`, and update/delete only their own courses.
- Participants use `POST /api/courses/{courseId}/registrations`, `GET /api/registrations/mine`, and `DELETE /api/registrations/{registrationId}`. A course can be deleted only when it has no active registrations. Responses use Problem Details for API errors.

Send protected requests with `Authorization: Bearer <token>`. Public signup only creates Participants; promote a trusted account to Instructor through an administrative database operation, for example `UPDATE users SET role = 'Instructor' WHERE email = 'instructor@example.com';`. Passwords are hashed with ASP.NET Core's `PasswordHasher<User>`. Registration cancellation preserves the record and clears its active participant key so it can be re-registered without allowing duplicate active registrations.
