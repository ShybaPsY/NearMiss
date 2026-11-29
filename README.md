# NearMiss

[![CI](https://github.com/ShybaPsY/NearMiss/actions/workflows/ci.yml/badge.svg)](https://github.com/ShybaPsY/NearMiss/actions/workflows/ci.yml)

Workplace safety incident tracking: people report incidents and near misses, supervisors investigate them, assign corrective actions and close them once the cause is dealt with.

Built with ASP.NET Core MVC on .NET 10, Entity Framework Core and PostgreSQL, test-first: the domain and application layers have 100% line coverage, the business rules are also written as Gherkin scenarios, and integration tests run the real app against a real PostgreSQL.

**Live demo: https://nearmiss-demo.fly.dev**. Sign in with one of the shared sample accounts, or create a private test space for your own data. The sign-in page explains how the demo works; nothing there is a real company's data.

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

In Development the app runs in demo mode (below): it applies the migrations and builds the shared sample space with five people and ten incidents in every state, some of them overdue. The demo password is `NearMiss-demo-2026`.

## Demo mode

`Demo__Enabled=true` turns the app into the public demo:

- **Shared sample space.** Five one-click accounts (one per role) and ten sample incidents. Everyone who visits shares them, so they cannot be renamed, demoted or deactivated, and the whole space returns to the sample data at every start and every 6 hours.
- **Private test spaces.** Anyone can sign up and get their own space, where they are the admin and can add people. It can start empty or with a copy of the sample incidents and four colleagues nobody can sign in as. It is deleted with everything in it 30 days later. Sign-up closes when there are too many spaces, to keep the database small.
- **Terms.** Shown before sign-up (the time of acceptance is stored) and the first time a browser uses a sample account (a cookie remembers it): the sample space is public, test spaces are private but temporary, there are no backups, and no confidential or personal data should be entered.
- **Honesty.** A banner on every page says which kind of space you are in, and search engines are asked not to index the site.

A real installation (demo off) has none of this: no sign-up, no shared accounts, one workspace.

## Deploying to Fly.io

The demo runs as two Fly apps in `gru`: the web app (`fly.toml`) and its own PostgreSQL on a 1 GB volume (`deploy/fly/database/fly.toml`). The database has no public address; the web app reaches it through Flycast on Fly's private network. Both stop when idle and start on the next request, so an unused demo costs almost nothing.

```bash
fly apps create nearmiss-demo-db
fly volumes create pgdata --app nearmiss-demo-db --region gru --size 1
fly secrets set --app nearmiss-demo-db --stage POSTGRES_PASSWORD=<password>
fly deploy --config deploy/fly/database/fly.toml --ha=false --no-public-ips
fly ips allocate-v6 --private --app nearmiss-demo-db

fly apps create nearmiss-demo
fly secrets set --app nearmiss-demo --stage \
  "ConnectionStrings__NearMiss=Host=nearmiss-demo-db.flycast;Database=nearmiss;Username=nearmiss;Password=<password>;Timeout=30"
fly deploy --ha=false
```

The long connection timeout covers the database starting up after a quiet period.

## Tests

```bash
dotnet test                                  # Docker must be running for the integration tests
```

| Project                      | Tests | What it covers |
|------------------------------|------:|----------------|
| `NearMiss.Domain.Tests`      | 76    | Every rule of the incident workflow, on plain objects |
| `NearMiss.Application.Tests` | 85    | Use cases with in-memory fakes and a fake clock: permissions, nothing saved when a rule fails, details and allowed steps, search, paging, CSV export |
| `NearMiss.Specs`             | 17    | Gherkin scenarios (Reqnroll) describing reporting, investigating and closing in business terms |
| `NearMiss.IntegrationTests`  | 86    | EF Core against PostgreSQL 18 in Docker (Testcontainers), and the whole web app through `WebApplicationFactory`, driven like a browser: pages parsed with AngleSharp, forms submitted with their antiforgery tokens. Includes the security checks listed below |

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
- **Workspaces (multi-tenancy).** People and incidents belong to a workspace. EF Core global query filters limit every query to the signed-in person's workspace, and new rows are stamped with it on save; with no workspace, queries return nothing and saves are refused. The domain and application layers do not know about workspaces: it is a column only the database layer sees. Deleting a workspace removes everything in it through cascading foreign keys.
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
| Seeing another workspace | Global query filters on every incident query, workspace checks on people; tested with two workspaces side by side |

Behind a reverse proxy that terminates TLS, set `ReverseProxy__Enabled=true` so the app sees the client's address and scheme; cookies are then HTTPS-only. Leave it off when clients can reach the app directly, or they could fake those headers.

## Configuration

Environment variables (or `appsettings.json`):

| Setting                         | Default            | Purpose |
|---------------------------------|--------------------|---------|
| `ConnectionStrings__NearMiss`   | (required)         | PostgreSQL connection string |
| `Database__MigrateOnStartup`    | `false`            | Apply pending migrations at startup |
| `Demo__Enabled`                 | `false`            | Public demo mode (see above) |
| `Demo__Password`                | `NearMiss-demo-2026` | Password of the sample people |
| `Demo__ResetEvery`              | `06:00:00`         | How often the sample space returns to its sample data |
| `Demo__PrivateSpaceDays`        | `30`               | Lifetime of a private test space |
| `Demo__MaxPrivateSpaces`        | `200`              | Sign-up closes at this many live test spaces |
| `Admin__Email`, `Admin__Password`, `Admin__Name` | (none) | Create this admin when the database has no accounts |
| `Site__TimeZone`                | `America/Chicago`  | IANA time zone used to show and enter times |
| `RateLimiting__SignInPerMinute` | `10`               | Sign-in attempts per client address per minute |
| `ReverseProxy__Enabled`         | `false`            | Trust `X-Forwarded-For` and `X-Forwarded-Proto` (only behind a proxy) |

Migrations are created with the local tool: `dotnet tool restore`, then `dotnet ef migrations add <Name> -p src/NearMiss.Infrastructure -s src/NearMiss.Infrastructure -o Persistence/Migrations`. The tool writes a byte order mark at the start of the new files; remove it, or `build/check-ascii.sh` will point it out.

## Next steps

- Email notifications for new assignments and overdue actions (a background job with an outbox).
- Photo attachments on reports and on completed actions.
- A JSON API next to the pages, for a mobile reporting app.
- Number incidents per workspace. Ids are shared by all workspaces today, so the number in an address hints at how many incidents exist overall.
- Several sites inside a workspace, each with its own supervisors.
