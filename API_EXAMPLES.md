# API examples

Run these blocks in order in the same macOS Terminal session (zsh or bash). They require `curl` and `jq` and create a participant and a course in the local database. If a command fails, resolve the error before continuing.

## Promote a user to instructor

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

## Register and log in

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

## Course and registration flow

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
curl -fsS "$base/api/registrations/mine" \
    -H "Authorization: Bearer $participant_token"
printf '\n'
```

## Authorization and validation errors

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

## Cancel and delete

```bash
# Cancel the registration: 204 No Content.
curl -fsS -X DELETE "$base/api/registrations/$registration_id" \
    -H "Authorization: Bearer $participant_token"

# Delete the course: 204 No Content.
curl -fsS -X DELETE "$base/api/courses/$course_id" \
    -H "Authorization: Bearer $instructor_token"
```

Deleting the course also removes its cancelled registration history. The example participant account remains in the local database. Tokens remain in the current shell until it is closed or you run `unset participant_token instructor_token participant instructor`.
