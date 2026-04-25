using Emin.Service;
using Emin.Service.Cache;
using Emin.Service.Operations;
using Emin.Service.Providers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using System.Runtime.InteropServices;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<EminConfig>(
    builder.Configuration.GetSection("Abdul:Emin"));

builder.Services.AddSingleton(sp =>
    sp.GetRequiredService<IOptions<EminConfig>>().Value);

builder.Services.AddMemoryCache();

builder.Services.AddSingleton<MetadataCache>();
builder.Services.AddSingleton<PrefetchEngine>();
builder.Services.AddSingleton<VfsOperations>();
builder.Services.AddSingleton<DokanVfsOperations>();

if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
{
    builder.Services.AddSingleton<IVfsProvider, DokanyVfsProvider>();
}
else
{
    builder.Services.AddSingleton<IVfsProvider, FuseVfsProvider>();
}

builder.Services.AddHostedService<EminWorker>();

var host = builder.Build();
host.Run();