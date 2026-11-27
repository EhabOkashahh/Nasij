using NasijGradProject.API.Extensions;
using NasijGradProject.API.Logging;

DotNetEnv.Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

builder.AddNasijGradProjectLogging();

builder.Services.RegisterAllServices(builder.Configuration);

var app = builder.Build();

await app.ConfigureWebApplicationMiddlewaresAsync();

app.Run();
