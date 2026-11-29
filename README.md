# Kursplassen.API

ASP.NET Core 10 API for a course catalogue and participant registrations. Controllers use DTOs and delegate business rules and asynchronous EF Core access to services.

## Database

Run the API and MySQL together with Docker Compose; installing MySQL or `mysql.exe` on Windows is not required. Docker Desktop must be running. Copy the example environment file, set unique local database passwords, and replace the example JWT key with a random private key of at least 32 bytes before starting the stack:

```powershell
Copy-Item .env.example .env
notepad .env
$jwtBytes = New-Object byte[] 32
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($jwtBytes)
$jwtKey = [Convert]::ToBase64String($jwtBytes)
$rng.Dispose()
(Get-Content .env) -replace '^JWT_KEY=.*$', "JWT_KEY=$jwtKey" | Set-Content .env
docker compose up --build -d
docker compose ps
```

The API is available at `http://localhost:5000` and Swagger at `http://localhost:5000/swagger`. MySQL is available to Rider and other host tools at `localhost:3307`; inside Compose, the API connects to MySQL using the service name `db`. Port `3307` avoids conflicting with a local MySQL service on port `3306`. The named volume preserves database data when containers stop. `schema.sql` is automatically applied only when MySQL initializes a new, empty volume.

The schema is managed as SQL rather than EF migrations; apply SQL changes to the existing database yourself. The API does not modify the schema automatically. The application targets .NET 10 and uses the Microting MySQL EF Core provider, the Pomelo-compatible EF Core 10 fork recommended by the Pomelo project. Registration creation locks the course row while checking capacity so concurrent sign-ups cannot exceed the limit. Use `docker compose down` to stop the stack without deleting database data. Avoid `docker compose down -v` unless you intend to delete the database volume.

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

The integration test hosts the API with an isolated EF Core in-memory database; it does not connect to Docker or a production database.

Swagger UI is available at `/swagger`, and `/health` checks database connectivity. The login endpoint permits 10 requests per minute per client IP to reduce password-guessing attempts.

## API

- `POST /api/auth/register` creates a Participant account without authentication; `POST /api/auth/login` returns a JWT.
- `GET /api/courses` lists published future courses; `GET /api/courses/{courseId}` returns course details and active registration/available-place counts. Instructors can use the same details route to read their own unpublished courses.
- Instructors create courses with `POST /api/courses`, and can update or delete only their own courses with `PUT /api/courses/{courseId}` and `DELETE /api/courses/{courseId}`. Deletion is rejected while active registrations exist.
- Participants register with `POST /api/courses/{courseId}/registrations`, view their own registrations with `GET /api/registrations/mine`, and cancel only their own with `DELETE /api/registrations/{registrationId}`.
- `GET /health` checks database connectivity. Errors use Problem Details. Login is limited to 10 attempts per minute per client IP to reduce password-guessing attempts.

Send protected requests with `Authorization: Bearer <token>`. Public signup only creates Participants; promote a trusted account to Instructor through an administrative database operation, for example `UPDATE users SET role = 'Instructor' WHERE email = 'instructor@example.com';`. Passwords are hashed with ASP.NET Core's `PasswordHasher<User>`. Registration cancellation preserves the record and clears its active participant key so it can be re-registered without allowing duplicate active registrations.
