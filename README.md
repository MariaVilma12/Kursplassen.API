# Kursplassen API

Kursplassen is an ASP.NET Core REST API for publishing courses and managing participant registrations. Participants can register, log in and manage their own registrations. Instructors can create and manage courses they own.

## Prerequisites

- Docker Desktop with Docker Compose
- .NET 10 SDK for running tests
- `curl` and `jq` for the macOS example calls (`brew install jq` if needed)

## Run the application

From the project directory, run these two commands in macOS Terminal:

```sh
cp -n .env.example .env
docker compose up --build -d
```

On Windows, run these two commands in PowerShell:

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
docker compose up --build -d
```

The example passwords and JWT key are public and **for local development only**. Replace them with private, unique values before any deployment. The copy command preserves an existing `.env`; MySQL credentials must also match those already stored in an existing database volume. Changing `.env` does not update the database credentials.

The API is available at `http://localhost:5001` and Swagger at `http://localhost:5001/swagger`.

## Logs

Application logs continue to appear in the console. Warnings and errors, including authentication challenges that return 401, are also written to `logs/error.log`; when running with Docker Compose, the `logs` directory is mounted from the project directory so the file remains available on the host.

If another application is already using port 5001, Docker may report that the port is already allocated. Change `127.0.0.1:5001:8080` in `compose.yaml` to an available port, for example `127.0.0.1:5002:8080`. Leave the final `8080` unchanged, run `docker compose up -d`, and use `http://localhost:5002/swagger`. Update `base` in the example API calls below to the same port.

The application does not create users or courses automatically. Existing data in the Docker database volume is retained.

## Database

The project uses a database-first, SQL-managed approach. `schema.sql` defines the MySQL tables and relationships; EF Core models and mappings are maintained manually. EF Core migrations are not used.

Docker applies `schema.sql` when initializing a new, empty database volume. For an existing database created before the `participant_user_id` rename, back it up and run `Database/rename_registration_participant_column.sql` once against the `kursplassen` database before deploying the updated API.

## Tests

```text
dotnet test Tests/Kursplassen.API.Tests/Kursplassen.API.Tests.csproj
```

The xUnit unit tests cover participant account creation and duplicate-email rejection. The integration test sends an HTTP registration request to the API using an isolated EF Core in-memory database.

## Example API calls

Run these blocks in order in the same macOS Terminal session (zsh or bash). They require `curl` and `jq` and create a participant and a course in the local database. If a command fails, resolve the error before continuing.

### Promote a user to instructor

**Required before creating a course:** public registration creates participants only. Register a separate account first, then have a trusted database administrator promote it.

For local development, connect to MySQL:

```sh
docker compose exec db mysql -u root -p kursplassen
```

Enter the MySQL root password from `.env`, then run the following SQL, replacing the email with the registered account's email:

```sql
UPDATE users SET role = 'Instructor' WHERE email = 'your-instructor@example.com';
```

Exit MySQL with `exit`, then log in again to obtain an instructor token. Only trusted administrators should assign this role.

### Register and log in

```bash
base='http://localhost:5001'
email="example-$(uuidgen | tr '[:upper:]' '[:lower:]')@example.com"
password='Example9'
printf 'Instructor email: '
read -r instructor_email
printf 'Instructor password: '
read -rs instructor_password
printf '\n'

# Register a participant: 201 Created.
body=$(jq -n --arg email "$email" --arg password "$password" \
    '{email: $email, displayName: "Example Participant", password: $password}')
curl -fsS -X POST "$base/api/auth/register" \
    -H 'Content-Type: application/json' -d "$body"
printf '\n'

# Log in as the participant.
body=$(jq -n --arg email "$email" --arg password "$password" \
    '{email: $email, password: $password}')
participant=$(curl -fsS -X POST "$base/api/auth/login" \
    -H 'Content-Type: application/json' -d "$body")
participant_token=$(printf '%s' "$participant" | jq -er '.accessToken')

# Log in as the instructor.
body=$(jq -n --arg email "$instructor_email" --arg password "$instructor_password" \
    '{email: $email, password: $password}')
instructor=$(curl -fsS -X POST "$base/api/auth/login" \
    -H 'Content-Type: application/json' -d "$body")
instructor_token=$(printf '%s' "$instructor" | jq -er '.accessToken')
unset instructor_password
```

### Course and registration flow

```bash
# List published future courses.
curl -fsS "$base/api/courses"
printf '\n'

# Create a future course as the instructor: 201 Created.
starts_at=$(date -u -v+7d '+%Y-%m-%dT%H:%M:%SZ')
ends_at=$(date -u -v+7d -v+2H '+%Y-%m-%dT%H:%M:%SZ')
course_body=$(jq -n --arg start "$starts_at" --arg end "$ends_at" \
    '{title: "Example course", description: "A course for trying the API.",
      startsAtUtc: $start, endsAtUtc: $end, location: "Online",
      capacity: 2, status: "published"}')
course=$(curl -fsS -X POST "$base/api/courses" \
    -H "Authorization: Bearer $instructor_token" \
    -H 'Content-Type: application/json' -d "$course_body")
course_id=$(printf '%s' "$course" | jq -er '.id')
printf '%s\n' "$course"

# View course details.
curl -fsS "$base/api/courses/$course_id"
printf '\n'

# Register the participant: 201 Created.
registration=$(curl -fsS -X POST "$base/api/courses/$course_id/registrations" \
    -H "Authorization: Bearer $participant_token")
registration_id=$(printf '%s' "$registration" | jq -er '.id')
printf '%s\n' "$registration"

# View the participant's registrations.
curl -fsS "$base/api/registrations/mine" -H "Authorization: Bearer $participant_token"
printf '\n'
```

### Authorization and validation errors

```bash
# A participant cannot create a course: 403 Forbidden.
curl -sS -i -X POST "$base/api/courses" \
    -H "Authorization: Bearer $participant_token" \
    -H 'Content-Type: application/json' -d "$course_body"
printf '\n'

# An empty title is invalid: 400 Bad Request.
invalid_course=$(printf '%s' "$course_body" | jq '.title = ""')
curl -sS -i -X POST "$base/api/courses" \
    -H "Authorization: Bearer $instructor_token" \
    -H 'Content-Type: application/json' -d "$invalid_course"
printf '\n'
```

### Cancel and delete

```bash
# Cancel the registration: 204 No Content.
curl -fsS -X DELETE "$base/api/registrations/$registration_id" \
    -H "Authorization: Bearer $participant_token"

# Delete the course: 204 No Content.
curl -fsS -X DELETE "$base/api/courses/$course_id" \
    -H "Authorization: Bearer $instructor_token"
```

Deleting the course also removes its cancelled registration history. The example participant account remains in the local database. Tokens remain in the current shell until it is closed or you run `unset participant_token instructor_token participant instructor`.

## AI use

I used both **ChatGPT** and **Claude** as support tools to understand error messages, review code, discuss architecture, and suggest improvements.

One example was the registration feature, where AI suggested different ways to prevent duplicate registrations. I compared the suggestions with the assignment requirements and adapted the solution to fit my own project structure and service layer. I also found that some generated code assumed a different project structure or used classes and method names that did not exist in my project, so I rewrote those parts to match my implementation.

Overall, I used AI as a learning and support tool rather than copying solutions directly. I tested and verified all changes myself using Swagger and my automated tests before including them in the final project.