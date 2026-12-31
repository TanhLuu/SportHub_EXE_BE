# SportHub API

Backend for billiard venues. One installation serves many venues: each has its own tables, staff,
shifts, and revenue, and can switch table lights through ESP8266 devices. Venues with a Premium
subscription also get AI-generated business advice.

Built with ASP.NET Core 8, EF Core, PostgreSQL, and SignalR. The web client is in
[SportHub_EXE_FE](https://github.com/TanhLuu/SportHub_EXE_FE).

## Architecture

| Project | Contents |
| --- | --- |
| `BidaPlatform.Domain` | Entities, enums, repository interfaces |
| `BidaPlatform.Application` | Use cases as MediatR commands and queries, FluentValidation rules |
| `BidaPlatform.Infrastructure` | EF Core, access checks, email, IoT and AI clients, background jobs |
| `BidaPlatform.Presentation` | Controllers, SignalR hubs, authentication, error handling |

## Roles

- **SuperAdmin** approves venues, assigns subscriptions, and configures the AI provider.
- **Manager** runs one venue: tables, staff accounts, shifts, revenue.
- **Staff** start and stop tables, take payments, and check in to their own shifts.

## Design decisions

- **Venue isolation.** Every use case loads the record first and asks `IVenueAccessChecker` whether
  the user may use the venue that record belongs to. Role and venue come from the database, so
  sending another venue id has no effect. SignalR groups are chosen from the token.
- **One session per table.** Starting and stopping change the table status with a conditional
  `UPDATE` in the same transaction as the session. If two people press the button together, one of
  them gets a 409.
- **Tokens.** Access tokens live 5 minutes. Refresh tokens are rotated on every use, and only
  their SHA-256 hash is stored. Password reset tokens are a separate type.
- **Personal data.** Names and emails are encrypted with AES-256 by EF Core value converters.
  Email uses a fixed IV so that it can be searched, which means that equal emails give equal
  ciphertext.
- **Devices.** The API sends HTTP commands to the device address, so only private IPv4 addresses
  are accepted.

## Run with Docker

```bash
cp .env.example .env   # then fill in the required values
docker compose up --build
```

To use the published image `ghcr.io/tanhluu/sporthub-api` instead of building it:

```bash
docker compose pull
docker compose up --no-build
```

The API listens on `http://localhost:7019`, with Swagger at `/swagger`. The SuperAdmin from `.env`
is created on the first start.

Set `DemoData__Enabled=true` and `DemoData__Password` to fill an empty database with 10 venues and
60 days of sessions. Sign in as `manager1@demo.local` or `staff1_1@demo.local` with that password.

## Run with the .NET SDK

You need .NET 8 and a PostgreSQL server. Fill in `.env` as above, including
`ConnectionStrings__DefaultConnection`, then:

```bash
dotnet run --project src/BidaPlatform.Presentation --launch-profile https
```

New accounts receive their first password by email, so creating them needs the `Email__*` settings.
Set `IoT__Enabled=true` only when the server is in the same network as the devices.

## Tests

```bash
dotnet test
```

The tests run the API against a real PostgreSQL container, so Docker must be running. They cover
venue isolation, concurrent start and stop, billing, account creation and locking, and the token
rules.
