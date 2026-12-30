using System;
using System.Globalization;
using System.IO;
using System.Threading;
using KSM.Presentation.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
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

// The data layer still has blocking database calls. Without a higher minimum the thread pool only adds a thread
// every half second under a burst, so requests queue and even /health stalls. Start with enough threads instead.
ThreadPool.GetMinThreads(out var minWorkerThreads, out var minCompletionThreads);
ThreadPool.SetMinThreads(Math.Max(minWorkerThreads, 100), Math.Max(minCompletionThreads, 100));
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

// Keep the cookie/antiforgery encryption keys on disk so a restart or deploy does not invalidate them.
builder.Services.AddDataProtection()
  .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")))
  .SetApplicationName("KSM");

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

KSM.Presentation.Controllers.LegacyAuth.InitLegacyCookieWindow(app.Environment.ContentRootPath, app.Logger);

AppConfig.Initialize(app.Configuration, app.Services.GetRequiredService<IMemoryCache>(), app.Environment,
    app.Services.GetRequiredService<IOutputCacheStore>());

app.UseForwardedHeaders();
// Detailed error pages (stack trace, source paths) only in Development. In Production visitors get a plain error page;
// the unhandled exception is still logged by the exception handler middleware.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler(errorApp => errorApp.Run(context =>
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "text/html; charset=utf-8";
        return context.Response.WriteAsync("<!DOCTYPE html><html><head><meta name=\"viewport\" content=\"width=device-width\" /><title>Error</title></head><body><h1>Error.</h1><h2>Something went wrong. Please try again.</h2><div><a href=\"/Home/Login\">Login</a> <a href=\"/Home/Index\">Home</a></div></body></html>");
    }));
}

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
