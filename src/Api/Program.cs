using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Api.Endpoints;
using Core;
using Core.Abstractions;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Instance = $"{ctx.HttpContext.Request.Method} {ctx.HttpContext.Request.Path}";
        if (!ctx.HttpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            ctx.ProblemDetails.Extensions.Remove("exception");
        }
    };
});

// Підключення з ConnectionStrings:AppDb + абсолютний шлях від кореня репозиторію
var raw = builder.Configuration.GetConnectionString("AppDb") ?? "Data Source=data/app.db";
var csb = new SqliteConnectionStringBuilder(raw);
if (!Path.IsPathRooted(csb.DataSource))
{
    var repoRoot = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", ".."));
    var full = Path.Combine(repoRoot, csb.DataSource);
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    csb.DataSource = full;
}

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(csb.ConnectionString));
builder.Services.AddScoped<ICatalogStore, EfCatalogStore>();

// CORS-політика для вебклієнта
var webOrigin = builder.Configuration["Cors:WebOrigin"] ?? "http://localhost:5090";
builder.Services.AddCors(o => o.AddPolicy("web", p => p
    .WithOrigins(webOrigin)
    .AllowAnyHeader()
    .AllowAnyMethod()));

// Реєстрація FluentValidation у DI
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// Єдиний стиль JSON (camelCase) та виведення кирилиці без \uXXXX
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
});

var app = builder.Build();

// Застосування міграцій у Development
using (var scope = app.Services.CreateScope())
{
    if (app.Environment.IsDevelopment())
    {
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
    }
}

// Єдина обробка винятків у форматі ProblemDetails (без stack trace у Production)
app.UseExceptionHandler(exceptionHandlerApp =>
{
    exceptionHandlerApp.Run(async context =>
    {
        var exceptionFeature = context.Features.Get<IExceptionHandlerFeature>();
        var ex = exceptionFeature?.Error;

        (int statusCode, string title, string detail) = ex switch
        {
            DomainException domainEx => (
                StatusCodes.Status409Conflict,
                "Conflict Error",
                domainEx.Message),
            DbUpdateException dbEx when IsUniqueConstraintViolation(dbEx) => (
                StatusCodes.Status409Conflict,
                "Conflict Error",
                "A record with the same unique value already exists."),
            ArgumentException argEx => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                argEx.Message),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                app.Environment.IsDevelopment()
                    ? ex?.Message ?? "An unexpected error occurred."
                    : "An unexpected error occurred.")
        };

        context.Response.StatusCode = statusCode;
        await Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: detail,
            instance: $"{context.Request.Method} {context.Request.Path}"
        ).ExecuteAsync(context);
    });
});

app.UseStatusCodePages();

// Реєструємо кодування для Windows-1251 (зручно для запитів із Git Bash)
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

app.Use(async (context, next) =>
{
    if (context.Request.ContentType != null &&
        context.Request.ContentType.Contains("application/json", StringComparison.OrdinalIgnoreCase) &&
        (HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method)))
    {
        using var ms = new MemoryStream();
        await context.Request.Body.CopyToAsync(ms);
        var rawBytes = ms.ToArray();

        if (rawBytes.Length > 0)
        {
            var bodyBytes = IsValidUtf8(rawBytes)
                ? rawBytes
                : Encoding.UTF8.GetBytes(Encoding.GetEncoding(1251).GetString(rawBytes));

            context.Request.Body = new MemoryStream(bodyBytes);
            context.Request.ContentLength = bodyBytes.Length;
        }
    }

    await next();
});

// Обов'язково до app.MapProducts()
app.UseCors("web");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapProducts();

app.Run();

static bool IsValidUtf8(byte[] bytes)
{
    try
    {
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        utf8.GetString(bytes);
        return true;
    }
    catch
    {
        return false;
    }
}

static bool IsUniqueConstraintViolation(DbUpdateException ex)
{
    if (ex.InnerException is SqliteException sqliteEx)
    {
        return sqliteEx.SqliteErrorCode == 19 ||
               sqliteEx.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase);
    }

    return ex.InnerException?.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) == true;
}

public partial class Program { }
