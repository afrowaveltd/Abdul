using Emin.Service.Cache;
using Emin.Service.Operations;
using Emin.Service.Providers;
using Microsoft.Extensions.Caching.Memory;
using System.Runtime.InteropServices;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<Emin.Service.EminConfig>(
    builder.Configuration.GetSection("Abdul:Emin"));

builder.Services.AddMemoryCache();

if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
{
    builder.Services.AddSingleton<IVfsProvider, DokanyVfsProvider>();
}
else
{
    builder.Services.AddSingleton<IVfsProvider, FuseVfsProvider>();
}

builder.Services.AddSingleton<VfsOperations>();
builder.Services.AddSingleton<MetadataCache>();
builder.Services.AddSingleton<PrefetchEngine>();
builder.Services.AddHostedService<Emin.Service.EminWorker>();

var host = builder.Build();
host.Run();