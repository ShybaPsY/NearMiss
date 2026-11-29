# NearMiss

[![CI](https://github.com/ShybaPsY/NearMiss/actions/workflows/ci.yml/badge.svg)](https://github.com/ShybaPsY/NearMiss/actions/workflows/ci.yml)

Workplace safety incident tracking: people report incidents and near misses, supervisors investigate them, assign corrective actions and close them once the cause is dealt with.

Built with ASP.NET Core MVC on .NET 10, Entity Framework Core and PostgreSQL, test-first: the domain and application layers have 100% line coverage, the business rules are also written as Gherkin scenarios, and integration tests run the real app against a real PostgreSQL.

![Incident page](docs/screenshots/incident.png)

## What it does

An incident moves through a small workflow, and every rule is enforced in the domain model:

```
Reported --(start investigation)--> Under investigation --(close)--> Closed
                                           ^                           |
                                           +---------(reopen)----------+
```

- **Reporting.** Anyone can report what happened, where, when, its type and how serious it was. A report cannot be dated in the future.
- **Deadlines.** The severity sets how long the investigation may take: critical 1 day, high 3, medium 7, low 14. An investigation without a root cause past its deadline is flagged as overdue.
- **Investigation.** A supervisor or admin names the investigator (who must be a supervisor or admin too), records the root cause and adds corrective actions, each with a person and a due date that is not in the past.
- **Corrective actions.** The assignee (or a manager) marks an action done with notes; a manager can cancel it with a reason. Open actions past their due date are flagged.
- **Closing.** Needs the root cause and no open actions. High and critical incidents also need at least one *completed* action, so they cannot be closed by cancelling everything.
- **History.** Every change is recorded with who did it and when; names are kept as they were at the time.

| Role       | Can                                                                                     |
|------------|-----------------------------------------------------------------------------------------|
| Reporter   | Report incidents, see their own reports and the incidents of actions assigned to them, complete their actions |
| Supervisor | Everything above, plus see all incidents and run investigations                          |
| Admin      | Everything above, plus add people, change roles and deactivate accounts                  |

People who may not see an incident get a 404, so they cannot learn that it exists.

| Dashboard | Incident list |
|-----------|---------------|
| ![Dashboard](docs/screenshots/dashboard.png) | ![Incident list](docs/screenshots/incidents.png) |

## Run it

**With Docker only** (app and database, with demo data):

```bash
docker compose --profile app up --build
```

Open http://localhost:8080 and pick one of the demo people on the sign-in page.

**For development** (.NET 10 SDK and Docker):

```bash
docker compose up -d db                      # PostgreSQL on localhost:5433
dotnet run --project src/NearMiss.Web        # http://localhost:5156
```

In Development the app applies the migrations and creates five demo people and ten incidents in every state, some of them overdue. The demo password is `NearMiss-demo-2026`.

## Tests

```bash
dotnet test                                  # Docker must be running for the integration tests
```

| Project                      | Tests | What it covers |
|------------------------------|------:|----------------|
| `NearMiss.Domain.Tests`      | 76    | Every rule of the incident workflow, on plain objects |
| `NearMiss.Application.Tests` | 85    | Use cases with in-memory fakes and a fake clock: permissions, nothing saved when a rule fails, details and allowed steps, search, paging, CSV export |
| `NearMiss.Specs`             | 17    | Gherkin scenarios (Reqnroll) describing reporting, investigating and closing in business terms |
| `NearMiss.IntegrationTests`  | 68    | EF Core against PostgreSQL 18 in Docker (Testcontainers), and the whole web app through `WebApplicationFactory`, driven like a browser: pages parsed with AngleSharp, forms submitted with their antiforgery tokens. Includes the security checks listed below |

Line coverage is 98% overall and 100% for `NearMiss.Domain` and `NearMiss.Application`. CI fails if either of those two drops below 95%.

CI also fails on formatting differences (`dotnet format`), on any package with a known vulnerability, and on any non-ASCII character in the source (`build/check-ascii.sh`), then builds the container image and smoke-tests it.

The history shows the test-first workflow: each feature has a commit with failing tests against stubs, followed by the commit that makes them pass.

```gherkin
Scenario: An open action keeps the incident open
    Given I am signed in as Sam Supervisor
    When I try to close the incident with "Mirror installed"
    Then I am told "1 corrective action is still open."
    And the incident is under investigation
```

## How it is built

```
src/
  NearMiss.Domain          Incident, CorrectiveAction, IncidentEvent: the rules. No dependencies.
  NearMiss.Application     Use cases (IncidentService), permissions, read models, CSV export.
                           Depends on the domain and on interfaces it defines.
  NearMiss.Infrastructure  EF Core + Npgsql: DbContext, mappings, migrations, repository,
                           SQL-side queries, ASP.NET Identity store.
  NearMiss.Web             ASP.NET Core MVC with Razor views, Identity cookies, authorization.
tests/
  NearMiss.Testing         Shared builders (An.Incident()...), in-memory fakes, test users.
```

Some decisions and why:

- **Rich domain model.** Entities have private setters and change only through methods that check the rules, so an incident can never be saved in an invalid state. Test data is built through the same methods.
- **Commands and queries are separate.** Changes go through `IncidentService`: load the aggregate, check the permission, apply the rule, save once. Lists and the dashboard are read-only queries projected straight to view models in SQL, with no tracking.
- **Optimistic concurrency.** PostgreSQL's `xmin` is the row version, and every change touches the incident row. History entries and actions are numbered per incident with unique indexes, so when two people save the same incident at once the second save fails instead of overwriting the first. The user is asked to reload.
- **Time is injected.** Everything uses `TimeProvider`; tests use `FakeTimeProvider` to make deadlines pass. Times are stored in UTC and shown in the configured site time zone.
- **One role per person.** A role column issued as a claim at sign-in, instead of Identity's role tables. The security stamp is checked on every request, so a deactivation or role change takes effect at once.
- **Validation in two places.** Data annotations give quick form feedback. The domain is the authority: when a rule fails, the page is shown again with the message next to the form and the typed text kept.

## Security

Each item below has a test that would fail without it.

| Threat | Protection |
|--------|------------|
| Pages without signing in | A fallback authorization policy requires a signed-in user on every endpoint; only sign-in, error pages, static files and `/health` are public |
| Doing more than the role allows | Policies on the controllers and checks in the application services; the pages only offer steps the user may take |
| Seeing other people's incidents | Reporters get a 404, not a 403, for incidents they may not see |
| Cross-site request forgery | Antiforgery token checked on every POST; `SameSite=Lax`, `HttpOnly` cookies |
| Cross-site scripting | Razor encodes all output; a Content Security Policy allows only the site's own scripts and styles, no inline script |
| Clickjacking | `frame-ancestors 'none'` and `X-Frame-Options: DENY` |
| SQL injection | All queries go through EF Core with parameters; `%` and `_` typed in the search are escaped |
| CSV (formula) injection | Exported cells starting with `= + - @`, tab or CR are prefixed with `'` |
| Over-posting | Forms bind to small form models; id, status, reporter and root cause cannot be set from a report |
| Open redirect | Only local return URLs are followed after sign-in |
| Password guessing | Lockout after 5 wrong passwords per account, and 10 sign-in attempts per minute per client address (429) |
| Account discovery | The same "Wrong email or password." message for unknown, wrong and deactivated accounts unless the password is right |
| Stale sessions | The security stamp is checked on every request; deactivating someone or changing their role ends their sessions |
| Lost updates | Optimistic concurrency (see above) |

Behind a reverse proxy that terminates TLS, set `ReverseProxy__Enabled=true` so the app sees the client's address and scheme; cookies are then HTTPS-only. Leave it off when clients can reach the app directly, or they could fake those headers.

## Configuration

Environment variables (or `appsettings.json`):

| Setting                         | Default            | Purpose |
|---------------------------------|--------------------|---------|
| `ConnectionStrings__NearMiss`   | (required)         | PostgreSQL connection string |
| `Database__MigrateOnStartup`    | `false`            | Apply pending migrations at startup |
| `Demo__Enabled`                 | `false`            | Seed demo people and incidents on an empty database, and offer one-click demo sign-in |
| `Demo__Password`                | `NearMiss-demo-2026` | Password of the demo people |
| `Admin__Email`, `Admin__Password`, `Admin__Name` | (none) | Create this admin when the database has no accounts |
| `Site__TimeZone`                | `America/Chicago`  | IANA time zone used to show and enter times |
| `RateLimiting__SignInPerMinute` | `10`               | Sign-in attempts per client address per minute |
| `ReverseProxy__Enabled`         | `false`            | Trust `X-Forwarded-For` and `X-Forwarded-Proto` (only behind a proxy) |

Migrations are created with the local tool: `dotnet tool restore`, then `dotnet ef migrations add <Name> -p src/NearMiss.Infrastructure -s src/NearMiss.Infrastructure -o Persistence/Migrations`. The tool writes a byte order mark at the start of the new files; remove it, or `build/check-ascii.sh` will point it out.

## Next steps

- Email notifications for new assignments and overdue actions (a background job with an outbox).
- Photo attachments on reports and on completed actions.
- A JSON API next to the pages, for a mobile reporting app.
- Several sites, each with its own supervisors.
