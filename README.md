# AI API

AI API is an independent AI service consumed over HTTP. Its goal is to centralize reusable AI capabilities —LLM, embeddings, semantic search, RAG, and MCP— without coupling to HabityFit or its sports domain.

HabityFit will be an external consumer:

```text
HabityFit API → AI API
```

## Current status

Early-stage project. It currently includes:

- Base API with health checks, ProblemDetails, and OpenAPI.
- PostgreSQL conversation persistence with per-user ownership (EF Core, migrations are manual).
- LLM integration with OpenAI and Google, including tool calling through `POST /api/v1/assistant/query` (external provider API key required).
- Document ingestion, embedding generation through an OpenAI-compatible HTTP API (default: local Ollama `bge-m3`, 1024 dimensions), and vector storage with cosine similarity search on PostgreSQL/`pgvector`.
- RAG retrieval exposed internally to the assistant through the `rag_search` tool. There is no standalone RAG endpoint; `rag_search` must be enabled in `Tools:Enabled`.
- Unit and integration tests.
- Continuous integration with GitHub Actions.

MCP integration is not implemented yet.

## Stack

- .NET 10
- ASP.NET Core
- Layered architecture: `Api`, `Application`, `Domain`, and `Infrastructure`
- PostgreSQL with EF Core (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- PostgreSQL `pgvector` extension for vector storage (migration `AddVectorStore`)
- xUnit

## Run

```bash
dotnet run --project src/AI.Api
```

The service is available at `http://localhost:5204`.

- Health: `GET /health`
- OpenAPI document: `GET /openapi/v1.json` in `Development`

The service requires a PostgreSQL connection string (`ConnectionStrings:Postgres`) and fails at startup if it is missing. Set it externally (do not commit it):

```bash
export ConnectionStrings__Postgres="Host=localhost;Port=5432;Database=ai_api;Username=<user>;Password=<password>"
```

Migrations are applied manually; the service does not run migrations at startup.

## LLM and RAG configuration

Set credentials externally (do not commit them). OpenAI is the default LLM provider:

```bash
export Llm__Provider="OpenAI"
export Llm__OpenAi__ApiKey="<your-openai-api-key>"
export Llm__OpenAi__Model="gpt-4o-mini"
```

Embeddings use an OpenAI-compatible `/embeddings` endpoint. The default example targets local Ollama with `bge-m3`:

```bash
export Embeddings__BaseUrl="http://localhost:11434/v1/"
export Embeddings__Model="bge-m3"
export Embeddings__ApiKey="ollama"
```

To use Google instead:

```bash
export Llm__Provider="Google"
export Llm__Google__ApiKey="<your-google-ai-api-key>"
export Llm__Google__Model="gemini-3.5-flash"
```

Optional LLM settings use the provider section, for example `Llm__OpenAi__BaseUrl`, `Llm__OpenAi__TimeoutSeconds`, `Llm__OpenAi__MaxOutputTokens`, and the equivalent `Llm__Google__*` variables. Embedding settings: `Embeddings__TimeoutSeconds` and `Embeddings__ExpectedDimensions` (default `1024`).

Enable tools through the explicit allowlist, and optionally limit tool iterations:

Tools are registered but only exposed to the LLM when enabled through `Tools:Enabled`:

```bash
export Tools__Enabled__0="rag_search"
export Tools__Enabled__1="estimate_one_rep_max"
export Assistant__MaxToolIterations="4"
```

Available tools:

- `rag_search`: searches indexed documentation.
- `estimate_one_rep_max`: estimates 1RM from `weight` (kg) and `reps` (1–10) using the Brzycki formula.

Assistant endpoint: `POST /api/v1/assistant/query` with `ConversationId` and `Prompt`. The LLM may answer directly or call `rag_search`; the client receives only the final answer, not internal tool results or sources.

## Tests

```bash
dotnet test AI.slnx -c Release
```

The three PostgreSQL/`pgvector` vector store integration tests are skipped unless `AI_TEST_POSTGRES` points to a disposable database where migrations can run:

```bash
AI_TEST_POSTGRES="Host=localhost;Port=5432;Database=ai_test;Username=<user>;Password=<password>" dotnet test AI.slnx -c Release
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

Conversations are stored in PostgreSQL, schema migrations are manual, and the vector store requires the PostgreSQL `pgvector` extension (enabled by the `AddVectorStore` migration). The vector dimension is fixed at 1024. Document ingestion and embedding generation have no HTTP endpoints. RAG retrieval is available only through the assistant's `rag_search` tool when enabled, MCP is not implemented yet.
