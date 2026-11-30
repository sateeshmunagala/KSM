using KSM.Presentation.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KSM.Presentation.Repository;
using NLog;

namespace KSM.Presentation.Controllers
{
    public class AdminController : Controller
    {
        private static readonly Logger Logger = NLog.LogManager.GetCurrentClassLogger();

        private readonly UserRepository _userService;
        public AdminController()
        {
            _userService = new UserRepository();
        }

        public ActionResult Index()
        {
            var marketList = _userService.GetResultMenuList();
            ViewBag.MarketList = marketList;

            return View();
        }

        public ActionResult Login()
        {
            ViewBag.Message = "Your application description page.";

            return View(new UserModel());
        }

        [HttpPost]
        public ActionResult Login(UserModel user)
        {
            if (user != null)
            {
                var loggedInUser = _userService.GetUser(user);

                if (loggedInUser != null)
                    Session["User"] = loggedInUser;

                return RedirectToActionPermanent("Index", "Home");
            }
            return View(user);
        }

        public ActionResult Register()
        {
            ViewBag.Message = "Your contact page.";

            return View(new UserModel());
        }

        [HttpPost]
        public ActionResult Register(UserModel user)
        {
            try
            {
                var registeredUser = _userService.CreateUser(user);

                if (registeredUser != null)
                    Session["User"] = registeredUser;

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
        public ActionResult RemoveCache()
        {

            foreach (System.Collections.DictionaryEntry entry in HttpContext.Cache)
            {
                HttpContext.Cache.Remove((entry.Key).ToString());
            }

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
        public ContentResult SaveClientMarketList(string selectedMarketList, int clientUserId)
        {
            try
            {
                _userService.SaveClientMarketList(clientUserId, selectedMarketList);
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Content(ex.Message);
            }

            return Content("success");
        }

        [HttpPost]
        // this method is meant for changing the user password but the name says username .
        // Do not get confused.
        // THis method name is to prevent user to see html code and identify method    
        public ContentResult SaveNewUserName(int userId, string newUserName)
        {
            try
            {
                _userService.UpdateUserPassword(userId, newUserName);
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Content(ex.Message);
            }

            return Content("success");
        }

        [HttpPost]
        public ContentResult DeleteMarket(int marketId)
        {
            try
            {
                _userService.DeleteMarket(marketId);
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Content(ex.Message);
            }

            return Content("success");
        }
 
        public ActionResult ApproveClient(int userId = 0)
        {
            var imageUrl = _userService.GetUserByUserid(userId);
            var model = new UserModel() { UserId = userId, ImageUrl = imageUrl };

            return View(model);
        }
    }
}