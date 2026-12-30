using Liber.Api;
using Liber.Application;
using Liber.Infrastructure;
using Liber.Infrastructure.Files;
using Liber.Infrastructure.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using Scalar.AspNetCore;
using Serilog;

if (args is [IsolatedPdfInspector.Command])
{
    await IsolatedPdfInspector.AnswerAsync(new PdfPigInspector(NullLogger<PdfPigInspector>.Instance));
    return;
}

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSerilog((_, logger) => logger.ReadFrom.Configuration(builder.Configuration));
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, typeof(Program).Assembly.Location);
builder.Services.AddApi();

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("Liber API"));
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await DatabaseInitializer.RunAsync(app.Services, migrate: app.Environment.IsDevelopment());

app.Run();

public partial class Program;
