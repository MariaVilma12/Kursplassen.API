# Kursplassen API

Kursplassen is an ASP.NET Core REST API for publishing courses and managing participant registrations. Participants can register, log in and manage their own registrations. Instructors can create and manage courses they own.

## Prerequisites

- Docker Desktop with Docker Compose
- .NET 10 SDK for running tests
- `curl` and `jq` for the macOS API examples (`brew install jq` if needed)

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

If another application is already using port 5001, Docker may report that the port is already allocated. Change `127.0.0.1:5001:8080` in `compose.yaml` to an available port, for example `127.0.0.1:5002:8080`. Leave the final `8080` unchanged, run `docker compose up -d`, and use `http://localhost:5002/swagger`. Update `base` in [API_EXAMPLES.md](API_EXAMPLES.md) to the same port.

The application does not create users or courses automatically. Existing data in the Docker database volume is retained.

## Database

The project uses a database-first, SQL-managed approach. `schema.sql` defines the MySQL tables and relationships; EF Core models and mappings are maintained manually. EF Core migrations are not used.

Docker applies `schema.sql` when initializing a new, empty database volume. For an existing database created before the `participant_user_id` rename, back it up and run `Database/rename_registration_participant_column.sql` once against the `kursplassen` database before deploying the updated API.

## Tests

```text
dotnet test Tests/Kursplassen.API.Tests/Kursplassen.API.Tests.csproj
```

The xUnit unit tests cover participant account creation and duplicate-email rejection. The integration test sends an HTTP registration request to the API using an isolated EF Core in-memory database.

## API examples

See [API_EXAMPLES.md](API_EXAMPLES.md) for end-to-end `curl` examples, including registration, authentication, course management, and participant registrations.

## AI use

See [AI_USAGE.md](AI_USAGE.md) for the AI-use declaration.
