using AI.Application.Documents;
using AI.Application.Llm;
using AI.Application.Rag.Dto;
using AI.Application.Vectors.Dto;
using AI.Tests.Infrastructure;
using AI.Tests.Llm;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AI.Tests.Rag;

public class RagApiTests
{
    private const string RagPath = "/api/v1/rag/query";

    [Fact]
    public async Task Query_ReturnsAnswerAndSources()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var factory = new RagWebApplicationFactory();
        var documentId = Guid.NewGuid();
        var chunkId = Guid.NewGuid();

        await factory.VectorStore.UpsertAsync(new VectorRecordDto(chunkId, [1f, 0f], CreateMetadata(documentId), "Contenido recuperado."));

        using var client = factory.CreateClientWithApiKey(ApiKeyWebApplicationFactory.FullAccessApiKey);

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.PostAsJsonAsync(RagPath, new
        {
            Question = "¿Qué dice la documentación?",
            MetadataFilters = new Dictionary<string, string>
            {
                [DocumentIngestionService.DocumentIdMetadataKey] = documentId.ToString("D")
            }
        });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<RagAnswerDto>();

        Assert.NotNull(result);
        Assert.True(result.HasContext);
        Assert.StartsWith("Response to:", result.Answer);

        var source = Assert.Single(result.Sources);
        Assert.Equal(chunkId, source.ChunkId);
        Assert.Equal(documentId, source.DocumentId);
        Assert.Equal("manual.md", source.FileName);
        Assert.Equal(0, source.ChunkIndex);
        Assert.Equal("Contenido recuperado.", source.Content);
    }

    [Fact]
    public async Task Query_WithoutApiKey_ReturnsUnauthorized()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var factory = new RagWebApplicationFactory();
        using var client = factory.CreateClient();

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.PostAsJsonAsync(RagPath, new
        {
            Question = "Consulta sin credenciales"
        });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Query_WithEmptyQuestion_ReturnsValidationProblemDetails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var factory = new RagWebApplicationFactory();
        using var client = factory.CreateClientWithApiKey(ApiKeyWebApplicationFactory.FullAccessApiKey);

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.PostAsJsonAsync(RagPath, new
        {
            Question = "   "
        });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Query_WhenLlmFails_ReturnsSafeProblemDetails()
    {
        //---------------------------------------------------------------------------------------------------------------- Arrange
        using var factory = new RagWebApplicationFactory
        {
            LlmClient = new StubLlmClient((_, _) => throw new LlmException(LlmFailure.ProviderError, "Sensitive provider detail"))
        };

        await factory.VectorStore.UpsertAsync(new VectorRecordDto(Guid.NewGuid(), [1f, 0f], null, "Contexto disponible."));

        using var client = factory.CreateClientWithApiKey(ApiKeyWebApplicationFactory.FullAccessApiKey);

        //---------------------------------------------------------------------------------------------------------------- Act
        var response = await client.PostAsJsonAsync(RagPath, new
        {
            Question = "Consulta con fallo del proveedor"
        });

        //---------------------------------------------------------------------------------------------------------------- Assert
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("Sensitive provider detail", body);

        var problem = JsonSerializer.Deserialize<ProblemDetails>(body, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.Equal(StatusCodes.Status502BadGateway, problem?.Status);
    }

    private static IReadOnlyDictionary<string, string> CreateMetadata(Guid documentId)
    {
        return new Dictionary<string, string>
        {
            [DocumentIngestionService.DocumentIdMetadataKey] = documentId.ToString("D"),
            [DocumentIngestionService.FileNameMetadataKey] = "manual.md",
            [DocumentIngestionService.ChunkIndexMetadataKey] = "0",
            [DocumentIngestionService.ChunkCountMetadataKey] = "1"
        };
    }
}
