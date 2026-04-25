using Atlas.Service;
using Atlas.Service.Connection;
using Atlas.Service.FileSystem;
using Atlas.Config;
using Faruq.Core.Eventing;
using Faruq.Core.Security;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<EventAggregator>();
builder.Services.AddSingleton<PhysicalFileSystemProvider>();
builder.Services.AddSingleton<IFileSystemProvider, SandboxFileSystemProvider>();
builder.Services.AddSingleton<IConnectionManager, ConnectionManager>();
builder.Services.AddSingleton<PathGuard>(sp =>
{
    var config = sp.GetRequiredService<AtlasConfig>();
    return new PathGuard(
        config.FileSystem.AllowedPaths,
        config.FileSystem.DeniedPaths,
        config.FileSystem.AllowCrossMount,
        config.FileSystem.FollowSymlinks
    );
});
builder.Services.Configure<AtlasConfig>(builder.Configuration.GetSection("Abdul:Atlas"));
builder.Services.AddSingleton(sp =>
{
    var opts = sp.GetRequiredService<IOptions<AtlasConfig>>();
    return opts.Value;
});
builder.Services.AddHostedService<AtlasWorker>();

var host = builder.Build();
host.Run();