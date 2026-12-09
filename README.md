# AI API

AI API is an independent AI service consumed over HTTP. Its goal is to centralize reusable AI capabilities —LLM, embeddings, semantic search, RAG, and MCP— without coupling to HabityFit or its sports domain.

HabityFit will be an external consumer:

```text
HabityFit API → AI API
```

## Current status

Early-stage project. It currently includes:

- Base API with health checks, ProblemDetails, and OpenAPI.
- Basic in-memory conversation management.
- Unit and integration tests.
- Continuous integration with GitHub Actions.

There is no LLM, embeddings, RAG, or MCP integration yet.

## Stack

- .NET 10
- ASP.NET Core
- Layered architecture: `Api`, `Application`, `Domain`, and `Infrastructure`
- xUnit

## Run

```bash
dotnet run --project src/AI.Api
```

The service is available at `http://localhost:5204`.

- Health: `GET /health`
- OpenAPI document: `GET /openapi/v1.json` in `Development`

## Tests

```bash
dotnet test AI.slnx -c Release
```

## Structure

```text
src/
  AI.Api/             HTTP API and composition
  AI.Application/     Use cases and contracts
  AI.Domain/          Entities and business rules
  AI.Infrastructure/  External implementations
tests/
  AI.Tests/           Unit and integration tests
```

## Limitations

Conversation storage is in memory and is lost when the service restarts. Decisions about the LLM provider, embeddings, vector database, and service-to-service authentication are still pending.
