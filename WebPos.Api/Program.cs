using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using WebPos.Api.Middleware;
using WebPos.Api.Services;
using WebPos.Application;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Services;
using WebPos.Infrastructure;
using WebPos.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "WebPos API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            []
        }
    });
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("Client", policy => policy
        .WithOrigins(
            "http://localhost:5173",
            "https://localhost:5173",
            "http://127.0.0.1:5173",
            "https://127.0.0.1:5173")
        .SetIsOriginAllowed(origin =>
        {
            if (!builder.Environment.IsDevelopment() || !Uri.TryCreate(origin, UriKind.Absolute, out var uri))
            {
                return false;
            }

            return uri.Port == 5173 &&
                (uri.Host.StartsWith("192.168.", StringComparison.Ordinal) ||
                 uri.Host.StartsWith("10.", StringComparison.Ordinal) ||
                 uri.Host.StartsWith("172.", StringComparison.Ordinal));
        })
        .AllowAnyHeader()
        .AllowAnyMethod());
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddSingleton(new BarcodeOptions
{
    InternalPrefix = builder.Configuration["Barcode:InternalPrefix"] ?? "290",
    ScannerSubmitKey = builder.Configuration["Barcode:ScannerSubmitKey"] ?? "Enter",
    FocusAfterScan = builder.Configuration.GetValue("Barcode:FocusAfterScan", true),
    UnknownBarcodeQuickCreate = builder.Configuration.GetValue("Barcode:UnknownBarcodeQuickCreate", true),
    LabelPriceVisible = builder.Configuration.GetValue("Barcode:LabelPriceVisible", true),
    ConfirmPackageBarcode = builder.Configuration.GetValue("Barcode:ConfirmPackageBarcode", false)
});
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key ayarlı değil.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization(options =>
{
    foreach (var permission in BarcodePermissions.All)
    {
        options.AddPolicy(permission, policy => policy.RequireRole(BarcodePermissions.RolesFor(permission).Split(',')));
    }
    foreach (var permission in MobilePermissions.All)
    {
        options.AddPolicy(permission, policy => policy.RequireRole(MobilePermissions.RolesFor(permission).Split(',')));
    }
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();

    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("Client");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" })).AllowAnonymous();
app.MapGet("/health/ready", async (AppDbContext db, CancellationToken cancellationToken) =>
{
    var canConnect = await db.Database.CanConnectAsync(cancellationToken);
    return canConnect
        ? Results.Ok(new { status = "Ready" })
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();
app.MapControllers();
app.Run();
