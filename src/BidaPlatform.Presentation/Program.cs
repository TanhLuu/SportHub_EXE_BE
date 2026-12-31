using BidaPlatform.Application;
using BidaPlatform.Application.Interfaces;
using BidaPlatform.Infrastructure.Identity;
using BidaPlatform.Infrastructure.Seed;
using BidaPlatform.Presentation.Extensions;
using BidaPlatform.Presentation.Hubs;
using BidaPlatform.Presentation.Middlewares;
using BidaPlatform.Presentation.SignalR;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using System.Threading.RateLimiting;

DotEnv.Load();

var builder = WebApplication.CreateBuilder(args);

// Local file for development (ignored by git). Elsewhere use environment variables.
if (builder.Environment.IsDevelopment())
    builder.Configuration.AddJsonFile("appsettings.Secrets.json", optional: true, reloadOnChange: true);

// =====================================================
// REGISTER SERVICES
// =====================================================
builder.Services.AddAppServices(builder.Configuration);
builder.Services.AddSignalR();
builder.Services.AddSingleton<IUserIdProvider, NameIdentifierUserIdProvider>();
builder.Services.AddScoped<INotificationBroadcaster, NotificationBroadcaster>();
builder.Services.AddScoped<ITableNotifier, TableNotifier>();

// =====================================================
// MEDIATR + FLUENT VALIDATION
// =====================================================
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(ApplicationAssemblyMarker).Assembly));

builder.Services.AddValidatorsFromAssembly(typeof(ApplicationAssemblyMarker).Assembly);

builder.Services.AddTransient(
    typeof(IPipelineBehavior<,>),
    typeof(BidaPlatform.Application.Behaviors.ValidationBehavior<,>)
);

// =====================================================
// CORS (ONLY ONE – SIGNALR COMPATIBLE)
// =====================================================
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// =====================================================
// CONTROLLERS
// =====================================================
builder.Services.AddControllers(options =>
    {
        // FluentValidation reports missing fields with its own messages.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    })
    .AddJsonOptions(o =>
        o.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

// =====================================================
// RATE LIMITING – PASSWORD GUESSING AND EMAIL FLOODING
// =====================================================
var authRequestsPerMinute = builder.Configuration.GetValue("RateLimiting:AuthPerMinute", 10);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = authRequestsPerMinute,
            Window = TimeSpan.FromMinutes(1)
        }));
});

// =====================================================
// SWAGGER
// =====================================================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "BidaPlatform API",
        Version = "v1",
        Description = "BidaPlatform Backend API"
    });

    var jwtSecurityScheme = new OpenApiSecurityScheme
    {
        Scheme = "bearer",
        BearerFormat = "JWT",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Description = "Enter 'Bearer {token}'",
        Reference = new OpenApiReference
        {
            Id = "Bearer",
            Type = ReferenceType.SecurityScheme
        }
    };

    c.AddSecurityDefinition("Bearer", jwtSecurityScheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { jwtSecurityScheme, Array.Empty<string>() }
    });
});

var app = builder.Build();

// =====================================================
// AUTO MIGRATION + SEED
// =====================================================
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider
        .GetRequiredService<ILoggerFactory>()
        .CreateLogger("DbSeeder");

    await db.Database.MigrateAsync();
    await DbSeeder.SeedSuperAdminAsync(
        db, app.Configuration["SeedAdmin:Email"], app.Configuration["SeedAdmin:Password"], logger);

    if (app.Configuration.GetValue<bool>("DemoData:Enabled"))
        await DbSeeder.SeedDemoDataAsync(db, app.Configuration["DemoData:Password"], logger);
}
// =====================================================
// PIPELINE (ORDER IS CRITICAL)
// =====================================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "BidaPlatform API v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseRouting();

app.UseCors("AllowFrontend");

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<TableHub>("/hubs/tables");
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();

public partial class Program { }
