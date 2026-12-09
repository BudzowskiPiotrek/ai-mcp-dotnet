using AI.Api.Authentication;

var builder = WebApplication.CreateBuilder(args);

// ----------------------------------------------------- Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// ----------------------------------------------------- API services
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

// ----------------------------------------------------- OpenAPI
builder.Services.AddOpenApi();

// ----------------------------------------------------- Application and Infrastructure
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ----------------------------------------------------- Authentication
builder.Services
    .AddAuthentication(ApiKeyAuthenticationOptions.Scheme)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
        ApiKeyAuthenticationOptions.Scheme,
        options => builder.Configuration.GetSection("Authentication").Bind(options));

// ----------------------------------------------------- HTTP Pipeline
var app = builder.Build();

// ----------------------------------------------------- Error handling
app.UseExceptionHandler();
app.UseStatusCodePages();

// ----------------------------------------------------- Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
// ----------------------------------------------------- Middleware
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
// ----------------------------------------------------- Endpoints
app.MapControllers();
app.MapHealthChecks("/health");
// ----------------------------------------------------- Run
app.Run();

public partial class Program;