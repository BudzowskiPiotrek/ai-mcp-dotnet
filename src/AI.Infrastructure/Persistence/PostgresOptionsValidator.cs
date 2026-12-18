using Microsoft.Extensions.Options;

namespace AI.Infrastructure.Persistence;

public sealed class PostgresOptionsValidator : IValidateOptions<PostgresOptions>
{
    public ValidateOptionsResult Validate(string? name, PostgresOptions options)
    {
        return string.IsNullOrWhiteSpace(options.Postgres)
            ? ValidateOptionsResult.Fail("ConnectionStrings:Postgres is required.")
            : ValidateOptionsResult.Success;
    }
}
