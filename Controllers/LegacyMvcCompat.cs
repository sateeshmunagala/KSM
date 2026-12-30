using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using KSM.Presentation.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace KSM.Presentation.Controllers
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class ValidateJsonRequestAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!context.ModelState.IsValid || !context.ActionArguments.TryGetValue("request", out var request) || request == null)
            {
                context.Result = new BadRequestObjectResult(new { message = "Invalid JSON request." });
            }
        }
    }

    public enum JsonRequestBehavior
    {
        AllowGet,
        DenyGet
    }

    // Replaces MVC 5 [OverrideActionFilters] for actions that bypass the global view-data filter.
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public sealed class OverrideActionFiltersAttribute : Attribute
    {
    }

    public abstract class LegacyControllerBase : Controller
    {
        protected JsonResult Json(object data, JsonRequestBehavior behavior)
        {
            return Json(data);
        }

        protected async Task SignInUserAsync(UserModel user, bool setLegacyCookie = false)
        {
            HttpContext.Session.SetUser(user);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                LegacyAuth.CreatePrincipal(user),
                new AuthenticationProperties { IsPersistent = true });
            if (setLegacyCookie)
                LegacyAuth.SetLegacyCookie(HttpContext, user);
        }

        // Registration auto-logs the new user into the session (master behaviour). Role flags are not taken
        // from the posted form: they are cleared before the account is created and before it enters the session.
        protected static UserModel AsNewlyRegisteredUser(UserModel user)
        {
            user.IsAdmin = false;
            user.IsClient = false;
            user.IsUserExpert = false;
            return user;
        }

        protected async Task SignOutUserAsync()
        {
            HttpContext.Session.SetUser(null);
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Response.Cookies.Delete(LegacyAuth.LegacyCookieName);
        }
    }

    public static class LegacyAuth
    {
        // Same name, value and lifetime as the .NET Framework site so existing browser cookies keep users logged in.
        public const string LegacyCookieName = "SattaMatkav2";
        private const int LegacyCookieTimeoutMinutes = 525600;

        public static ClaimsPrincipal CreatePrincipal(UserModel user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.UserName ?? string.Empty)
            };
            if (user.IsAdmin)
                claims.Add(new Claim(ClaimTypes.Role, "Admin"));
            if (user.IsClient)
                claims.Add(new Claim(ClaimTypes.Role, "Client"));
            if (user.IsUserExpert)
                claims.Add(new Claim(ClaimTypes.Role, "Expert"));
            return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        }

        public static void SetLegacyCookie(HttpContext context, UserModel user)
        {
            context.Response.Cookies.Append(LegacyCookieName, user.UserName.Trim(), new CookieOptions
            {
                Expires = DateTimeOffset.Now.AddMinutes(LegacyCookieTimeoutMinutes),
                Secure = true,
                SameSite = SameSiteMode.Lax,
                HttpOnly = false,
                IsEssential = true
            });
        }

        /// <summary>
        /// Replaces the MVC 5 [AutoLogin] filter. Runs between authentication and authorization so that
        /// a session restored from the legacy cookie is visible to [Authorize].
        /// </summary>
        public static async Task RestoreSessionAsync(HttpContext context, Func<Task> next)
        {
            var endpoint = context.GetEndpoint();
            var action = endpoint?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>();
            if (action != null)
            {
                var sessionUser = context.Session.GetUser();
                var autoLoginApplies = string.Equals(action.ControllerName, "Home", StringComparison.OrdinalIgnoreCase)
                    && endpoint.Metadata.GetMetadata<OverrideActionFiltersAttribute>() == null;
                if (sessionUser == null && autoLoginApplies
                    && context.Request.Cookies.TryGetValue(LegacyCookieName, out var userName)
                    && !string.IsNullOrEmpty(userName))
                {
                    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("KSM.AutoLogin");
                    var loginUrl = context.Request.PathBase + "/Home/Login";
                    try
                    {
                        var repository = new Repository.UserRepository(
                            context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger<Repository.UserRepository>(),
                            context.RequestServices.GetRequiredService<ILoggerFactory>(),
                            context.RequestServices.GetService<IMemoryCache>());
                        var userId = await repository.GetUserIdByNameAsync(userName);
                        var user = await repository.GetUserModelByIdAsync(userId);
                        if (user == null)
                        {
                            context.Response.Redirect(loginUrl, permanent: true);
                            return;
                        }
                        context.Session.SetUser(user);
                        sessionUser = context.Session.GetUser();
                        logger.Info("Auth Cookie is found,but session is null for user : " + userName + " And now session is created for User with " + userId);
                    }
                    catch (Exception ex)
                    {
                        logger.Error("Can't decrypt cookie! {0}", ex.Message);
                        context.Response.Redirect(loginUrl);
                        return;
                    }
                }
                // The legacy site authorized purely from Session["User"]; mirror that for [Authorize].
                if (sessionUser != null && context.User?.Identity?.IsAuthenticated != true)
                    context.User = CreatePrincipal(sessionUser);
            }
            await next();
        }
    }

    public static class UserSessionExtensions
    {
        private const string UserSessionKey = "AuthenticatedUser:v2";

        public static UserModel GetUser(this ISession session)
        {
            var json = session.GetString(UserSessionKey);
            return json == null ? null : JsonSerializer.Deserialize<UserModel>(json);
        }

        public static void SetUser(this ISession session, UserModel user)
        {
            if (user == null)
            {
                session.Remove(UserSessionKey);
                return;
            }

            var sessionUser = new UserModel
            {
                UserId = user.UserId,
                IsAdmin = user.IsAdmin,
                IsUserExpert = user.IsUserExpert,
                UserName = user.UserName,
                MobileNumber = user.MobileNumber,
                EmailId = user.EmailId,
                IsActive = user.IsActive,
                IsBlocked = user.IsBlocked,
                IsApproved = user.IsApproved,
                CreatedDate = user.CreatedDate,
                UpdatedDate = user.UpdatedDate,
                ImageUrl = user.ImageUrl,
                Gender = user.Gender,
                City = user.City,
                DateOfBirth = user.DateOfBirth,
                TotalForumPosts = user.TotalForumPosts,
                TotalExpertForumPosts = user.TotalExpertForumPosts,
                IsClient = user.IsClient,
                ImagePath = user.ImagePath,
                IsOTPVerified = user.IsOTPVerified
            };

            session.SetString(UserSessionKey, JsonSerializer.Serialize(sessionUser));
        }
    }

    public static class LegacyLoggerExtensions
    {
        public static void Info(this ILogger logger, string message)
        {
            logger.LogInformation("{Message}", message);
        }

        public static void Error(this ILogger logger, string message)
        {
            logger.LogError("{Message}", message);
        }

        public static void Error(this ILogger logger, Exception exception)
        {
            logger.LogError(exception, "{Message}", exception.Message);
        }

        public static void Error(this ILogger logger, string format, params object[] args)
        {
            logger.LogError("{Message}", string.Format(format, args));
        }
    }

    // Server-side page cache (replaces MVC 5 OutputCache/DonutOutputCache). Only anonymous GET/HEAD
    // requests are cached; entries are tagged "controller/action" so UserRepository can evict them.
    public sealed class LegacyOutputCachePolicy : IOutputCachePolicy
    {
        public const string Name = "LegacyServerCache";
        public static string TagFor(string controller, string action) =>
            (controller + "/" + action).ToLowerInvariant();
        public static string TagForUrl(string url)
        {
            var path = (url ?? string.Empty).Split('?')[0].Trim('/');
            if (path.Length == 0)
                return TagFor("Home", "Index");
            var parts = path.Split('/');
            return parts.Length == 1 ? TagFor(parts[0], "Index") : TagFor(parts[0], parts[1]);
        }
        ValueTask IOutputCachePolicy.CacheRequestAsync(OutputCacheContext context, CancellationToken cancellationToken)
        {
            var http = context.HttpContext;
            var isGetOrHead = HttpMethods.IsGet(http.Request.Method) || HttpMethods.IsHead(http.Request.Method);
            var isAnonymous = http.User?.Identity?.IsAuthenticated != true && http.Session.GetUser() == null;
            var attempt = isGetOrHead && isAnonymous;
            context.EnableOutputCaching = true;
            context.AllowCacheLookup = attempt;
            context.AllowCacheStorage = attempt;
            context.AllowLocking = true;
            var values = http.GetRouteData()?.Values;
            if (values != null && values.TryGetValue("controller", out var controller) && values.TryGetValue("action", out var action))
                context.Tags.Add(TagFor(Convert.ToString(controller), Convert.ToString(action)));
            return ValueTask.CompletedTask;
        }
        ValueTask IOutputCachePolicy.ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellationToken) =>
            ValueTask.CompletedTask;
        ValueTask IOutputCachePolicy.ServeResponseAsync(OutputCacheContext context, CancellationToken cancellationToken)
        {
            var response = context.HttpContext.Response;
            if (response.StatusCode != StatusCodes.Status200OK || response.Headers.ContainsKey("Set-Cookie"))
                context.AllowCacheStorage = false;
            return ValueTask.CompletedTask;
        }
    }
}
