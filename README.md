# PredictionApplicationNFL

CSCI 3110 Term Project, Fall 2026

## Authentication and authorization

Visitors can view the homepage, sign in, or register. All other pages and API routes require authentication. Registration assigns the `User` role and signs the account in. The email address is the account identifier. Admin Tools and Import Data require the `Admin` role. Identity handles password hashing, cookies, and a 15-minute lockout after five failed sign-in attempts. [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-9.0)

Saved team comparisons, prediction history, and prediction accuracy belong to the signed-in account. Apply the `AddSavedRecordOwners` migration when upgrading an existing database. Previously saved rows have no recorded owner and remain in the database without appearing in personal history.

### Local setup

Use the .NET 9 SDK or a later SDK with the .NET 9 ASP.NET Core runtime, PostgreSQL, and the EF Core 9 CLI. From the project root, use .NET User Secrets to set these values.

| User Secrets key | Environment variable | Value |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | Your PostgreSQL connection string |
| `BallDontLie:ApiKey` | `BallDontLie__ApiKey` | A valid BALLDONTLIE key for imports |
| `Admin:Email` | `Admin__Email` | An unused email address reserved for the administrator |
| `Admin:Password` | `Admin__Password` | A strong password with 12–128 characters, an uppercase letter, a lowercase letter, a digit, and a symbol |

For a local PostgreSQL instance, the connection string has the form `Host=localhost;Port=5432;Database=nfl_predictions;Username=postgres;Password=YOUR_PASSWORD`. Use the host, database, and credentials for your development instance. In PowerShell 7, save the full connection string without entering it directly into shell history.

```powershell
dotnet user-secrets set 'ConnectionStrings:DefaultConnection' (Read-Host 'PostgreSQL connection string' -MaskInput)
```

To provision an administrator locally, use `dotnet user-secrets set 'Admin:Email' (Read-Host 'Administrator email')` and `dotnet user-secrets set 'Admin:Password' (Read-Host -MaskInput 'Administrator password')`. User Secrets are for local development. Use `dotnet dev-certs https --trust` if needed.

Apply the migrations before starting the revised app. The migrations add saved team comparisons and then the Identity tables. For local development, the following commands read the Development configuration and User Secrets.

```powershell
dotnet ef database update -- --environment Development
dotnet watch --launch-profile https
```

On startup, the app creates the two roles if needed and provisions an administrator if both administrator settings are present. The supplied email must be unused or already belong to an Admin. An existing standard account with that email causes startup to stop with an explanation. Once provisioning succeeds, remove both administrator settings from the startup environment or User Secrets. The account and role assignments are stored in PostgreSQL, and restarting with the same settings preserves the existing password.

The previous README contained credentials. Rotate any values from that file that are still in use because they may remain in repository history.

### Existing Docker Compose deployment

The Compose definition is maintained outside this checkout. In that definition, pass the configuration variables above to the **web** service and source secrets from the deployment environment or a private environment file outside the repository. Supply the administrator settings for the first successful startup. Keep the existing PostgreSQL volume.

- Set `ReverseProxy__KnownProxy` to the immediate Nginx Proxy Manager IP address as seen by the web container. Keep that address stable. Configure the proxy to preserve the public host and forward `X-Forwarded-Proto: https` for HTTPS requests and `X-Forwarded-For` for the client address. Route public traffic through the HTTPS proxy and keep the web container's upstream port private. [ASP.NET Core forwarded headers](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-9.0)
- Mount a persistent volume on the web container, for example `nfl_identity_keys:/var/lib/nflpredictions/keys`, and set `DataProtection__KeyPath=/var/lib/nflpredictions/keys`. Give the app user read and write access, restrict access to the key files, and keep the mount across container replacements so cookies can still be decrypted. Declare the named volume in the top-level Compose `volumes` section. [ASP.NET Core Data Protection in Docker](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-9.0#persisting-keys-when-hosting-in-a-docker-container)

### Migrating the deployed database

Back up the existing PostgreSQL database. Apply migrations from an SDK host that can reach the deployed database with `ConnectionStrings__DefaultConnection` set to that database. Run `dotnet ef database update`, or generate an idempotent script with `dotnet ef migrations script --idempotent --output nfl-migrations.sql` and apply it with your PostgreSQL client. The `AddIdentity` migration adds seven Identity tables and indexes. Startup seeds the roles and optional administrator after the migration has been applied. [Applying EF Core migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying)

## Manual acceptance checks

Use a disposable PostgreSQL database and two separate browser sessions. For import testing, configure an active BALLDONTLIE key and use a season/week with games.

For direct HTTP checks, open the browser's Network panel and copy a form submission as cURL. Replay it in the intended session and edit the fields or remove the antiforgery token as described below. Keep the copied session cookie and token private.

1. As a visitor, open **Register** and create an account. Verify the homepage opens, the email and **Logout** appear in the navigation, and the email link opens **Account**. The role should be `User` in `AspNetUserRoles`; you can join to `AspNetRoles` by `RoleId` to verify.
2. Sign out. Register with the same email, including a case variation, and verify the duplicate message. Submit an invalid or missing email, a short password, then a valid password with a different confirmation. Verify the errors identify the affected fields. Try including `Role=Admin` in a registration POST and verify the account receives only `User`.
3. Visit `/Account` while signed out. Verify the login redirect. Enter an incorrect password, then the correct one and verify you return to Account. Use a disposable account to test lockout by submitting five incorrect passwords and then the correct password. Inspect the session cookie in browser developer tools with **Remember me** checked and unchecked. Check that an externally hosted `ReturnUrl` falls back to the homepage.
4. Use **Logout** and verify redirection to the homepage. Reload `/Account` and confirm a fresh login is required. From an authenticated session, verify a logout POST without the antiforgery token returns HTTP 400.
5. While signed out, visit `/Admin` and `/DataImport`. Verify the login redirect. Sign in as the standard user and verify both pages go to an access-denied page with HTTP 403. Verify the admin links are absent.
6. Send direct POST requests to `/DataImport/ImportTeams` and `/DataImport/ImportGames` as a visitor and as a standard user. Verify login and access-denied responses respectively. As admin, verify GET requests to those action URLs and POST requests missing the antiforgery token are rejected.
7. As the configured administrator, open **Admin dashboard** and **Data imports**. Import teams first, then games. Verify the reported counts and the imported rows. Submit an invalid week and confirm the form shows a validation error.
8. Restart with the same administrator settings. Verify exactly one `User` role, one `Admin` role, and one configured administrator account; verify the original password still works. In Docker, test that a remembered session still works after replacing the app container with the same database and key volumes.
9. While signed out, open the homepage and verify that only Home, Register, and Login appear in the navigation. Open `/Games`, `/Teams`, `/Predictions`, and `/api/games` directly and verify that each requires sign-in. Follow a login redirect from a filtered Games URL and verify that signing in returns to that URL with its filters. Use seeded NFL data to check that the protected pages display their records after login.
10. Open the signup, login, and import forms at a 320-pixel viewport and with browser zoom. Check that each form fits, the navigation toggle works, Tab reveals visible focus on each interactive control, and a screen reader associates the labels, password instructions, and validation errors with their fields. [WCAG 2.1](https://www.w3.org/TR/WCAG21/)
