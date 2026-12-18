namespace AI.Infrastructure.Persistence;

public sealed class PostgresOptions
{
    public const string SectionName = "ConnectionStrings";

    public string Postgres { get; set; } = string.Empty;
}
