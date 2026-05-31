using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.Authorization;
using Perfiles.Comun;
using Perfiles.Web.Auth;
using Perfiles.Web.Components;
using Perfiles.Web.Services;
using Polly;
using Polly.Extensions.Http;
using Serilog;

AsciiBanner.Print("12 . perfiles-modernized . WEB . Blazor Server . .NET 9");

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, _, c) => c
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddRazorComponents().AddInteractiveServerComponents();

builder.Services.AddScoped<TokenStore>();
builder.Services.AddScoped<PerfilesAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp =>
    sp.GetRequiredService<PerfilesAuthStateProvider>());
builder.Services.AddCascadingAuthenticationState();
// No AddAuthentication / AddAuthorization on purpose: auth for the Blazor
// UI flows through AuthenticationStateProvider + TokenStore (in-memory JWT).
// Protected pages enforce the check inline in OnInitialized.

builder.Services.AddHttpClient<ApiClient>((sp, http) =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5130";
    var timeout = int.TryParse(builder.Configuration["Api:TimeoutSeconds"], out var t) ? t : 30;
    http.BaseAddress = new Uri(baseUrl);
    http.Timeout = TimeSpan.FromSeconds(timeout);
    http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
})
.AddPolicyHandler(HttpPolicyExtensions
    .HandleTransientHttpError()
    .WaitAndRetryAsync(3, attempt => TimeSpan.FromMilliseconds(200 * Math.Pow(2, attempt))))
.AddPolicyHandler(HttpPolicyExtensions
    .HandleTransientHttpError()
    .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)));

var app = builder.Build();

app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
