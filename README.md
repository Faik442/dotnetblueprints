# DotnetBlueprints

[![CI](https://github.com/Faik442/dotnetblueprints/actions/workflows/ci.yml/badge.svg)](https://github.com/Faik442/dotnetblueprints/actions/workflows/ci.yml)

A reference **.NET 9** backend built the way I build production services: modular bounded contexts,
**DDD + Clean Architecture + CQRS**, event-driven integration with the **Outbox pattern**, and permission-based auth.

> Status: work in progress. The Auth and Sales modules are the most complete; Support is the newest.

## Modules

| Module | What it does |
|---|---|
| **Auth** | Companies, users, roles and permissions (multi-tenant). JWT access + refresh tokens, permission-based authorization, permission cache in Redis. |
| **Sales** | Offers and offer items with status workflow, soft delete, audit history, domain events published through an outbox. |
| **Support** | Consumes integration events and pushes updates to clients via **Server-Sent Events**. |
| **SharedKernel** | Base entity / aggregate types, audit interceptor, exceptions, Redis and security helpers shared by all modules. |
| **Elastic** | Elasticsearch client wrapper used for structured log search. |

Each module is split into `Domain` → `Application` → `Infrastructure` → `Api` projects.

## Tech

- **.NET 9, ASP.NET Core Web API**, EF Core (SQL Server, migrations)
- **CQRS with MediatR**: commands/queries per feature folder, pipeline behaviors (validation, logging), **FluentValidation**, AutoMapper
- **Messaging**: **MassTransit + RabbitMQ**, transactional **Outbox** for reliable event publishing
- **Caching**: Redis (StackExchange.Redis) for role/permission lookups
- **Auditing**: EF Core `SaveChanges` interceptor writes an audit history for every change
- **Observability**: Serilog → Elasticsearch
- **Tests**: xUnit, Moq, FluentAssertions, EF Core InMemory (182 unit tests on handlers and validators, run on every push)

## Structure

```
src/
  DotnetBlueprints.Auth/      Auth.Domain · Auth.Application · Auth.Infrastructure · Auth.Api
  DotnetBlueprints.Sales/     Sales.Domain · Sales.Application · Sales.Infrastructure · Sales.Api
  DotnetBlueprints.Support/   Support.Domain · Support.Application · Support.Infrastructure · Support.Api
  DotnetBlueprints.SharedKernel/
  DotnetBlueprints.Elastic/
tests/
  DotnetBlueprints.Auth.Tests/
  DotnetBluePrints.Sales.Tests/
```

## Run locally

Prerequisites: .NET 9 SDK, SQL Server, Redis, RabbitMQ (Elasticsearch optional).

```bash
git clone https://github.com/Faik442/dotnetblueprints.git
cd dotnetblueprints

# Infrastructure (example)
docker run -d -p 6379:6379 redis
docker run -d -p 5672:5672 -p 15672:15672 rabbitmq:3-management
docker run -d -p 1433:1433 -e ACCEPT_EULA=Y -e "MSSQL_SA_PASSWORD=YourStrong!Passw0rd" mcr.microsoft.com/mssql/server:2022-latest

# Your own connection string / keys go to user-secrets, not appsettings
dotnet user-secrets set "ConnectionStrings:DotnetBlueprints_Auth" "<connection string>" --project src/DotnetBlueprints.Auth/DotnetBlueprints.Auth.Api

dotnet build
dotnet test
dotnet run --project src/DotnetBlueprints.Auth/DotnetBlueprints.Auth.Api
```

The values in `appsettings*.json` are local development placeholders only.

## Roadmap

- [x] Layered modules, CQRS + MediatR pipeline behaviors
- [x] Role/permission model with Redis cache
- [x] Outbox + MassTransit flow between modules
- [x] Audit history via EF Core interceptor
- [x] Unit tests for Auth and Sales
- [x] GitHub Actions CI (build + tests)
- [ ] Docker Compose for the full stack
- [ ] Integration tests with Testcontainers
- [ ] Kubernetes manifests / Helm chart
