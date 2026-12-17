# AI API

AI API is an independent AI service consumed over HTTP. Its goal is to centralize reusable AI capabilities —LLM, embeddings, semantic search, RAG, and MCP— without coupling to HabityFit or its sports domain.

HabityFit will be an external consumer:

```text
HabityFit API → AI API
```

## Current status

Early-stage project. It currently includes:

- Base API with health checks, ProblemDetails, and OpenAPI.
- In-memory conversation management with per-user ownership.
- OpenAI LLM integration and `POST /api/v1/assistant/query` (requires external `Llm:ApiKey`).
- OpenAI embedding generation (`text-embedding-3-small`, requires external `Embeddings:ApiKey`), currently without an HTTP endpoint.
- Unit and integration tests.
- Continuous integration with GitHub Actions.

There is no vector storage, RAG, or MCP integration yet.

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

## OpenAI configuration

Set credentials externally (do not commit them):

```bash
export Llm__ApiKey="<your-openai-api-key>"
export Llm__Model="gpt-4o-mini"
export Embeddings__ApiKey="<your-openai-api-key>"
export Embeddings__Model="text-embedding-3-small"
```

Optional: `Llm__BaseUrl`, `Llm__TimeoutSeconds`, `Llm__MaxOutputTokens`, `Embeddings__BaseUrl`, `Embeddings__TimeoutSeconds`, `Embeddings__ExpectedDimensions` (default `1536`).
Assistant endpoint: `POST /api/v1/assistant/query` with `ConversationId` and `Prompt`.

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

Conversation storage is in memory and is lost when the service restarts. Decisions about embeddings, vector database, and later AI capabilities are still pending.
