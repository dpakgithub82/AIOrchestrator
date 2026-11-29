using Azure.Identity;
using EnterpriseAI.Api.Middleware;
using EnterpriseAI.Api.Security;
using EnterpriseAI.Contracts.Abstractions;
using EnterpriseAI.Repositories;
using EnterpriseAI.Services.DependencyInjection;
using Microsoft.Identity.Web;
using EnterpriseAI.Api;
var builder = WebApplication.CreateBuilder(args);

// ---- Azure Key Vault (secrets such as AzureOpenAI:ApiKey) - enabled when KeyVault:Uri is configured ----
var keyVaultUri = builder.Configuration["KeyVault:Uri"];
if (!string.IsNullOrWhiteSpace(keyVaultUri))
{
    builder.Configuration.AddAzureKeyVault(new Uri(keyVaultUri), new DefaultAzureCredential());
}

// ---- Application Insights - enabled when a connection string is configured ----
if (!string.IsNullOrWhiteSpace(builder.Configuration["ApplicationInsights:ConnectionString"]))
{
    builder.Services.AddApplicationInsightsTelemetry();
}

// ---- Authentication / authorization (Microsoft Entra ID) ----
var authEnabled = builder.Configuration.GetValue<bool>("Security:EnableAuth");
if (authEnabled)
{
    builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)
        .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));
}
builder.Services.AddAuthorization(options =>
{
    // When auth is disabled (local dev) policies pass; roles then come from X-User-* dev headers.
    options.AddPolicy("AiUser", p => p.RequireAssertion(c => !authEnabled || (c.User.Identity?.IsAuthenticated ?? false)));
    options.AddPolicy("Approver", p => p.RequireAssertion(c => !authEnabled || c.User.IsInRole("Approver") || c.User.IsInRole("Admin")));
    options.AddPolicy("Admin", p => p.RequireAssertion(c => !authEnabled || c.User.IsInRole("Admin")));
});

// ---- Layers: Repositories -> Services (AI Enablement Layer) -> API ----
builder.Services.AddEnterpriseRepositories();
builder.Services.AddAiEnablementServices(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUserContext, HttpUserContext>();
builder.Services.AddHostedService<RagIndexHostedService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
if (authEnabled) app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
