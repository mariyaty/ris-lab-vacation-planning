using RisVacationPlanning.Backend.Models;
using RisVacationPlanning.Backend.Services;
using RisVacationPlanning.Backend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<ApplicationDataContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<IApplicationInfoService, ApplicationInfoService>();
builder.Services.AddScoped<IVacationRequestService, VacationRequestService>();

var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception)
    {
        var logger = context.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("GlobalExceptionHandler");

        logger.LogError("Unhandled server error; path={Path}", context.Request.Path);

        if (!context.Response.HasStarted)
        {
            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Внутренняя ошибка сервера.",
                Detail = "Произошла непредвиденная ошибка. Повторите попытку позже."
            });
        }
    }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok("ok"))
    .WithName("Health")
    .WithTags("Health")
    .Produces<string>(StatusCodes.Status200OK);

app.MapGet("/db-health", async (ApplicationDataContext db) =>
{
    var canConnect = await db.Database.CanConnectAsync();
    return canConnect
        ? Results.Ok("PostgreSQL connection successful")
        : Results.Problem("PostgreSQL connection failed");
})
.WithName("DatabaseHealth")
.WithTags("Health");

app.MapGet("/info", (IApplicationInfoService infoService) =>
        Results.Ok(infoService.GetInfo()))
    .WithName("ApplicationInfo")
    .WithTags("Info")
    .Produces<ApplicationInfo>(StatusCodes.Status200OK);

app.MapControllers();
app.Run();
