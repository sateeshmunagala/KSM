using KSM.Presentation.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using KSM.Presentation.Repository;

namespace KSM.Presentation.Controllers
{
    public class AdminController : LegacyControllerBase
    {
        private readonly ILogger<AdminController> Logger;
        private readonly IMemoryCache _cache;

        private readonly UserRepository _userService;
        public AdminController(ILogger<AdminController> logger, ILoggerFactory loggerFactory, IMemoryCache cache)
        {
            Logger = logger;
            _cache = cache;
            _userService = new UserRepository(loggerFactory.CreateLogger<UserRepository>(), loggerFactory, cache);
        }

        [Authorize(Roles = "Admin")]
        public ActionResult Index()
        {
            var marketList = _userService.GetResultMenuList();
            ViewBag.MarketList = marketList;

            return View();
        }

        [AllowAnonymous]
        public ActionResult Login()
        {
            ViewBag.Message = "Your application description page.";

            return View(new UserModel());
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult> Login(UserModel user)
        {
            if (user != null)
            {
                var loggedInUser = _userService.GetUser(user);

                if (loggedInUser != null && loggedInUser.IsAdmin)
                {
                    await SignInUserAsync(loggedInUser);
                    return RedirectToActionPermanent("Index", "Home");
                }

                ViewBag.Message = "Login Failed. Administrator credentials are required.";
                return View(user);
            }
            return View(user);
        }

        [AllowAnonymous]
        public ActionResult Register()
        {
            ViewBag.Message = "Your contact page.";

            return View(new UserModel());
        }

        [HttpPost]
        [AllowAnonymous]
        public ActionResult Register(UserModel user)
        {
            try
            {
                var registeredUser = _userService.CreateUser(AsNewlyRegisteredUser(user));
                if (registeredUser != null)
                {
                    registeredUser.IsApproved = Convert.ToBoolean(AppConfig.Setting("GuessingForumAutoApproveRegisteredUsersFlag"));
                    HttpContext.Session.SetUser(registeredUser);
                }
                ViewBag.Message = "User Registered Successfully.";
                return RedirectToActionPermanent("Index", "Home");
            }
            catch (Exception)
            {
                ViewBag.Message = "User Registered Failed. Please try again or contact Administrator.";
                return View(user);
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public ActionResult RemoveCache()
        {

            // IMemoryCache cannot enumerate keys; Compact(1.0) evicts every entry (replaces the old HttpContext.Cache loop)
            (_cache as MemoryCache)?.Compact(1.0);

            var indexUrl = Url.Action("Index", "Home");
            _userService.RemoveCache(indexUrl);

            var guessingForumUrl = Url.Action("Forum", "Home");
            _userService.RemoveCache(guessingForumUrl);

            var chattingForumUrl = Url.Action("ForumChatting", "Home");
            _userService.RemoveCache(chattingForumUrl);

            //expert forum
            var expertForumUrl = Url.Action("BestForum", "Home");
            _userService.RemoveCache(chattingForumUrl);

            var loginUrl = Url.Action("Login", "Home");
            _userService.RemoveCache(loginUrl);

            var registerUrl = Url.Action("Register", "Home");
            _userService.RemoveCache(registerUrl);

            //remove donut caching for home page result
            _userService.RemoveDonutCache("HomePageResult");

            //remove donut caching for index page
            _userService.RemoveDonutCache("Index");

            //remove cache for panel charts
            _userService.RemoveDonutCache("RecordMenu");

            return Content("success");
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateJsonRequest]
        public ContentResult SaveClientMarketList([FromBody] ClientMarketsRequest request)
        {
            try
            {
                _userService.SaveClientMarketList(request.ClientUserId, request.SelectedMarketList);
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Content(ex.Message);
            }

            return Content("success");
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        // this method is meant for changing the user password but the name says username .
        // Do not get confused.
        // THis method name is to prevent user to see html code and identify method    
        [ValidateJsonRequest]
        public ContentResult SaveNewUserName([FromBody] UserPasswordRequest request)
        {
            try
            {
                _userService.UpdateUserPassword(request.UserId, request.NewUserName);
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Content(ex.Message);
            }

            return Content("success");
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateJsonRequest]
        public ContentResult DeleteMarket([FromBody] MarketIdRequest request)
        {
            try
            {
                _userService.DeleteMarket(request.MarketId);
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Content(ex.Message);
            }

            return Content("success");
        }
 
        [Authorize(Roles = "Admin")]
        public ActionResult ApproveClient(int userId = 0)
        {
            var imageUrl = _userService.GetUserByUserid(userId);
            var model = new UserModel() { UserId = userId, ImageUrl = imageUrl };

            return View(model);
        }
    }
}