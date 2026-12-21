using AI.Application.Embeddings;
using AI.Application.Llm;
using AI.Application.Vectors;
using AI.Tests.Documents.Fakes;
using AI.Tests.Llm;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AI.Tests.Infrastructure;

public sealed class RagWebApplicationFactory : ApiKeyWebApplicationFactory
{
    public IEmbeddingGenerator EmbeddingGenerator { get; set; } =
        new FakeEmbeddingGenerator(_ => [1f, 0f]);

    public IVectorStore VectorStore { get; set; } = new InMemoryVectorStore();

    public ILlmClient LlmClient { get; set; } = new FakeLlmClient();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmbeddingGenerator>();
            services.AddSingleton(EmbeddingGenerator);

            services.RemoveAll<IVectorStore>();
            services.AddSingleton(VectorStore);

            services.RemoveAll<ILlmClient>();
            services.AddSingleton(LlmClient);
        });
    }
}
