using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVectorStore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS vector;");

            migrationBuilder.Sql(
                """
                CREATE TABLE vectors (
                    id uuid NOT NULL,
                    embedding vector(1536) NOT NULL,
                    metadata jsonb NOT NULL DEFAULT '{}'::jsonb,
                    created_at timestamp with time zone NOT NULL,
                    CONSTRAINT pk_vectors PRIMARY KEY (id)
                );
                """);

            migrationBuilder.Sql("CREATE INDEX ix_vectors_embedding_hnsw ON vectors USING hnsw (embedding vector_cosine_ops);");
            migrationBuilder.Sql("CREATE INDEX ix_vectors_metadata ON vectors USING gin (metadata);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS vectors;");
            migrationBuilder.Sql("DROP EXTENSION IF EXISTS vector;");
        }
    }
}
