using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using KSM.Presentation.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Filters;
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

        protected async Task SignInUserAsync(UserModel user)
        {
            HttpContext.Session.SetUser(user);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.UserName)
            };

            if (user.IsAdmin)
                claims.Add(new Claim(ClaimTypes.Role, "Admin"));
            if (user.IsClient)
                claims.Add(new Claim(ClaimTypes.Role, "Client"));
            if (user.IsUserExpert)
                claims.Add(new Claim(ClaimTypes.Role, "Expert"));

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = true });
        }

        protected async Task SignOutUserAsync()
        {
            HttpContext.Session.SetUser(null);
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Response.Cookies.Delete("SattaMatkav2");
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
}
