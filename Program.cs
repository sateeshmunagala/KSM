using System;
using System.Globalization;
using KSM.Presentation.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NLog.Web;

// Stored times are India local time. Windows follows the machine time zone (IST on the VPS); on Linux pin the
// process to IST unless TZ is already set, so DateTime.Now behaves the same whatever the server time zone is.
if (!OperatingSystem.IsWindows() && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TZ")))
{
Environment.SetEnvironmentVariable("TZ", "Asia/Kolkata");
TimeZoneInfo.ClearCachedData();
}

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    // GenerateAssemblyInfo is off, so the default user-secrets lookup (assembly attribute) finds nothing.
    builder.Configuration.AddUserSecrets("ksm-presentation-secrets");
}
builder.Host.UseNLog();

var culture = new CultureInfo("en-AU");
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.DefaultThreadCurrentUICulture = culture;

// Runtime compilation lets .cshtml files edited on the server (e.g. via Plesk) take effect without a rebuild.
#pragma warning disable ASPDEPR003
builder.Services.AddControllersWithViews()
    .AddNewtonsoftJson(o => o.SerializerSettings.ContractResolver = new Newtonsoft.Json.Serialization.DefaultContractResolver())
    .AddRazorRuntimeCompilation();
#pragma warning restore ASPDEPR003
builder.Services.AddMemoryCache();
builder.Services.AddOutputCache(o =>
{
    o.AddPolicy(KSM.Presentation.Controllers.LegacyOutputCachePolicy.Name, new KSM.Presentation.Controllers.LegacyOutputCachePolicy());
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromMinutes(builder.Configuration.GetValue("Session:IdleTimeoutMinutes", 1000));
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = builder.Configuration["Authentication:LoginPath"] ?? "/Home/Login";
        o.AccessDeniedPath = o.LoginPath;
        o.Cookie.Name = builder.Configuration["Authentication:CookieName"] ?? ".ASPXFORMSAUTH";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        o.ExpireTimeSpan = TimeSpan.FromMinutes(builder.Configuration.GetValue("Authentication:ExpireMinutes", 52000));
        o.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

AppConfig.Initialize(app.Configuration, app.Services.GetRequiredService<IMemoryCache>(), app.Environment,
    app.Services.GetRequiredService<IOutputCacheStore>());

app.UseForwardedHeaders();
// Parity with the production web.config (customErrors mode="Off"): unhandled errors show the detailed error page.
app.UseDeveloperExceptionPage();

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.Use((context, next) => KSM.Presentation.Controllers.LegacyAuth.RestoreSessionAsync(context, next));
app.UseAuthorization();
app.UseOutputCache();

app.MapGet("/health", () => Results.Ok("healthy"));

app.MapControllerRoute(
    name: "Admin",
    pattern: "Home/satta-matka-admin/{id?}",
    defaults: new { controller = "Home", action = "SattaMatkaDashBoard" });

app.MapControllerRoute(
    name: "Default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
