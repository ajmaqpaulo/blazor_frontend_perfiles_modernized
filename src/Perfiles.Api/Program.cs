using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;
using Perfiles.Api.Auth;
using Perfiles.Api.Endpoints;
using Perfiles.Api.Middleware;
using Perfiles.Comun;
using Perfiles.Datos;
using Perfiles.Datos.Repositorios;
using Perfiles.Negocio.Contratos;
using Perfiles.Negocio.Servicios;
using Prometheus;
using Serilog;

AsciiBanner.Print("12 . perfiles-modernized . API . .NET 9 . Minimal API . JWT . Dapper");

var builder = WebApplication.CreateBuilder(args);

// ── Logging ───────────────────────────────────────────────────────
builder.Host.UseSerilog((ctx, services, config) => config
    .ReadFrom.Configuration(ctx.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {RequestId} {Message:lj}{NewLine}{Exception}"));

// ── Configuracion ─────────────────────────────────────────────────
builder.Services.Configure<OpcionesBaseDatos>(builder.Configuration.GetSection("BaseDatos"));
builder.Services.Configure<JwtOpciones>(builder.Configuration.GetSection("Jwt"));

// ── DI ────────────────────────────────────────────────────────────
builder.Services.AddSingleton<ConexionFactory>();
builder.Services.AddScoped<EmpleadoRepositorio>();
builder.Services.AddScoped<DepartamentoRepositorio>();
builder.Services.AddScoped<UsuarioRepositorio>();

builder.Services.AddScoped<IEmpleadoService, EmpleadoService>();
builder.Services.AddScoped<IDepartamentoService, DepartamentoService>();
builder.Services.AddScoped<IAutenticacionService, AutenticacionService>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<IJwtTokenService>(sp => sp.GetRequiredService<JwtTokenService>());

// ── Auth ──────────────────────────────────────────────────────────
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        var sp = builder.Services.BuildServiceProvider();
        o.TokenValidationParameters = sp.GetRequiredService<JwtTokenService>().ConstruirParametros();
    });
builder.Services.AddAuthorization();

// ── CORS ──────────────────────────────────────────────────────────
var origenes = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins(origenes)
     .AllowAnyHeader()
     .AllowAnyMethod()
     .WithExposedHeaders("X-Request-Id")));

// ── Swagger ───────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "Perfiles API", Version = "v1" });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
    });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }]
            = Array.Empty<string>()
    });
});

// ── Health ────────────────────────────────────────────────────────
var connectionString = builder.Configuration["BaseDatos:ConnectionString"];
builder.Services.AddHealthChecks()
    .AddSqlServer(connectionString!, name: "sqlserver", tags: new[] { "ready" });

// ── Shutdown ──────────────────────────────────────────────────────
builder.Host.ConfigureHostOptions(o => o.ShutdownTimeout = TimeSpan.FromSeconds(20));

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<DomainExceptionMiddleware>();
app.UseCors();
app.UseHttpMetrics();
app.UseAuthentication();
app.UseAuthorization();

app.UseSwagger();
app.UseSwaggerUI();

app.MapAuth();
app.MapEmpleados();
app.MapDepartamentos();

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    Predicate = c => c.Tags.Contains("ready"),
});
app.MapMetrics("/metrics");
app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();
