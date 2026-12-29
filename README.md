# MicroRabbit

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![CI](https://github.com/fernandojs8/.NET-Core-Microservices-RabbitMQ-MediatR-CleanArchitecture/actions/workflows/ci.yml/badge.svg)](https://github.com/fernandojs8/.NET-Core-Microservices-RabbitMQ-MediatR-CleanArchitecture/actions/workflows/ci.yml)
[![License](https://img.shields.io/badge/license-Apache%202.0-blue.svg)](LICENSE)
[![RabbitMQ](https://img.shields.io/badge/RabbitMQ-4.2-FF6600?logo=rabbitmq&logoColor=white)](https://www.rabbitmq.com/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)

**Reliable account transfers with transactional outbox, RabbitMQ, and Clean Architecture.**

MicroRabbit is a backend portfolio project in **C# / .NET 10**. Two ASP.NET Core APIs share SQL Server, EF Core, and RabbitMQ:

- **Banking** records transfers between accounts and writes the domain event in the same SQL transaction.
- **Transfer** keeps an independent audit log, updated asynchronously from those events.
- An optional **MVC dashboard** lists accounts, submits transfers, and shows the eventual audit log.

This is a local study and portfolio environment with fictional data. Authentication, real banking rails, and a proven cloud deployment are outside the current scope.

![MicroRabbit dashboard showing accounts, a transfer form, and the eventual audit log](docs/images/dashboard.png)

## What this project demonstrates

| Concern | Implementation |
| --- | --- |
| Clean Architecture | Separate API, Application, Domain, and Data projects for Banking and Transfer, plus shared bus contracts. |
| Transactional consistency | Debit, credit, and outbox insert commit together in BankingDB. |
| Reliable messaging | Publisher confirms, durable quorum queues, persistent messages, manual ack after persistence. |
| At-least-once delivery | Outbox republish on crash, consumer retries with delay, dead-letter after `MaxRetries`, idempotent log insert by `EventId`. |
| Concurrency | Distinct existing accounts, positive amounts with two decimal places, sufficient funds, destination balance cap, SQL locks for competing debits. |
| Operability | External configuration, health checks, Docker Compose with migrations, unit tests, SQL/RabbitMQ integration tests, and HTTP smoke tests in CI. |

MediatR 10.0.1 keeps the existing command pipeline. RabbitMQ.Client 6.8.1 keeps the current channel API; a move to the async 7.x client is a separate evolution. Historical samples in `Resources/FirstLesson` stay in the repository as course material and are not part of the modernized solution.

## Architecture

```mermaid
flowchart TD
    UI["MVC dashboard"] --> HTTP["POST /api/Banking"]
    HTTP --> TX["SQL transaction: debit, credit, outbox"]
    TX --> BANK["BankingDB"]
    BANK --> PUB["OutboxPublisher"]
    PUB --> MQ["RabbitMQ publisher confirm"]
    MQ --> HANDLER["TransferEventHandler"]
    HANDLER --> AUDIT["TransferDB: unique EventId"]
    HANDLER --> ACK["Ack after persistence"]
    MQ --> RETRY["TTL retry and dead-letter"]
```

![Architecture notes in the MVC dashboard](docs/images/architecture.png)

- Funds leave the source account and arrive in the destination **inside BankingDB**. Transfer is an audit consumer; it does not credit a second institution.
- HTTP **202** means the transfer is stored and the event is pending or in flight. It does not mean the audit log has already been written.
- The publisher marks an outbox row as published only after the broker confirms. A crash between publish and mark causes a republish; the unique `EventId` index keeps a single log row.
- The consumer acks only after a successful save. Failures go to a retry queue with TTL; after `MaxRetries` extra attempts they move to `.dead`. Quorum queues use dead-letter strategy `at-least-once` and overflow `reject-publish`.
- Delivery is **at least once**, with deduplication of the log side effect. Exactly-once processing and multi-node availability are outside the guarantees of this single-node demo.

### Solution layout

The [solution](Main%20Solution/MicroServicesRabbitMQ/MicroServicesRabbitMQ.sln) contains:

| Group | Responsibility |
| --- | --- |
| `MicroRabbit.Banking.Api` and `MicroRabbit.Transfer.Api` | HTTP, Swagger, health checks, configuration, and migrations. |
| `*.Application` | Application services and contracts. |
| `*.Domain` | Models, rules, commands, events, and interfaces. |
| `*.Data` | EF Core, transactions, outbox, and log deduplication. |
| `MicroServicesRabbitMQ.Domain.Core` | Bus contracts, messages, and event identity. |
| `MicroServicesRabbitMQ.Infrastructure.Bus` | Confirmed publish, consumer, retries, and resource cleanup. |
| `MicroServicesRabbitMQ.Infrastructure.IoC` | Dependency registration. |
| `MicroRabbit.Presentation.MVC` | Optional web dashboard. |
| `MicroRabbit.Tests` | Unit and integration tests. |

`TransferCreatedEvent` still lives in the Banking domain and is referenced by Transfer. Extracting versioned contracts into an independent project remains a useful next step.

## Tech stack

| Layer | Technology |
| --- | --- |
| Runtime | .NET 10, ASP.NET Core |
| APIs | REST, Swagger / OpenAPI, health checks |
| Domain flow | MediatR commands and events |
| Persistence | SQL Server 2022, EF Core 10 |
| Messaging | RabbitMQ 4.2, quorum queues, publisher confirms |
| UI | ASP.NET Core MVC dashboard |
| Packaging | Docker, Docker Compose |
| Quality | xUnit, GitHub Actions |

## Run locally with Docker

Prerequisites: Git, Docker Engine/Desktop, and Docker Compose v2. SQL Server images need a compatible host and enough memory for SQL Server plus the SDK build. The Compose path was prepared for Linux x64 and should be validated on your machine.

```bash
git clone https://github.com/fernandojs8/.NET-Core-Microservices-RabbitMQ-MediatR-CleanArchitecture.git
cd .NET-Core-Microservices-RabbitMQ-MediatR-CleanArchitecture
cp .env.example .env
# Choose local passwords in .env before starting.
docker compose up --build -d
```

Compose waits for healthy SQL Server and RabbitMQ, runs migrations in separate jobs, seeds two demo accounts when the Accounts table is empty, then starts the APIs and the MVC dashboard. `.env` is gitignored. Example passwords are for local use only. Ports bind to `127.0.0.1`.

| Service | Local address |
| --- | --- |
| MVC dashboard | http://localhost:5004 |
| Banking Swagger | http://localhost:5000/swagger/index.html |
| Transfer Swagger | http://localhost:5002/swagger/index.html |
| RabbitMQ Management | http://localhost:15672 — credentials from `.env` |
| Liveness | `/health/live` — process is up |
| Readiness | `/health/ready` — SQL reachable; Transfer also requires an open consumer connection/channel |

Banking readiness does not require the broker: the outbox lets the API accept transfers while publish is temporarily unavailable. Pending outbox rows still need monitoring.

### Demo flow

Compose inserts two fictional accounts on a fresh database: Checking `1000.00` and Savings `250.00`. Open the dashboard, transfer `25.00` from Checking to Savings, then refresh until the Transfer log shows the event.

On a **disposable** environment with Python 3 and curl, you can also run:

```bash
bash scripts/smoke.sh
```

The script creates two extra accounts, posts a transfer of `25`, waits for the log, and asserts balances `75` / `25`. It writes test data to the local database.

To inspect and stop:

```bash
docker compose logs -f banking transfer mvc
docker compose down
```

Volumes keep data. Removing volumes is a separate decision; CI deletes only its own disposable volumes when the job ends.

## API examples

List accounts:

```bash
curl http://localhost:5000/api/Banking
```

Create a transfer:

```bash
curl -i -X POST http://localhost:5000/api/Banking \
  -H "Content-Type: application/json" \
  -d "{\"fromAccount\":1,\"toAccount\":2,\"transferAmount\":25}"
```

A successful request returns **202** with a message that the transfer is stored and event publication is pending or in progress.

Read the audit log:

```bash
curl http://localhost:5002/api/Transfer
```

Validation failures return **400**, missing accounts **404**, and insufficient funds or balance-cap violations **409**.

## Run with the .NET SDK

[global.json](global.json) selects .NET 10 and allows later feature bands. SQL Server and RabbitMQ must be reachable.

```bash
dotnet restore "Main Solution/MicroServicesRabbitMQ/MicroServicesRabbitMQ.sln"
dotnet build "Main Solution/MicroServicesRabbitMQ/MicroServicesRabbitMQ.sln" -c Release
```

Set `ConnectionStrings__BankingDbConnection`, `ConnectionStrings__TransferDbConnection`, and `RabbitMQ__HostName`, `RabbitMQ__Port`, `RabbitMQ__UserName`, `RabbitMQ__Password`, `RabbitMQ__VirtualHost`, `RabbitMQ__MaxRetries`, and `RabbitMQ__RetryDelayMilliseconds` for your environment. Keep credentials out of source control.

Apply migrations once per database before starting the APIs:

```bash
dotnet run --project "Main Solution/MicroServicesRabbitMQ/MicroRabbit.Banking.Api" -- --migrate
dotnet run --project "Main Solution/MicroServicesRabbitMQ/MicroRabbit.Transfer.Api" -- --migrate
```

Then run each API in its own terminal with `dotnet run --project` and the same path, without `--migrate`. Development profiles use HTTPS on Banking `5001` and Transfer `5003`; confirm the URLs printed in the terminal. Compose uses internal HTTP with `DisableHttpsRedirection=true`.

For the MVC dashboard, set `BankingApi__BaseUrl` (default `https://localhost:5001`) and `TransferApi__BaseUrl` (default `https://localhost:5003`), then run `MicroRabbit.Presentation.MVC`. Trust the local development certificate for HTTPS.

### Existing databases and queues

- Historical migrations are preserved. The later migration adds the outbox and backfills distinct IDs on old logs before creating the unique index. Back up and review generated SQL before applying it to databases that hold important data.
- New queues use the `.v2` suffix to avoid colliding with older non-durable queues. Old messages are not migrated automatically; inspect the backlog and plan an explicit contract/ID conversion.
- Avoid automatic migration rollback: it would drop the outbox and event IDs. Prefer an application rollback that still matches the schema, or a tested forward fix.

## Tests and CI

```bash
dotnet test "Main Solution/MicroServicesRabbitMQ/MicroRabbit.Tests/MicroRabbit.Tests.csproj" -c Release
```

Without infrastructure, integration tests are reported as **skipped**. To run them, provide SQL Server with permission to create and drop test databases, plus a local RabbitMQ broker:

```bash
export RUN_INTEGRATION_TESTS=true
export TEST_SQL='Server=localhost;User Id=sa;Password=YOUR_LOCAL_TEST_PASSWORD;TrustServerCertificate=True'
dotnet test "Main Solution/MicroServicesRabbitMQ/MicroRabbit.Tests/MicroRabbit.Tests.csproj" -c Release
```

The SQL suite creates uniquely named databases and drops them at the end. The RabbitMQ suite uses local guest/guest and a queue exclusive to the test type; `TEST_RABBIT_VHOST` selects a test vhost. Compose uses its own credentials. For this direct test, provide a broker with local guest access or adjust the suite options.

[CI](.github/workflows/ci.yml) builds, runs SQL/RabbitMQ tests, and publishes the apps as a packaging check. A second job builds the containers and runs the HTTP smoke flow, including outbox consumption. TRX results are stored as artifacts. See the [workflow runs](https://github.com/fernandojs8/.NET-Core-Microservices-RabbitMQ-MediatR-CleanArchitecture/actions) for the latest status.

## Current limits

- The APIs have no authentication or authorization. Compose is a local demonstration; add identity and permissions before any public exposure.
- Deduplication applies to **events**, not HTTP requests. A new POST is a new transfer. Avoid blind retries of a request whose outcome is unknown. An HTTP idempotency key is the production follow-up.
- One outbox publisher per instance can republish an event at the same time as another publisher. The consumer tolerates duplicates. The outbox does not yet claim batches with leases, archive published rows, or emit lag metrics.
- Transient SQL failures and deadlocks propagate to the caller. The financial operation is not retried automatically without HTTP idempotency.
- Local SQL Server and RabbitMQ run as single nodes. Volumes, confirms, and quorum queues do not replace backup, replication, and tested recovery.
- Structured logs correlate publish and consume by `EventId`. There is no OpenTelemetry pipeline, dashboard, or measured latency target yet.
- Replaying the DLQ needs investigation and a controlled republish that preserves `EventId`.

### Cloud evolution

The Dockerfile, external configuration, and health checks prepare the apps for a later deployment. Provider choice, identity, secret storage, ingress TLS, infrastructure as code, deploy/rollback, backups, and observability are still open. No paid resources were provisioned, and no production performance numbers or live URLs are claimed.

## License

[Apache License 2.0](LICENSE). Historical samples remain in the repository as educational material.
