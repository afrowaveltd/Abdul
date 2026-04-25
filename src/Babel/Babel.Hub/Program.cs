using Babel.Hub.Hubs;
using Babel.Hub.Middleware;
using Babel.Hub.Models;
using Babel.Hub.Services;
using Faruq.Core.Eventing;
using Faruq.Core.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR(options =>
{
    options.MaximumReceiveMessageSize = 1048576;
    options.EnableDetailedErrors = true;
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowAnyOrigin();
        }
        else
        {
            policy.AllowAnyHeader()
                  .AllowAnyMethod()
                  .SetIsOriginAllowed(origin =>
                  {
                      var host = new Uri(origin).Host;
                      return host.StartsWith("10.0.0.") || host.StartsWith("10.");
                  })
                  .AllowCredentials();
        }
    });
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Authorization.AuthenticationStateProvider, Babel.Hub.Services.HttpContextAuthenticationStateProvider>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorization();

builder.Services.AddSingleton<EventAggregator>();
builder.Services.AddSingleton<ILdapAuthService, LdapAuthService>();
builder.Services.Configure<LdapConfig>(builder.Configuration.GetSection("Abdul:Hub:Ldap"));
builder.Services.AddSingleton<IClientRegistry, ClientRegistry>();
builder.Services.AddSingleton<ITransferOrchestrator, TransferOrchestrator>();
builder.Services.AddSingleton<IDemandQueueService, DemandQueueService>();
builder.Services.AddSingleton<DemandCacheManager>();
builder.Services.AddSingleton<TransferStateManager>();
builder.Services.AddSingleton<IFileSystemService, FileSystemService>();
builder.Services.Configure<DemandConfig>(builder.Configuration.GetSection("Abdul:Hub:Demand"));

builder.Services.AddHealthChecks()
    .AddCheck<HubHealthCheck>("hub_health", tags: new[] { "ready" });

builder.WebHost.UseUrls(
    "http://0.0.0.0:5100",
    "http://0.0.0.0:5101",
    "http://0.0.0.0:5102",
    "http://0.0.0.0:5103");

var app = builder.Build();

app.UseCors();
app.UseMiddleware<AuthMiddleware>();
app.UseAntiforgery();

app.MapHub<ControlHub>("/hubs/control");
app.MapHub<TransferHub>("/hubs/transfer");
app.MapHub<MonitorHub>("/hubs/monitor");
app.MapHub<FederationHub>("/hubs/federation");

app.MapHealthChecks("/health");

app.MapRazorComponents<Babel.Hub.Components.App>()
    .AddInteractiveServerRenderMode();

app.Run();