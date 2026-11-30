using KSM.Presentation.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using KSM.Presentation.Repository;
using System.IO;
using NLog;
using System.Configuration;
using RestSharp;
using System.Web.Security;
using static System.Net.Mime.MediaTypeNames;
using HtmlAgilityPack;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using System.Text;
using System.Web.UI;
using System.IO.Compression;
using DevTrends.MvcDonutCaching;
using System.Runtime;
using WebGrease.Css.Ast;

namespace KSM.Presentation.Controllers
{
    //[SecureValidation]
    [AutoLogin]
    public class HomeController : Controller
    {
        private static readonly Logger Logger = NLog.LogManager.GetCurrentClassLogger();
        private static readonly Logger forumPostsLogger = NLog.LogManager.GetLogger("ForumPostsLogger");

        private readonly UserRepository _userService;
        private int recordsPerPage = 20;
        private string cookieNameToSet = "SattaMatkav2";


        public HomeController()
        {
            _userService = new UserRepository();
        }

#if (!DEBUG)
        //cache the home page for every 3 hours unless there is a result update
        [DonutOutputCache(Duration = 3600, Location = OutputCacheLocation.Server)]
#endif
        public ActionResult Index()
        {
            //ExtractHref("https://technologycrowds.com");

            //var menulist = _userService.GetMenuDetails().Where(x => x.IsActive == true).ToList();
            //.OrderBy(o => o.MenuId)
            //.ToList();

            ViewBag.MarketList = _userService.GetMarketList();

            //if (!ValidateDomain() || !ValidateAdmin())
            //{
            //    System.Threading.Thread.Sleep(2 * 60000);
            //    return View("UnAuthorized");
            //}

            //Logger.Info("Index method is called at : " + System.DateTime.Now);

            return View();
        }

        [DonutOutputCache(Duration = 1800, Location = OutputCacheLocation.Server)]
        public ActionResult HomePageResult()
        {
            //https://www.devtrends.co.uk/blog/donut-output-caching-in-asp.net-mvc-3

            var menulist = _userService.GetMenuDetails().Where(x => x.IsActive == true).ToList();
            //.OrderBy(o => o.MenuId)
            //.ToList();

            //Logger.Info("HomePageResult method is called at : " + System.DateTime.Now);

            return View("HomePageResultPartial", menulist);
        }


        //This method is for Guessing Forum
        //cache the Guessing Forum page for every 5 minutes unless there is a result/post create/update
        [OutputCache(Duration = 5, Location = OutputCacheLocation.Server)]
        public ActionResult Forum(FormCollection form, int pageNo = 0, int userid = 0, string searchString = "", int myUserId = 0, bool showoriginal = false, int selectedMarketId = 0, int id = 0)
        {
            //var recordsPerPage = 25;
            var loggedInUser = Session["User"] as UserModel;

            //Logger.Info("showoriginal:" + showoriginal);

            var strDDLValue = form["select_market_name"];

            //if (loggedInUser == null)
            //    return RedirectToActionPermanent("Login", "Home");

            //if (loggedInUser.IsUserExpert)
            //    return RedirectToActionPermanent("BestForum", "Home");

            //if (!string.IsNullOrEmpty(searchString))
            //    recordsPerPage = 500;

            //if (!string.IsNullOrEmpty(searchString) || showoriginal == true)
            //    recordsPerPage = 500;

            //if (!string.IsNullOrEmpty(selectedMarketId))
            //{

            //}

            if (myUserId > 0)
            {
                userid = myUserId;
            }

            if (loggedInUser == null || !loggedInUser.IsAdmin)
                selectedMarketId = 0;

            var forumPosts = _userService.GetAllForumPosts(pageNo, searchString, userid, showoriginal, selectedMarketId);
            var totalCount = _userService.GetTotalForumPostsCount(0);
            int pageCount = (totalCount + recordsPerPage - 1) / recordsPerPage;

            ViewBag.PageCount = pageCount;
            ViewBag.CurrentPage = (pageNo == 0) ? 1 : pageNo;
            ViewBag.SearchString = searchString;
            ViewBag.UserId = userid;
            ViewBag.MyUserId = loggedInUser != null ? loggedInUser.UserId : 0;
            ViewBag.ShowOriginal = showoriginal;

            //var resultMenulist = _userService.GetResultMenuList();

            var resultMenulist = GetMarketList("Guessing Forum");

            List<SelectListItem> marketList = new List<SelectListItem>();

            marketList.Add(new SelectListItem() { Text = "--SELECT--", Value = "0", Selected = true });

            foreach (var item in resultMenulist)
            {
                SelectListItem obj = new SelectListItem();
                obj.Text = item.MenuName;
                obj.Value = Convert.ToString(item.MenuId);
                marketList.Add(obj);
            }

            ViewBag.GameMarketList = marketList;

            ViewBag.IsUserExpert = loggedInUser != null ? loggedInUser.IsUserExpert : false;
            ViewBag.IsUserLoggedIn = loggedInUser != null ? true : false;
            ViewBag.IsLoggedInUserAnAdmin = loggedInUser != null ? loggedInUser.IsAdmin : false;
            ViewBag.SelectedMarketId = (loggedInUser != null && loggedInUser.IsAdmin) ? selectedMarketId : 0;

            ViewBag.IsUserApproved = loggedInUser != null && loggedInUser.IsApproved;

            //Save report
            var userId = _userService.GetUserIdByName(searchString);
            _userService.SaveReport(loggedInUser != null ? loggedInUser.UserId : 0, userId);

            //if (selectedMarketId > 0)
            //    forumPosts = forumPosts.Where(x => x.GameMarketId == selectedMarketId).ToList();

            return View(forumPosts);
        }

        //[ValidateAntiForgeryToken]
        //This method is for expert Forum
        //cache the Chatting Forum page for every 1 minutes unless there is a result update
        //[OutputCache(Duration = 5, Location = OutputCacheLocation.Server)]
        public ActionResult BestForum(int pageNo = 0, string searchString = "", int myUserId = 0, int userid = 0, bool showoriginal = false, int id = 0)
        {
            //var recordsPerPage = 25;

            var loggedInUser = Session["User"] as UserModel;

            if (loggedInUser != null)
            {
                if (loggedInUser.IsAdmin || loggedInUser.UserName.ToLower().Contains("admin"))
                {

                }

                //Logger.Info("User Logged into Expert Forum with username: " + loggedInUser.UserName);

                //extra check

                //if (loggedInUser.UserName.ToLower() == "admin" || loggedInUser.UserName.ToLower() == "sateesh")
                //{
                //    Logger.Info($"{loggedInUser.UserName} Id found. cookie is set to expire");

                //    //get the cookie and invalidate it
                //    System.Web.HttpCookie cookie = HttpContext.Request.Cookies.Get("SattaMatkav1");

                //    if (cookie != null)
                //    {
                //        //expire the cookie
                //        cookie.Expires = DateTime.Now.AddDays(-1);
                //        HttpContext.Response.Cookies.Add(cookie);
                //        return RedirectToAction("Login");
                //    }
                //}
            }

            //Logger.Info("showoriginal:" + showoriginal);

            //if (loggedInUser == null)
            //    return RedirectToActionPermanent("Login", "Home");

            //if (!loggedInUser.IsUserExpert)
            //    return RedirectToActionPermanent("Forum", "Home");

            //if (!string.IsNullOrEmpty(searchString))
            //    recordsPerPage = 500;

            if (myUserId > 0)
            {
                userid = myUserId;
            }

            var forumPosts = _userService.GetAllBestForumPosts(pageNo, searchString, userid, showoriginal);
            var totalCount = _userService.GetTotalBestForumPostsCount();
            int pageCount = (totalCount + recordsPerPage - 1) / recordsPerPage;

            ViewBag.PageCount = pageCount;
            ViewBag.CurrentPage = (pageNo == 0) ? 1 : pageNo;
            ViewBag.SearchString = searchString;
            ViewBag.IsUserExpert = loggedInUser != null ? loggedInUser.IsUserExpert : false;

            ViewBag.IsUserLoggedIn = loggedInUser != null ? true : false;
            ViewBag.IsLoggedInUserAnAdmin = loggedInUser != null && loggedInUser.IsAdmin;
            ViewBag.UserId = userid;
            ViewBag.MyUserId = loggedInUser != null ? loggedInUser.UserId : 0;
            ViewBag.ShowOriginal = showoriginal;

            //Save report
            var userId = _userService.GetUserIdByName(searchString);
            _userService.SaveReport(loggedInUser != null ? loggedInUser.UserId : 0, userId);

            return View("expertforum", forumPosts);

        }

        //This method is for Chatting Forum
        //cache the Chatting Forum page for every 5 minutes unless there is a result update
        [OutputCache(Duration = 5, Location = OutputCacheLocation.Server)]
        public ActionResult ForumChatting(int pageNo = 0, int userid = 0, string searchString = "", int myUserId = 0, bool showoriginal = false, int id = 0)
        {
            //var recordsPerPage = 25;
            var loggedInUser = Session["User"] as UserModel;

            //Logger.Info("showoriginal:" + showoriginal);

            if (loggedInUser == null)
                return RedirectToActionPermanent("Login", "Home");

            //if (!string.IsNullOrEmpty(searchString))
            //    recordsPerPage = 500;

            if (!loggedInUser.IsUserExpert)
            {
                return RedirectToActionPermanent("Forum", "Home");
            }

            if (myUserId > 0)
            {
                userid = myUserId;
            }

            var forumPosts = _userService.GetAllChattingForumPosts(pageNo, searchString, userid, showoriginal);
            var totalCount = _userService.GetTotalForumPostsCount(1);
            int pageCount = (totalCount + recordsPerPage - 1) / recordsPerPage;

            ViewBag.PageCount = pageCount;
            ViewBag.CurrentPage = (pageNo == 0) ? 1 : pageNo;
            ViewBag.SearchString = searchString;

            //var resultMenulist = _userService.GetResultMenuList();
            var resultMenulist = GetMarketList("Chatting Forum");

            List<SelectListItem> marketList = new List<SelectListItem>();

            marketList.Add(new SelectListItem() { Text = "--SELECT--", Value = "0", Selected = true });

            foreach (var item in resultMenulist)
            {
                SelectListItem obj = new SelectListItem();
                obj.Text = item.MenuName;
                obj.Value = Convert.ToString(item.MenuId);
                marketList.Add(obj);
            }

            ViewBag.GameMarketList = marketList;

            ViewBag.IsUserLoggedIn = loggedInUser != null ? true : false;
            ViewBag.UserId = userid;
            ViewBag.MyUserId = loggedInUser != null ? loggedInUser.UserId : 0;
            ViewBag.IsLoggedInUserAnAdmin = loggedInUser != null && loggedInUser.IsAdmin;
            ViewBag.ShowOriginal = showoriginal;

            return View("ChattingForum", forumPosts);
        }

        //cache the Login page for ever
        [OutputCache(Duration = int.MaxValue, Location = OutputCacheLocation.Server)]
        [OverrideActionFiltersAttribute]
        public ActionResult Login()
        {
            ViewBag.ReturnUrl = "";
            return View(new UserModel());
        }

        [OverrideActionFiltersAttribute]
        public ActionResult LogOut()
        {
            Session["User"] = null;
            FormsAuthentication.SignOut();
            return RedirectToActionPermanent("Index", "Home");
        }

        [HttpPost]
        [OverrideActionFiltersAttribute]
        public ActionResult Login(UserModel user, string returnUrl)
        {

            if (user != null)
            {
                var loggedInUser = _userService.GetUser(user);

                if (loggedInUser != null)
                {
                    Session["User"] = loggedInUser;

                    Logger.Info("User Logged in with username: " + loggedInUser.UserName);

                    //set auth cookie
                    SetUserAuthorizationCookie(loggedInUser);

                    if (loggedInUser.UserName.ToLower().Contains("sateesh"))
                    {
                        //loggedInUser.IsUserExpert = false;
                    }

                    if (loggedInUser.IsClient)
                        return RedirectToActionPermanent("ClientDashBoard", "Home");

                    if (loggedInUser.IsUserExpert)
                        return RedirectToActionPermanent("BestForum", new { id = loggedInUser.UserId });
                    else
                        return RedirectToActionPermanent("Forum", new { id = loggedInUser.UserId });

                    //if (loggedInUser.IsUserExpert)
                    //    return RedirectToActionPermanent("Index", "Home");
                    //else
                    //    return RedirectToActionPermanent("Index", "Home");
                }
                else
                {
                    ViewBag.Message = "Login Failed. Please Enter Correct User Name and password.";
                    return View(user);
                }
            }

            ViewBag.Message = "Login Failed. Please Enter Correct User Name and password.";
            return View(user);
        }

        //cache the Register page for  3 hours
        [OutputCache(Duration = 0, Location = OutputCacheLocation.Server)]
        [OverrideActionFiltersAttribute]
        public ActionResult Register()
        {
            return View(new UserModel() { OTP = GenerateRandomNoForOTP().ToString() });
        }

        [HttpPost]
        [OverrideActionFiltersAttribute]
        public ActionResult Register(UserModel user)
        {
            try
            {
                //prevent users creating account with admin words
                if (user.UserName.ToLower().Contains("admin"))
                {
                    ViewBag.Message = $"Choose different User Name. {user.UserName} is not available.";
                    return View(user);
                }

                var isUserNameExisting = _userService.GetUserByUserName(user.UserName.Trim());

                //prevent users creating account with duplicate usernames
                if (isUserNameExisting)
                {
                    ViewBag.Message = $"Choose different User Name. {user.UserName} is not available.";
                    return View(user);
                }

                var isUserExisting = _userService.GetUserByMobileNumber(user.MobileNumber.Trim());

                //var isUserExisting = _userService.GetAllUsers().Any(x => x.MobileNumber == user.MobileNumber.Trim()|| x.UserName.ToLower().Trim() == user.UserName.Trim().ToLower());

                if (isUserExisting)
                {
                    ViewBag.Message = "User already registered. Please login OR try with different mobile number.";
                    return View(user);
                }

                //new change - disable auto approve
                user.IsApproved = false;
                var registeredUser = _userService.CreateUser(user);

                //enhancement -- Auto Login user by setting auth cookie
                //disable auto login as per Aman on 25th SEP-2024
                // SetUserAuthorizationCookie(user);

                if (registeredUser != null)
                    Session["User"] = registeredUser;

                ViewBag.Message = "User Registered Successfully.";

                // re direct to guessing forum for approved users
                return RedirectToActionPermanent("Forum", "Home");
                //return RedirectToActionPermanent("Index", "Home");
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                ViewBag.Message = "User Registeration Failed. Please try again or contact Administrator.";
                return View(user);
            }

        }

        //cache the Login page for ever
        [OutputCache(Duration = 0, Location = OutputCacheLocation.Server)]
        [OverrideActionFiltersAttribute]
        public ActionResult ForgotPassword()
        {
            return View(new UserModel());
        }

        //[Route("satta-matka-admin")]
        public ActionResult SattaMatkaDashBoard()
        {
            Logger.Info("SattaMatkaDashBoard method called..");

            var loggedInUser = Session["User"] as UserModel;
            List<UserModel> userList = null;

            List<ResultMenucls> resultMenulist = null;

            if (loggedInUser != null)
            {
                //Check user is client or not
                if (!loggedInUser.IsAdmin)
                {
                    ViewBag.Message = "You are not Admin/Client to access Admin/Client DashBoard";
                    return View("Error");
                }
            }
            else
            {
                Logger.Info("Admin : User Session is null ");
                return RedirectToActionPermanent("Login", "Home");
            }

            try
            {
                userList = _userService.GetAllUsers();

            }
            catch (Exception)
            {
                ViewBag.Message = "User Registered Failed. Please try again or contact Administrator.";
                //return View(user);
            }

            //resultMenulist = _userService.GetResultMenuList();
            resultMenulist = GetMarketList("Admin DashBoard");

            List<SelectListItem> ObjList = new List<SelectListItem>();

            ObjList.Add(new SelectListItem() { Text = "--SELECT--", Value = "0", Selected = true });

            foreach (var item in resultMenulist)
            {
                SelectListItem obj = new SelectListItem();
                obj.Text = item.MenuName;
                obj.Value = Convert.ToString(item.MenuId);
                ObjList.Add(obj);
            }
            ViewBag.MenuList = ObjList;


            var marketList = _userService.GetResultMenuList();
            ViewBag.MarketList = marketList;

            return View("AdminDashBoard", userList);
        }

        public ActionResult ClientDashBoard()
        {
            var loggedInUser = Session["User"] as UserModel;
            List<UserModel> userList = null;

            List<ResultMenucls> resultMenulist = null;

            if (loggedInUser != null)
            {
                //Check user is client or not
                if (!loggedInUser.IsClient)
                {
                    ViewBag.Message = "You are not Admin/Client to access Admin/Client DashBoard";
                    return View("Error");
                }
            }
            else
                return RedirectToActionPermanent("Login", "Home");

            var clientMarketsString = _userService.GetClientMarketListByUserid(loggedInUser.UserId);

            if (clientMarketsString == null)
            {
                return View(userList);
            }

            var clientMarkets = clientMarketsString.Split(',').Select(int.Parse).ToList();

            resultMenulist = _userService.GetResultMenuList().Where(o => clientMarkets.Contains(o.MenuId)).ToList();
            //resultMenulist = _userService.GetResultMenuList().Where(o => (o.MenuId == 19 || o.MenuId == 20)).ToList();

            var ObjList = new List<SelectListItem>
            {
                new SelectListItem() { Text = "--SELECT--", Value = "0", Selected = true }
            };

            foreach (var item in resultMenulist)
            {
                var obj = new SelectListItem
                {
                    Text = item.MenuName,
                    Value = Convert.ToString(item.MenuId)
                };
                ObjList.Add(obj);
            }

            ViewBag.MenuList = ObjList;
            return View(userList);
        }

        public JsonResult GetAllUsers()
        {
            List<UserModel> userList = null;
            try
            {
                userList = _userService.GetAllUsers();

                var jsonResult = Json(userList, JsonRequestBehavior.AllowGet);
                jsonResult.MaxJsonLength = int.MaxValue;
                return jsonResult;
                //return Json(userList, JsonRequestBehavior.AllowGet);
                //return Json(userList, "application/json", Encoding.UTF8, JsonRequestBehavior.AllowGet);
            }
            catch (Exception)
            {
                ViewBag.Message = "User Registered Failed. Please try again or contact Administrator.";
                //return View(user);
            }
            return Json("Some Thing went Wrong", JsonRequestBehavior.AllowGet);
        }

        protected override JsonResult Json(object data, string contentType, System.Text.Encoding contentEncoding, JsonRequestBehavior behavior)
        {
            return new JsonResult()
            {
                Data = data,
                ContentType = contentType,
                ContentEncoding = contentEncoding,
                JsonRequestBehavior = behavior,
                MaxJsonLength = Int32.MaxValue
            };
        }

        //[AcceptVerbs(HttpVerbs.Post)]
        [HttpPost]
        public JsonResult SaveResultMenu(ResultMenuModel resultMenuModel)
        {
            try
            {
                var menuResultDeailId = _userService.SaveResultMenudetails(resultMenuModel);

                //save the data to charts
                var gameModel = new GameModel()
                {
                    GameId = resultMenuModel.MenuId,
                    OpenPatty = resultMenuModel.OpenOne,
                    Jodi = resultMenuModel.OpenTwo + resultMenuModel.CloseOne,
                    ClosePatty = resultMenuModel.CloseTwo,
                    GameDate = System.DateTime.Now.Date.ToString("dd-MM-yyyy")
                };

                _userService.SaveChartInfo(gameModel);

                //remove cache for home page
                var urlToRemove = Url.Action("Index", "Home");
                _userService.RemoveCache(urlToRemove);

                //remove cache for charts page
                var urlToRemoveCharts = Url.Action("RecordMenu", "Home");
                _userService.RemoveCache(urlToRemoveCharts);

                //expert forum
                var urlToRemoveExpertForum = Url.Action("BestForum", "Home");
                _userService.RemoveCache(urlToRemoveExpertForum);

                //remove donut caching for home page result
                _userService.RemoveDonutCache("HomePageResult");

                //remove donut caching for home index page 
                _userService.RemoveDonutCache("Index");

                //remove donut caching for index page
                //_userService.RemoveDonutCache("Index");

                return Json(new { menuResultDeailId = menuResultDeailId, message = "Market Result Saved Successfully." });
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured.Please try again..!" });
            }
        }

        public ActionResult SaveFreeGameMenu(FreeGameMenuModel menuModel)
        {
            try
            {
                _userService.SaveFreeGameMenu(menuModel);
                return Json(new { message = "Free game menu saved successfully." });
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = ex.Message.ToString() });
            }
        }

        public JsonResult PostForumTopic(ForumModel forumModel)
        {
            var user = Session["User"] as UserModel;

            if (user != null)
            {
                forumModel.UserId = user.UserId;
            }
            else
            {
                return Json(new { message = "User not logged in. Please login and try again.", code = 1 });
            }

            try
            {
                forumModel.Subject = CleanUpHTML(forumModel.Subject);

                _userService.SaveForumPost(forumModel);

                //remove cache
                RemoveForumCache(forumModel);

                return Json(new { message = "Forum Post created successfully." });
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured.Please try again..!" });
            }
        }

        public JsonResult PostForumTwoTopic(ForumModel forumModel)
        {
            var user = Session["User"] as UserModel;

            if (user != null)
            {
                forumModel.UserId = user.UserId;
            }
            else
            {
                return Json(new { message = "User not logged in. Please login and try again." });
            }

            try
            {
                _userService.SaveForumPostTwo(forumModel);
                return Json(new { message = "Forum Post created successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { message = "Error occured.Please try again..!" });
            }
        }

        public JsonResult PostForumTwoComment(ForumModel forumModel)
        {
            var user = Session["User"] as UserModel;

            if (user != null)
            {
                forumModel.UserId = user.UserId;
                //forumModel.FromUserId = user.UserId;

                //Get original post
                var post = _userService.GetForumTwoPostByUserid(forumModel.ForumId);
                var userName = _userService.GetUserNameByUserid(post.UserId);
                var format = $"<span style='font-size:10px;color:black;'> Quote:-- Written by {userName} on {post.CreatedOnUtc.ToString("dd MMMM H:mm")} </span> </br> {post.Subject} </br> {forumModel.Subject} </br>";
                forumModel.Subject = format;
                forumModel.LastpostId = 1;

            }
            else
            {
                return Json(new { message = "User not logged in. Please login and try again." });
            }

            try
            {
                _userService.SaveForumPostTwo(forumModel);
                return Json(new { message = "Forum Comment created successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { message = "Error occured.Please try again..!" });
            }
        }

        //[Authorize]
        public JsonResult PostForumComment(ForumModel forumModel)
        {
            var user = Session["User"] as UserModel;

            if (user != null)
            {
                forumModel.UserId = user.UserId;
                forumModel.LatestComment = CleanUpHTML(forumModel.Subject);

                if (forumModel.ForumType == 1)
                {
                    //Get original post
                    var post = _userService.GetForumPostByUserid(forumModel.ForumId);
                    var userName = _userService.GetUserNameByUserid(post.UserId);
                    var format = $"<span style='display:block;line-height:25px;'> Originally Posted By: {userName} </span><span style='display:block;line-height:25px;'> {post.Subject} </span>";
                    format = post.LatestComment != null ? format + "<span style='display:block;line-height:25px;'>" + post.LatestComment + "</span>" : format;
                    forumModel.Subject = "" + format.Trim();
                    forumModel.LastpostId = 1;
                    forumModel.GameMarketId = post.GameId ?? 0;
                }
                else if (forumModel.ForumType == 3)
                {
                    var post = _userService.GetBestForumPostByUserid(forumModel.ForumId);
                    var userName = _userService.GetUserNameByUserid(post.UserId);
                    var format = $"<span style='display:block;line-height:25px;'> Originally Posted By: {userName} </span><span style='display:block;line-height:25px;'> {post.Subject} </span>";
                    format = post.LatestComment != null ? format + "<span style='display:block;line-height:25px;'>" + post.LatestComment + "</span>" : format;
                    forumModel.Subject = format.Trim();
                    forumModel.LastpostId = 1;
                    forumModel.GameMarketId = post.GameId ?? 0;
                }
                else if (forumModel.ForumType == 2)
                {
                    var post = _userService.GetChattingForumPostByUserid(forumModel.ForumId);
                    var userName = _userService.GetUserNameByUserid(post.UserId);
                    var format = $"<span style='display:block;line-height:25px;'>Originally Posted By: {userName} </span><span style='display:block;line-height:25px;'> {post.Subject} </span>";
                    format = post.LatestComment != null ? format + "<span style='display:block;line-height:25px;'>" + post.LatestComment + "</span>" : format;
                    forumModel.Subject = "" + format.Trim();
                    forumModel.LastpostId = 1;
                    forumModel.GameMarketId = post.GameId ?? 0;
                }

            }
            else
                return Json(new { message = "User not logged in. Please login and try again.", code = 1 });

            try
            {
                _userService.SaveForumPost(forumModel);

                //remove cache
                RemoveForumCache(forumModel);

                return Json(new { message = "Forum Comment created successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { message = "Error occured.Please try again..!" });
            }
        }

        public JsonResult LikeForumPost(ForumModel forumModel)
        {
            var user = Session["User"] as UserModel;

            if (user != null)
            {
                forumModel.UserId = user.UserId;
            }
            else
            {
                return Json(new { message = "User not logged in. Please login and try again.", success = false });
            }

            try
            {
                _userService.LikeForumPost(forumModel);
                return Json(new { message = "Post Like Saved Successfully.", success = true });
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured.Please try again..!" + ex.Message, success = false });
            }
        }

        public JsonResult DeleteForumPost(ForumModel forumModel)
        {
            try
            {
                _userService.DeleteForumPost(forumModel);

                //remove cache
                if (forumModel.ForumType == 0)
                {
                    //guessing forum
                    var urlToRemove = Url.Action("Forum", "Home");
                    _userService.RemoveCache(urlToRemove);
                }
                if (forumModel.ForumType == 3)
                {
                    //expert forum
                    var urlToRemove = Url.Action("BestForum", "Home");
                    _userService.RemoveCache(urlToRemove);

                }
                if (forumModel.ForumType == 1)
                {
                    //chatting forum
                    var urlToRemove = Url.Action("ForumChatting", "Home");
                    _userService.RemoveCache(urlToRemove);
                }

                return Json(new { message = "Forum deleted successfully.", success = true });
            }
            catch (Exception ex)
            {
                return Json(new { message = "Error occured.Please try again..!" + ex.Message, success = false });
            }
        }

        public JsonResult PostBestForumComment(ForumModel forumModel)
        {
            var user = Session["User"] as UserModel;

            if (user != null)
            {
                forumModel.UserId = user.UserId;

                //Get original post
                var post = _userService.GetBestForumPostByUserid(forumModel.ForumId);
                var userName = _userService.GetUserNameByUserid(post.UserId);

                var postCretedDate = post.CreatedOnUtc ?? DateTime.MinValue;

                string format = string.Empty;
                format = $"<span style='font-size:10px;color:black;'> Quote:-- Written by {userName} on {postCretedDate.ToString("dd MMMM H:mm")} </span> </br> {post.Subject} </br> {forumModel.Subject} </br>";

                if (forumModel.ForumType == 3)
                    format = $"<span style='font-size:10px;color:black;'> Originally Posted by : {userName} on {postCretedDate.ToString("dd MMMM H:mm")} </span> </br> {post.Subject} </br> {forumModel.Subject} </br>";

                forumModel.Subject = format;
                forumModel.LastpostId = 1;
            }
            else
            {
                return Json(new { message = "User not logged in. Please login and try again." });
            }

            try
            {
                _userService.SaveForumPost(forumModel);

                //remove cache
                RemoveForumCache(forumModel);

                return Json(new { message = "Forum Comment created successfully." });
            }
            catch (Exception ex)
            {
                //HttpContext.Response.StatusCode = 404;
                return Json(new { message = "Error occured.Please try again..!" });
            }
        }

        public JsonResult GetMenuResultDetailByMenuResultId(int id = 0)
        {
            try
            {
                var detail = _userService.GetMenuResultDetailByMenuResultId(id);
                return Json(detail, JsonRequestBehavior.AllowGet);
            }
            catch (Exception)
            {
            }
            return Json("Some Thing went Wrong", JsonRequestBehavior.AllowGet);
        }

        public JsonResult GetFreeGameMenuByMenuId(int id = 0)
        {
            try
            {
                var detail = _userService.GetFreeGameMenuByMenuId(id);
                return Json(detail, JsonRequestBehavior.AllowGet);
            }
            catch (Exception)
            {
                return Json("Some Thing went Wrong", JsonRequestBehavior.AllowGet);
            }
        }

        public ActionResult GetFreeGameMenu()
        {
            var menuModel = _userService.GetFreeMenuGameList();
            return View(menuModel);
        }

        [AcceptVerbs(HttpVerbs.Post)]
        [HttpPost]
        public void Update(IEnumerable<UserModel> models)
        {

        }

        public string BlockUser(int id = 0)
        {
            if (_userService.BlockUser(id))
            {
                // get user and clear user session
                var user = _userService.GetUserNameByUserid(id);

                Session[user] = null;

                Logger.Info("user has been blocked and user session has been set to null.");

                return "User has been blocked successfully.";

            }

            return "Unable to block user.Please try again or contact administrator";
        }

        public string UnBlockUser(int id = 0)
        {
            if (_userService.UnBlockUser(id))
                return "User has been un blocked successfully.";

            return "Unable to un block user.Please try again or contact administrator";
        }

        public string ApproveUser(int id = 0)
        {
            if (_userService.ApproveUser(id))
                return "User has been Approved successfully.";

            return "Unable to Approve user.Please try again or contact administrator.";
        }

        public string DeleteUser(int id = 0)
        {
            if (_userService.DeleteUser(id))
                return "User has been Deleted successfully.";

            return "Unable to Delete user. Please try again or contact administrator.";
        }

        public string ApproveClient(int id = 0)
        {
            if (_userService.ApproveUser(id, true))
                return "User has been Approved successfully.";

            return "Unable to Approve user.Please try again or contact administrator.";
        }

        public string PromoteUserToExpertForum(int id = 0)
        {
            if (_userService.PromoteUserToExpertForum(id))
                return "User has been promoted to Expert Forum successfully.";

            return "Unable to promote user.Please try again or contact administrator.";
        }

        [HttpPost]
        public PartialViewResult GetBestForumData()
        {
            // Read the request body
            string requestBody;
            using (var reader = new StreamReader(Request.InputStream))
            {
                requestBody = reader.ReadToEnd();
            }

            // Deserialize the JSON string into your C# model
            SearchDataModel requestData = JsonConvert.DeserializeObject<SearchDataModel>(requestBody);

            var loggedInUser = Session["User"] as UserModel;

            if (loggedInUser != null)
            {
                if (loggedInUser.IsAdmin || loggedInUser.UserName.ToLower().Contains("admin"))
                {

                }
            }

            //if (myUserId > 0)
            //{
            //    userid = myUserId;
            //}

            var forumPosts = _userService.GetAllBestForumPosts(requestData.PageNo, requestData.SearchString, requestData.UserId, requestData.ShowOriginal);
            var totalCount = _userService.GetTotalBestForumPostsCount();
            int pageCount = (totalCount + recordsPerPage - 1) / recordsPerPage;

            ViewBag.PageCount = pageCount;
            ViewBag.CurrentPage = (requestData.PageNo == 0) ? 1 : requestData.PageNo;
            ViewBag.SearchString = requestData.SearchString;
            ViewBag.IsUserExpert = loggedInUser != null ? loggedInUser.IsUserExpert : false;

            ViewBag.IsUserLoggedIn = loggedInUser != null ? true : false;
            ViewBag.IsLoggedInUserAnAdmin = loggedInUser != null && loggedInUser.IsAdmin;
            ViewBag.UserId = requestData.UserId;
            ViewBag.MyUserId = loggedInUser != null ? loggedInUser.UserId : 0;
            ViewBag.ShowOriginal = requestData.ShowOriginal;

            //Save report
            var userId = _userService.GetUserIdByName(requestData.SearchString);
            _userService.SaveReport(loggedInUser != null ? loggedInUser.UserId : 0, userId);

            // Return JSON data
            return PartialView("_MyBestForumPartialView", forumPosts);
        }

#if (!DEBUG)
        //[Route("~/Home/time-bazar")]
        //[Route("~/time-bazar")]
        //cache the home page for every 1 hr unless there is a result update
        [OutputCache(Duration = 3600, VaryByParam = "id;isPanel", Location = OutputCacheLocation.Server)]
#endif
        public ActionResult RecordMenu(int id = 1, bool isPanel = false)
        {
            var marketList = _userService.GetMarketList();
            var currentMarket = marketList.Where(o => o.MenuId == id).First();

            ViewBag.MenuName = currentMarket.MenuName;
            ViewBag.MenuId = id;
            ViewBag.MarketDays = currentMarket.MarketDays;

            var data1 = _userService.GetChartPanel(id, 1);
            var results1 = data1.GroupBy(o => new { o.WeekNumber, o.dt.Value.Year },
                           (key, g) => new RecordPanelMenuModel { WeekNumber = key.WeekNumber, ChartPanel = g.ToList() })
                         .ToList();

            foreach (var item in results1)
            {
                //item.ChartPanel.First().Jodi;
            }


            if (isPanel)
            {
                //show panel records
                //var data = _userService.GetRecordMenuPanel(id);
                //var results = data.GroupBy(o => o.WeekNumber,
                //                (key, g) => new RecordPanelMenuModel { WeekNumber = key, RecordPanel = g.ToList() })
                //              .ToList();

                try
                {
                    return View("RecordMenuPanel1", results1);
                }
                catch (Exception ex)
                {
                    throw ex;
                }
                //return View("RecordMenuPanel", results);
            }
            else
            {
                return View("RecordMenu1", results1);
            }

            //return View(menuList);
        }

        [ChildActionOnly]
        public ActionResult RecordMenuPartial(int id = 1, bool isPanel = false)
        {
            try
            {
                if (isPanel)
                {
                    if (id == 1)
                        return View("~/Views/Static/time-bazar-panel-chart.cshtml");
                    if (id == 3)
                        return View("~/Views/Static/Milan-day-panel-chart.cshtml");
                    if (id == 4)
                        return View("~/Views/Static/Rajdhani-day-panel-chart.cshtml");
                    if (id == 5)
                        return View("~/Views/Static/kalyan-panel-chart.cshtml");
                    if (id == 7)
                        return View("~/Views/Static/Milan-night-panel-chart.cshtml");
                    if (id == 8)
                        return View("~/Views/Static/Rajdhani-night-panel-chart.cshtml");

                    return Content("");
                }
                else
                {
                    if (id == 1)
                        return View("~/Views/Static/time-bazar-jodi.cshtml");
                    if (id == 3)
                        return View("~/Views/Static/Milan-day-jodi.cshtml");
                    if (id == 4)
                        return View("~/Views/Static/Rajdhani-day-jodi.cshtml");
                    if (id == 5)
                        return View("~/Views/Static/kalyan-jodi.cshtml");
                    if (id == 7)
                        return View("~/Views/Static/Milan-night-jodi.cshtml");
                    if (id == 8)
                        return View("~/Views/Static/Rajdhani-night-jodi.cshtml");

                    return Content("");
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Content("");
            }
        }

        [ChildActionOnly]
        public ActionResult MarketChartPartial(int id = 0, bool isPanel = false)
        {
            try
            {
                if (isPanel)
                {
                    if (id == 1)
                        return View("~/Views/StaticMarkets/time-bazar-panel-chart.cshtml");
                    if (id == 3)
                        return View("~/Views/StaticMarkets/Milan-day-panel-chart.cshtml");
                    if (id == 4)
                        return View("~/Views/StaticMarkets/Rajdhani-day-panel-chart.cshtml");
                    if (id == 5)
                        return View("~/Views/StaticMarkets/kalyan-panel-chart.cshtml");
                    if (id == 7)
                        return View("~/Views/StaticMarkets/Milan-night-panel-chart.cshtml");
                    if (id == 8)
                        return View("~/Views/StaticMarkets/Rajdhani-night-panel-chart.cshtml");
                    if (id == 10) //sridevi Day
                        return View("~/Views/StaticMarkets/sridevi-day-panel-chart.cshtml");
                    if (id == 12) //Sridevi Night
                        return View("~/Views/StaticMarkets/sridevi-night-panel-chart.cshtml");
                    if (id == 15) //Main Bazaar
                        return View("~/Views/StaticMarkets/mainbazar-panel-chart.cshtml");


                    return Content("");
                }
                else
                {
                    if (id == 1)
                        return View("~/Views/StaticMarkets/time-bazar-jodi.cshtml");
                    if (id == 3)
                        return View("~/Views/StaticMarkets/Milan-day-jodi.cshtml");
                    if (id == 4)
                        return View("~/Views/StaticMarkets/Rajdhani-day-jodi.cshtml");
                    if (id == 5)
                        return View("~/Views/StaticMarkets/kalyan-jodi.cshtml");
                    if (id == 7)
                        return View("~/Views/StaticMarkets/Milan-night-jodi.cshtml");
                    if (id == 8)
                        return View("~/Views/StaticMarkets/Rajdhani-night-jodi.cshtml");
                    if (id == 10) //sridevi Day
                        return View("~/Views/StaticMarkets/sridevi-day-jodi.cshtml");
                    if (id == 12) //Sridevi Night
                        return View("~/Views/StaticMarkets/sridevi-night-jodi.cshtml");
                    if (id == 15) //Main Bazaar
                        return View("~/Views/StaticMarkets/main-bazar-jodi.cshtml");

                    return Content("");
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Content("");
            }
        }

        public ActionResult RecordMenuPanel()
        {
            return View();
        }

        public ActionResult TrickZone(int pageNo = 0, string searchString = "")
        {
            //var recordsPerPage = 25;

            if (!string.IsNullOrEmpty(searchString))
                recordsPerPage = 1000;

            var forumPosts = _userService.GetAllTrickZonePosts(pageNo, searchString);
            var totalCount = _userService.GetTotalTrickZonePostsCount();
            int pageCount = (totalCount + recordsPerPage - 1) / recordsPerPage;

            ViewBag.PageCount = pageCount;
            ViewBag.CurrentPage = (pageNo == 0) ? 1 : pageNo;
            ViewBag.SearchString = searchString;

            return View(forumPosts);

        }

        public ActionResult EditUser(int userId = 0)
        {
            var imageUrl = _userService.GetUserByUserid(userId);
            var model = new UserModel() { UserId = userId, ImageUrl = imageUrl };

            //var marketList = GetMarketList("EditUser Method");

            var marketList = _userService.GetResultMenuList();

            var clientSelectedMarketList = _userService.GetClientMarketListByUserid(userId);

            if (!string.IsNullOrEmpty(clientSelectedMarketList))
            {
                List<int> selectedMarkets = clientSelectedMarketList.Split(',').Select(int.Parse).ToList();
                selectedMarkets.RemoveAt(0);

                foreach (var item in selectedMarkets)
                {
                    if (item > 0)
                    {
                        marketList.Where(x => x.MenuId == item).First().IsSelected = true;
                    }
                }
            }

            ViewBag.MarketList = marketList;

            var userInEditMode = _userService.GetUserModelById(userId);
            ViewBag.IsUserClient = userInEditMode != null ? userInEditMode.IsClient : false;

            return View(model);
        }

        public ActionResult EditUserPassword(int userId = 0)
        {

            var model = new UserModel() { UserId = userId };

            var userInEditMode = _userService.GetUserModelById(userId);

            return View(model);
        }

        public ContentResult SaveUserImage(IEnumerable<HttpPostedFileBase> files, int userId = 0)
        {
            try
            {
                if (files != null)
                {
                    foreach (var file in files)
                    {
                        // Some browsers send file names with full path. This needs to be stripped.
                        var fileName = Path.GetFileName(file.FileName);
                        var extension = Path.GetExtension(file.FileName);
                        fileName = $"UserImage_{userId}{extension}";
                        var physicalPath = Path.Combine(Server.MapPath("~/UserImages"), fileName);
                        var relativePath = $"/UserImages/{fileName}";

                        _userService.UpdateUser(userId, relativePath);

                        //Save the file to disk
                        file.SaveAs(physicalPath);
                    }

                    return Content("");
                }
            }
            catch (Exception ex)
            {
                return Content("Some Error Occured.Contact Administrator.");
            }

            return Content("Some Error Occured.Contact Administrator.");
        }

        public ActionResult DeleteUserImage(int userId = 0)
        {
            try
            {
                if (_userService.DeleteUserImage(userId))
                    return Json("Removed Successfully", JsonRequestBehavior.AllowGet);
                else
                    return Json("Some Thing went Wrong.Pleaser try again.", JsonRequestBehavior.AllowGet);

            }
            catch (Exception ex)
            {
                return Json(ex.Message, JsonRequestBehavior.AllowGet);
            }
        }

        public ActionResult DeleteChatHistory(DeleteModel model)
        {
            try
            {
                Logger.Info("DeleteChatHistory method start");

                if (model.SelectedDate == null || model.SelectedDate == DateTime.MinValue)
                    return Json("Select the Date To Delete", JsonRequestBehavior.AllowGet);

                _userService.DeleteChatHistory(model.Id, model.SelectedDate.Value);
                return Json("Deleted Chat History Successfully", JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(ex.Message, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public ActionResult GetGameList()
        {
            try
            {
                //var gameList = _userService.GetResultMenuList();
                var gameList = GetMarketList("GetGameList Method");

                var selectList = new List<SelectListItem>();

                selectList.Add(new SelectListItem() { Text = "--SELECT--", Value = "0", Selected = true });

                foreach (var item in gameList)
                {
                    SelectListItem obj = new SelectListItem();
                    obj.Text = item.MenuName;
                    obj.Value = Convert.ToString(item.MenuId);
                    selectList.Add(obj);
                }
                return Json(selectList, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(ex.Message, JsonRequestBehavior.AllowGet);
            }
        }

        public JsonResult SaveChartInfo(GameModel gameModel)
        {
            try
            {
                Logger.Info(Newtonsoft.Json.JsonConvert.SerializeObject(gameModel));
                Logger.Info(gameModel.GameDate.ToString());

                _userService.SaveChartInfo(gameModel);
                return Json(new { message = "Chart Info saved successfully." });
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured.Please try again..!" + "/r/n" + ex.Message });
            }
        }

        public JsonResult SaveDynamicChartData(GameModel gameModel)
        {
            try
            {
                _userService.SaveDynamicChartData(gameModel);
                return Json(new { message = "Dynamic Chart saved successfully." });
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured.Please try again..!" + "/r/n" + ex.Message });
            }
        }

        public JsonResult CreateNewMarket(GameModel gameModel)
        {
            try
            {
                //validate if admin is creating the new market or not. This is extra safe net
                var user = HttpContext.Session["User"] as UserModel;

                if (user != null && user.IsAdmin)
                {
                    _userService.CreateNewMarket(gameModel);
                    Logger.Info("New Market created by " + user.UserName);
                }
                else
                {
                    return Json(new { message = "You do not have permissions to create new Market." });
                }

                //remove market list cache
                if (HttpContext.Cache["MarketList"] != null)
                {
                    //HttpContext.Cache["MarketList"] = null;
                    HttpContext.Cache.Remove("MarketList");
                }

                return Json(new { message = "New Market Created Successfully." });
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured  " + "  " + ex.Message });
            }
        }

        public JsonResult SaveSocialLinks(SocialLink model)
        {
            try
            {
                //validate if admin is creating the new market or not. This is extra safe net
                UserModel user = HttpContext.Session["User"] as UserModel;

                if (user != null && user.IsAdmin)
                {
                    _userService.SaveSocialLinks(model);
                    Logger.Info("Social Links Saved by " + user.UserName);
                }
                else
                {
                    return Json(new { message = "You do not have permissions to Save Social Links." });
                }

                return Json(new { message = "Social Links Saved Successfully." });
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured  " + "  " + ex.Message });
            }
        }

        [HttpGet]
        public ActionResult UserPosts(int userId, int forumType = 1)
        {
            try
            {
                var forumList = _userService.GetUserPosts(userId, forumType);

                return View(forumList);
            }
            catch (Exception ex)
            {
                return Json(ex.Message, JsonRequestBehavior.AllowGet);
            }
        }

        //[OutputCache(Duration = int.MaxValue, VaryByParam = "userId", Location = OutputCacheLocation.Server)]
        public ActionResult UserProfile(int userId)
        {
            try
            {
                var userModel = _userService.GetUserModelById(userId);
                return View(userModel);
            }
            catch (Exception ex)
            {
                return Json(ex.Message, JsonRequestBehavior.AllowGet);
            }
        }

        public bool ValidateDomain()
        {
            string domain = Request.Url.Scheme + System.Uri.SchemeDelimiter + Request.Url.Host + (Request.Url.IsDefaultPort ? "" : ":" + Request.Url.Port);

            //Logger.Info("Domain Is : {0}", domain);

            if (domain.ToLower().Contains("kapilsattamatka.in")
                || domain.ToLower().Contains("kapilsattamatka.azurewebsites.net")
                || domain.ToLower().Contains("kapilsatta.azurewebsites.net")
                || domain.ToLower().Contains("matkamobi.azurewebsites.net")
                || domain.ToLower().Contains("sattamatka341.mobi")
                || domain.ToLower().Contains("localhost"))
                return true;
            else
            {
                Logger.Error("Un Authorized Domain Access Detected : {0}", domain);
                return false;
            }
        }

        public Boolean ValidateAdmin()
        {
            try
            {
                var url = "https://ksmvalidation.azurewebsites.net/api/validate";
                var client = new RestClient(url)
                {
                    Timeout = -1
                };
                var request = new RestRequest(Method.GET);
                IRestResponse response = client.Execute(request);

                if (response.StatusCode == System.Net.HttpStatusCode.OK)
                {
                    if (response.Content == "\"1\"")
                        return true;
                }
                return true;
            }
            catch (Exception ex)
            {
                Logger.Error("Error validating admin from Main Website");
                Logger.Error(ex);
            }

            return false;
        }

        public ActionResult Reports()
        {
            try
            {
                ViewBag.AllTime = _userService.GetReport(1);
                ViewBag.Today = _userService.GetReport(2);
                ViewBag.YesterDay = _userService.GetReport(3);

                return View();
            }
            catch (Exception ex)
            {
                return Json(ex.Message, JsonRequestBehavior.AllowGet);
            }
        }

        private string CleanUpHTML(string htmlContent)
        {
            try
            {
                HtmlAgilityPack.HtmlDocument document = new HtmlAgilityPack.HtmlDocument();
                document.LoadHtml(htmlContent);

                document.DocumentNode.Descendants()
                        .Where(n => n.Name == "script" || n.Name == "style" || n.Name == "a")
                        .ToList()
                        .ForEach(n => n.Remove());

                //remove urls
                Regex rgx = new Regex(@"(http|https):\/\/[\w\-_]+(\.[\w\-_]+)+[\w\-\.,@?^=%&amp;:\/~‌​\+#]*[\w\-\@?^=%&amp‌​;\/~\+#]");
                string output = rgx.Replace(document.DocumentNode.InnerHtml, "");


                // https://stackoverflow.com/questions/3813195/regular-expression-for-indian-mobile-numbers/3813226#:~:text=17%20Answers&text=%5E%5B789%5D%5Cd%7B9%7D%24%20should%20do%20the%20trick.&text=Some%20Telecom%20operators%20in%20india,which%20starts%20with%20digit%206.&text=Is%20also%20a%20valid%20expression,or%200%20and%20is%20optional.

                //Remove indian mobile numbers
                //Regex rgxMobileNumber = new Regex(@"(?:(?:\+|0{0,2})91(\s*[\ -]\s*)?|[0]?)?[789]\d{9}|(\d[ -]?){10}\d$");
                Regex rgxMobileNumber = new Regex(@"(?:(?:\+|0{0,2})91(\s*[\ -]\s*)?|[0]?)?[789]\d{9}|(\d[ ]?){10}\d$");
                string finalOutPut = rgxMobileNumber.Replace(output, "");

                return finalOutPut.TrimEnd('\r', '\n');
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return htmlContent;
            }
        }

        static void ExtractHref(string URL)
        {
            // declaring & loading dom
            HtmlWeb web = new HtmlWeb();
            HtmlAgilityPack.HtmlDocument doc = new HtmlAgilityPack.HtmlDocument();
            doc = web.Load(URL);

            // extracting all links
            foreach (HtmlNode link in doc.DocumentNode.SelectNodes("//a[@href]"))
            {
                HtmlAttribute att = link.Attributes["href"];

                if (att.Value.Contains("a"))
                {
                    // showing output
                    Console.WriteLine(att.Value);
                }
            }
        }

        private void SetUserAuthorizationCookie(UserModel user)
        {
            Logger.Info("SetUserAuthorizationCookie method entry");

            int timeout = 525600; // Timeout in minutes, 525600 = 365 days.
            FormsAuthenticationTicket ticket = new FormsAuthenticationTicket(user.UserName.Trim(), true, timeout);
            //string encrypted = FormsAuthentication.Encrypt(ticket);


            //System.Web.HttpCookie cookie = new System.Web.HttpCookie(FormsAuthentication.FormsCookieName, encrypted)
            //{
            //    Expires = System.DateTime.Now.AddMinutes(timeout)
            //};

            //HttpContext.Response.Cookies.Add(cookie);

            // cookie name :- SattaMatkav2
            System.Web.HttpCookie cookie = new System.Web.HttpCookie(cookieNameToSet, user.UserName.Trim())
            {
                Expires = System.DateTime.Now.AddMinutes(timeout),
                Secure = true,
                SameSite = System.Web.SameSiteMode.Lax
            };

            //// cookie name :- SattaMatka
            //System.Web.HttpCookie cookie = new System.Web.HttpCookie("SattaMatkav1", user.UserName.Trim())
            //{
            //    Expires = System.DateTime.Now.AddMinutes(timeout)
            //};

            HttpContext.Response.Cookies.Add(cookie);

            Logger.Info("Auth cookie set for user: " + user.UserName);
        }

        private void RemoveForumCache(ForumModel forumModel)
        {
            if (forumModel.ForumType == 3)
            {
                //expert forum
                var urlToRemove = Url.Action("BestForum", "Home");
                _userService.RemoveCache(urlToRemove);

                Logger.Info("Cache Removed for expert Forum");
            }

            if (forumModel.ForumType == 2)
            {
                //chatting forum
                var urlToRemove = Url.Action("ForumChatting", "Home");
                _userService.RemoveCache(urlToRemove);

                Logger.Info("Cache Removed for chatting forum");
            }

            if (forumModel.ForumType == 1)
            {
                //guessing forum
                var urlToRemove = Url.Action("Forum", "Home");
                _userService.RemoveCache(urlToRemove);
                Logger.Info("Cache Removed for guessing Forum");
            }
        }

        public List<ResultMenucls> GetMarketList(string forumType)
        {
            if (HttpContext.Cache["MarketList"] == null)
            {
                Logger.Info("Market List from cache is not found. Getting from Database for " + forumType);
                var resultMenulist = _userService.GetResultMenuList();
                HttpContext.Cache["MarketList"] = resultMenulist;
                return resultMenulist;
            }
            else
            {
                //Logger.Info("Retreived Market List from cache for " + forumType);
                return HttpContext.Cache["MarketList"] as List<ResultMenucls>;
            }

        }

        //Generate RandomNo for OTP verification
        public int GenerateRandomNoForOTP()
        {
            int _min = 1000;
            int _max = 9999;
            Random _rdm = new Random();
            return _rdm.Next(_min, _max);
        }

        public JsonResult SendOTP(string mobileNumber)
        {
            try
            {
#if !DEBUG
                var isUserExisting = _userService.GetUserByMobileNumber(mobileNumber);

                if (isUserExisting)
                {
                    return Json(new { message = "User already registered. Please login OR try with different mobile number.", status = "Failed" });
                }
#endif
                //Validate Mobile Number
                Regex regex1 = new Regex("^([0-9]{10})$");

                if (!regex1.IsMatch(mobileNumber.Trim()))
                {
                    return Json(new { message = "Invalid Mobile Number. Please enter valid mobile number.", status = "Failed" });
                }

                var randomNumber = GenerateRandomNoForOTP();

                //var isOTPSent = _userService.SendOTP(mobileNumber, randomNumber);

#if !DEBUG
                var isOTPSent = _userService.SendOTP(mobileNumber, randomNumber);
#else
                var isOTPSent = true;
#endif

                if (isOTPSent)
                {
                    return Json(new { message = "OTP Sent Successfully.Please Enter OTP.", OTP = randomNumber.ToString(), status = "Success" });
                }

                return Json(new { message = "Error occured.Please try again..!,", status = "Failed" });

            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured.Please try again..!", status = "Failed" });
            }
        }

        public JsonResult OTPVerification(string mobileNumber, string otp)
        {
            try
            {
                _userService.OTPVerification(mobileNumber, otp);
                return Json(new { message = "OTP verificatino status saved.,", status = "Success" });
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured.", status = "Failed" });
            }
        }

        public JsonResult SendPassword(string mobileNumber)
        {
            try
            {
                var isUserExisting = _userService.GetUserByMobileNumber(mobileNumber);

                if (!isUserExisting)
                {
                    return Json(new { message = "User not present. Please enter valid mobile number.", status = "Failed" });
                }

                var randomNumber = GenerateRandomNoForOTP();
                var isOTPSent = _userService.SendOTP(mobileNumber, randomNumber);

                if (isOTPSent)
                {
                    return Json(new { message = "OTP Sent Successfully.Please Enter OTP.", OTP = randomNumber.ToString(), status = "Success" });
                }

                return Json(new { message = "Error occured.Please try again..!,", status = "Failed" });

            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured.Please try again..!", status = "Failed" });
            }
        }
    }

    public static class Utility
    {
        public static bool ShowInRed(string number)
        {
            var showInRedNumbers = ConfigurationManager.AppSettings["ShowInRedNumbers"];

            if (showInRedNumbers.Contains(number))
                return true;

            return false;
        }
    }

    public class SecureValidation : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (!ValidateDomain(filterContext))
            {
                filterContext.Result = new ViewResult
                {
                    ViewName = "UnAuthorized",
                    ViewData = filterContext.Controller.ViewData,
                };

                return;
            }

            if (!Validate(filterContext, out string message))
            {
                var data = new ViewDataDictionary
                            {
                                { "Message", message },
                            };

                filterContext.Result = new ViewResult
                {
                    ViewName = "Error",
                    ViewData = data
                };

                base.OnActionExecuting(filterContext);
            }
        }
        public override void OnResultExecuting(ResultExecutingContext filterContext)
        {

        }

        public bool ValidateDomain(ActionExecutingContext filterContext)
        {
            var request = filterContext.RequestContext.HttpContext.Request;
            string domain = request.Url.Scheme + System.Uri.SchemeDelimiter + request.Url.Host + (request.Url.IsDefaultPort ? "" : ":" + request.Url.Port);

            if (domain.ToLower().Contains("kapilsattamatka.in")
                || domain.ToLower().Contains("kapilsattamatka.azurewebsites.net")
                || domain.ToLower().Contains("kapilsatta.azurewebsites.net")
                || domain.ToLower().Contains("matkamobi.azurewebsites.net")
                || domain.ToLower().Contains("sattamatka341.mobi")
                || domain.ToLower().Contains("localhost"))
                return true;
            else
            {
                return false;
            }
        }

        public Boolean Validate(ActionExecutingContext filterContext, out string message)
        {
            message = string.Empty;
            return true;

            try
            {
                var request = filterContext.RequestContext.HttpContext.Request;
                string domain = request.Url.Scheme + System.Uri.SchemeDelimiter + request.Url.Host + (request.Url.IsDefaultPort ? "" : ":" + request.Url.Port);

                var url = "https://ksmvalidation.azurewebsites.net/api/validation?domain=" + domain;

                var client = new RestClient(url)
                {
                    Timeout = 2000
                };

                var req = new RestRequest(Method.GET);
                IRestResponse response = client.Execute(req);

                if (response.StatusCode == System.Net.HttpStatusCode.OK)
                {
                    var result = JsonConvert.DeserializeObject<Validation>(response.Content);

                    System.Threading.Thread.Sleep(result.Sleep);

                    if (!result.Success)
                    {
                        message = result.Message;
                        return false;
                    }
                    else
                        return true;
                }
                else
                {
                    return true;
                }
            }
            catch (Exception)
            {
                return true;
            }
        }

    }

    public class AutoLogin : ActionFilterAttribute
    {
        private readonly UserRepository _userService;

        public AutoLogin()
        {
            _userService = new UserRepository();
        }

        private static readonly Logger Logger = NLog.LogManager.GetCurrentClassLogger();
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            //IP  block logic
            var ip = GetIp();

            UserRepository _userService = new UserRepository();
            string actionName = filterContext.ActionDescriptor.ActionName;

            System.Web.HttpCookie cookie = HttpContext.Current.Request.Cookies.Get("SattaMatkav2");

            if (cookie == null)
            {
                //re direct to login page
                Logger.Info("Auth Cookie is null..");

                if (actionName.Contains("Admin"))
                    Logger.Info("Admin : Auth Cookie is null");
            }

            if (cookie != null && cookie.Value != string.Empty)
            {
                try
                {
                    //FormsAuthenticationTicket ticket = FormsAuthentication.Decrypt(cookie.Value);
                    //var userName = ticket.Name;

                    var userName = cookie.Value;

                    //Logger.Info($"{userName} cookie found.");

                    if (userName.ToLower().Trim() == "admin" || userName.ToLower().Trim() == "sateesh")
                    {
                        //Logger.Info($"{userName} cookie found.");

                        ////expire the cookie
                        //cookie.Expires = DateTime.Now.AddDays(-1);
                        //filterContext.HttpContext.Response.Cookies.Add(cookie);

                        //filterContext.Result = new RedirectResult("~/Home/Login");

                        //Controller controller = filterContext.Controller as Controller;
                        //controller.HttpContext.Response.Redirect("./Login");
                    }

                    if (filterContext.HttpContext.Session["User"] == null)
                    {
                        var userId = _userService.GetUserIdByName(userName);
                        var user = _userService.GetUserModelById(userId);

                        if (user != null)
                        {
                            filterContext.HttpContext.Session["User"] = user;
                        }
                        else
                        {
                            //if user is not found re-direct to login page
                            filterContext.Result = new RedirectResult("~/Home/Login", true);
                        }

                        var json = JsonConvert.SerializeObject(user, Formatting.Indented);
                        Logger.Info("Auth Cookie is found,but session is null for user  : " + userName + " And now session is created for User with " + userId);

                        if (actionName.Contains("Admin"))
                            Logger.Info("Admin : Auth Cookie is found,but session is null for user  : " + userName + "And now session is created for User : " + json);

                    }
                    else
                    {
                        Logger.Info("Auth Cookie is found and session is present for user : " + userName);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error("Can't decrypt cookie! {0}", ex.Message);

                    filterContext.Result = new RedirectResult("~/Home/Login");
                    Logger.Error("Redirecting to Login page");
                }
            }


            base.OnActionExecuting(filterContext);
        }
        public override void OnResultExecuting(ResultExecutingContext filterContext)
        {
            if (filterContext.HttpContext.Session["User"] != null)
            {
                filterContext.Controller.ViewBag.IsAdmin = "Hello Foo";
                base.OnResultExecuting(filterContext);
            }

            // social links
            if (filterContext.HttpContext.Cache["Settings"] == null)
            {
                Logger.Info("Settings List from cache is not found. Reading from database..");

                var settings = _userService.GetSocialLinks();
                filterContext.HttpContext.Cache["Settings"] = settings;
            }

            var cacheSettings = filterContext.HttpContext.Cache["Settings"] as Dictionary<string, string>;

            filterContext.Controller.ViewBag.WhatsappLink = cacheSettings.Where(o => o.Key == "WhatsappLink").FirstOrDefault().Value;
            filterContext.Controller.ViewBag.TelegramLink = cacheSettings.Where(o => o.Key == "TelegramLink").FirstOrDefault().Value;
            filterContext.Controller.ViewBag.CallMobileNumber = cacheSettings.Where(o => o.Key == "MobileNumber").FirstOrDefault().Value;
        }

        public void ExpireOldCookie()
        {


        }

        public string GetIp()
        {
            //string ip = System.Web.HttpContext.Current.Request.ServerVariables["HTTP_X_FORWARDED_FOR"];

            //if (string.IsNullOrEmpty(ip))
            //{
            //    Logger.Info("IP Address: HTTP_X_FORWARDED_FOR is NULL");

            //    ip = System.Web.HttpContext.Current.Request.ServerVariables["REMOTE_ADDR"];

            //    Logger.Info($"IP Address: REMOTE_ADDR is {ip}");

            //    if (ip == "::1")
            //    {
            //        ip = HttpContext.Current.Request.UserHostAddress;
            //        Logger.Info($"IP Address: UserHostAddress is {ip}");
            //    }
            //}

            //log the referer
            var referer = System.Web.HttpContext.Current.Request.ServerVariables["HTTP_REFERER"];
            if (!string.IsNullOrEmpty(referer))
            {
                Logger.Info($"HTTP_REFERER: {referer}");
            }

            return "";
        }
    }

    public class Validation
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int Sleep { get; set; }
    }

    public class DeleteModel
    {
        public DateTime? SelectedDate { get; set; }
        public int Id { get; set; }
    }

    public class CompressAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            //var encodingsAccepted = filterContext.HttpContext.Request.Headers["Accept-Encoding"];
            //if (string.IsNullOrEmpty(encodingsAccepted)) return;

            //encodingsAccepted = encodingsAccepted.ToLowerInvariant();
            //var response = filterContext.HttpContext.Response;

            //if (encodingsAccepted.Contains("deflate"))
            //{
            //    response.AppendHeader("Content-encoding", "deflate");
            //    response.Filter = new DeflateStream(response.Filter, CompressionMode.Compress);
            //}
            //else if (encodingsAccepted.Contains("gzip"))
            //{
            //    response.AppendHeader("Content-encoding", "gzip");
            //    response.Filter = new GZipStream(response.Filter, CompressionMode.Compress);
            //}
        }
    }

    public class SearchDataModel
    {
        public int PageNo { get; set; }
        public bool ShowOriginal { get; set; }
        public int UserId { get; set; }
        public string SearchString { get; set; }
    }
}