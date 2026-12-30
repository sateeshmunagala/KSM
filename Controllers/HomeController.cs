using KSM.Presentation.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using KSM.Presentation.Repository;
using System.IO;
using RestSharp;
using HtmlAgilityPack;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using System.Text;
using System.Threading.Tasks;

namespace KSM.Presentation.Controllers
{
    //[SecureValidation]
    [GlobalViewData]
    public class HomeController : LegacyControllerBase
    {
        private readonly ILogger<HomeController> Logger;

        private readonly UserRepository _userService;
        private readonly IMemoryCache _cache;
        private int recordsPerPage = 20;


        public HomeController(ILogger<HomeController> logger, ILoggerFactory loggerFactory, IMemoryCache cache)
        {
            Logger = logger;
            _cache = cache;
            _userService = new UserRepository(loggerFactory.CreateLogger<UserRepository>(), loggerFactory, cache);
        }

#if (!DEBUG)
        //cache the home page for every 3 hours unless there is a result update
        [OutputCache(Duration = 3600, PolicyName = LegacyOutputCachePolicy.Name)]
        [ResponseCache(Location = ResponseCacheLocation.None)]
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

        [OutputCache(Duration = 1800, PolicyName = LegacyOutputCachePolicy.Name)]
        [ResponseCache(Location = ResponseCacheLocation.None)]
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
        [OutputCache(Duration = 5, VaryByQueryKeys = new[] { "pageNo", "userid", "searchString", "myUserId", "showoriginal", "selectedMarketId", "id" }, PolicyName = LegacyOutputCachePolicy.Name)]
        [ResponseCache(Location = ResponseCacheLocation.None)]
        public async Task<ActionResult> Forum(IFormCollection form,  int pageNo = 0, int userid = 0, string searchString = "", int myUserId = 0, bool showoriginal = false, int selectedMarketId = 0, int id = 0)
        {
            //var recordsPerPage = 25;
            var loggedInUser = HttpContext.Session.GetUser();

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

            var forumPosts = await _userService.GetAllForumPostsAsync(pageNo, searchString, userid, showoriginal, selectedMarketId);
            var totalCount = await _userService.GetTotalForumPostsCountAsync(0);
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
        //cache the Expert Forum page for anonymous visitors for 5 seconds; saves, deletes and result saves clear it
        [OutputCache(Duration = 5, VaryByQueryKeys = new[] { "pageNo", "userid", "searchString", "myUserId", "showoriginal", "id" }, PolicyName = LegacyOutputCachePolicy.Name)]
        [ResponseCache(Location = ResponseCacheLocation.None)]
        public async Task<ActionResult> BestForum(int pageNo = 0, string searchString = "", int myUserId = 0, int userid = 0, bool showoriginal = false, int id = 0)
        {
            //var recordsPerPage = 25;

            var loggedInUser = HttpContext.Session.GetUser();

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

            var forumPosts = await _userService.GetAllBestForumPostsAsync(pageNo, searchString, userid, showoriginal);
            var totalCount = await _userService.GetTotalBestForumPostsCountAsync();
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

            return View("ExpertForum", forumPosts);

        }

        //This method is for Chatting Forum
        //cache the Chatting Forum page for every 5 minutes unless there is a result update
        [OutputCache(Duration = 5, VaryByQueryKeys = new[] { "pageNo", "userid", "searchString", "myUserId", "showoriginal", "id" }, PolicyName = LegacyOutputCachePolicy.Name)]
        [ResponseCache(Location = ResponseCacheLocation.None)]
        public async Task<ActionResult> ForumChatting(int pageNo = 0, int userid = 0, string searchString = "", int myUserId = 0, bool showoriginal = false, int id = 0)
        {
            //var recordsPerPage = 25;
            var loggedInUser = HttpContext.Session.GetUser();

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

            var forumPosts = await _userService.GetAllChattingForumPostsAsync(pageNo, searchString, userid, showoriginal);
            var totalCount = await _userService.GetTotalForumPostsCountAsync(1);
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
        [OutputCache(Duration = int.MaxValue, PolicyName = LegacyOutputCachePolicy.Name)]
        [ResponseCache(Location = ResponseCacheLocation.None)]
        [OverrideActionFiltersAttribute]
        public ActionResult Login()
        {
            ViewBag.ReturnUrl = "";
            return View(new UserModel());
        }

        [OverrideActionFiltersAttribute]
        public async Task<ActionResult> LogOut()
        {
            await SignOutUserAsync();
            return RedirectToActionPermanent("Index", "Home");
        }

        [HttpPost]
        [OverrideActionFiltersAttribute]
        public async Task<ActionResult> Login(UserModel user, string returnUrl)
        {

            if (user != null)
            {
                var loggedInUser = _userService.GetUser(user);

                if (loggedInUser != null)
                {
                    Logger.Info("User Logged in with username: " + loggedInUser.UserName);

                    await SignInUserAsync(loggedInUser, setLegacyCookie: true);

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
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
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
                var registeredUser = _userService.CreateUser(AsNewlyRegisteredUser(user));
                //enhancement -- Auto Login user by setting auth cookie
                //disable auto login as per Aman on 25th SEP-2024 (session only, no persistent cookie)
                if (registeredUser != null)
                    HttpContext.Session.SetUser(registeredUser);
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
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        [OverrideActionFiltersAttribute]
        public ActionResult ForgotPassword()
        {
            return View(new UserModel());
        }

        //[Route("satta-matka-admin")]
        // Access is checked in the action (same as master) so non-admins get master's Error view.
        public ActionResult SattaMatkaDashBoard()
        {
            Logger.Info("SattaMatkaDashBoard method called..");

            var loggedInUser = HttpContext.Session.GetUser();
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
            var loggedInUser = HttpContext.Session.GetUser();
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

            if (string.IsNullOrWhiteSpace(clientMarketsString))
            {
                ViewBag.MenuList = new List<SelectListItem> { new SelectListItem() { Text = "--SELECT--", Value = "0", Selected = true } };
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

        [Authorize(Roles = "Admin")]
        public JsonResult GetAllUsers()
        {
            List<UserModel> userList = null;
            try
            {
                userList = _userService.GetAllUsers();

                var jsonResult = Json(userList, JsonRequestBehavior.AllowGet);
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

        //[AcceptVerbs(HttpVerbs.Post)]
        [HttpPost]
        [Authorize(Roles = "Admin,Client")]
        [ValidateJsonRequest]
        public JsonResult SaveResultMenu([FromBody] ResultMenuRequest request)
        {
            var resultMenuModel = request.ResultMenuModel;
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

        [HttpPost]
        [Authorize(Roles = "Admin,Client")]
        [ValidateJsonRequest]
        public ActionResult SaveFreeGameMenu([FromBody] FreeGameRequest request)
        {
            if (!DateTime.TryParse(request.MenuModel.FreeGameMenuDate, CultureInfo.GetCultureInfo("en-AU"),
                DateTimeStyles.None, out var date))
                return BadRequest(new { message = "Invalid free-game date." });

            var menuModel = new FreeGameMenuModel
            {
                Id = request.MenuModel.Id,
                Open = request.MenuModel.Open,
                Jodi = request.MenuModel.Jodi,
                Panna = request.MenuModel.Panna,
                MenuId = request.MenuModel.MenuId,
                FreeGameMenuDate = date
            };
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

        [HttpPost]
        [ValidateJsonRequest]
        public JsonResult PostForumTopic([FromBody] ForumRequest request)
        {
            var forumModel = request.ForumModel.ToModel();
            var user = HttpContext.Session.GetUser();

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

        [HttpPost]
        [ValidateJsonRequest]
        public JsonResult PostForumTwoTopic([FromBody] ForumRequest request)
        {
            var forumModel = request.ForumModel.ToModel();
            var user = HttpContext.Session.GetUser();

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

        [HttpPost]
        [ValidateJsonRequest]
        public JsonResult PostForumTwoComment([FromBody] ForumRequest request)
        {
            var forumModel = request.ForumModel.ToModel();
            var user = HttpContext.Session.GetUser();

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
        [HttpPost]
        [ValidateJsonRequest]
        public JsonResult PostForumComment([FromBody] ForumRequest request)
        {
            var forumModel = request.ForumModel.ToModel();
            var user = HttpContext.Session.GetUser();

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

        [HttpPost]
        [ValidateJsonRequest]
        public JsonResult LikeForumPost([FromBody] ForumRequest request)
        {
            var forumModel = request.ForumModel.ToModel();
            var user = HttpContext.Session.GetUser();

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

        [HttpPost]
        [ValidateJsonRequest]
        public JsonResult DeleteForumPost([FromBody] ForumRequest request)
        {
            var forumModel = request.ForumModel.ToModel();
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

        [HttpPost]
        [ValidateJsonRequest]
        public JsonResult PostBestForumComment([FromBody] ForumRequest request)
        {
            var forumModel = request.ForumModel.ToModel();
            var user = HttpContext.Session.GetUser();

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

        [HttpPost]
        public void Update(IEnumerable<UserModel> models)
        {

        }

        [Authorize(Roles = "Admin")]
        public async Task<string> BlockUser(int id = 0)
        {
            if (_userService.BlockUser(id))
            {
                var user = HttpContext.Session.GetUser();
                if (user != null && user.UserId == id)
                    await SignOutUserAsync();

                Logger.Info("User block status updated for user id: " + id);

                return "User has been blocked successfully.";

            }

            return "Unable to block user.Please try again or contact administrator";
        }

        [Authorize(Roles = "Admin")]
        public string UnBlockUser(int id = 0)
        {
            if (_userService.UnBlockUser(id))
                return "User has been un blocked successfully.";

            return "Unable to un block user.Please try again or contact administrator";
        }

        [Authorize(Roles = "Admin")]
        public string ApproveUser(int id = 0)
        {
            if (_userService.ApproveUser(id))
                return "User has been Approved successfully.";

            return "Unable to Approve user.Please try again or contact administrator.";
        }

        [Authorize(Roles = "Admin")]
        public string DeleteUser(int id = 0)
        {
            if (_userService.DeleteUser(id))
                return "User has been Deleted successfully.";

            return "Unable to Delete user. Please try again or contact administrator.";
        }

        [Authorize(Roles = "Admin")]
        public string ApproveClient(int id = 0)
        {
            if (_userService.ApproveUser(id, true))
                return "User has been Approved successfully.";

            return "Unable to Approve user.Please try again or contact administrator.";
        }

        [Authorize(Roles = "Admin")]
        public string PromoteUserToExpertForum(int id = 0)
        {
            if (_userService.PromoteUserToExpertForum(id))
                return "User has been promoted to Expert Forum successfully.";

            return "Unable to promote user.Please try again or contact administrator.";
        }

        [HttpPost]
        [ValidateJsonRequest]
        public PartialViewResult GetBestForumData([FromBody] BestForumSearchRequest request)
        {
            var requestData = request;

            var loggedInUser = HttpContext.Session.GetUser();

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

            var searchString = requestData.SearchString ?? "";
            var forumPosts = _userService.GetAllBestForumPosts(requestData.PageNo, searchString, requestData.UserId, requestData.ShowOriginal);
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
            var userId = _userService.GetUserIdByName(searchString);
            _userService.SaveReport(loggedInUser != null ? loggedInUser.UserId : 0, userId);

            // Return JSON data
            return PartialView("_MyBestForumPartialView", forumPosts);
        }

#if (!DEBUG)
        //[Route("~/Home/time-bazar")]
        //[Route("~/time-bazar")]
        //cache the home page for every 1 hr unless there is a result update
        [OutputCache(Duration = 3600, VaryByQueryKeys = new[] { "id", "isPanel" }, PolicyName = LegacyOutputCachePolicy.Name)]
        [ResponseCache(Location = ResponseCacheLocation.None)]
#endif
        public ActionResult RecordMenu(int id = 1, bool isPanel = false)
        {
            var marketList = _userService.GetMarketList();
            var currentMarket = marketList.Where(o => o.MenuId == id).FirstOrDefault();
            if (currentMarket == null)
            {
                // Unknown, inactive or blocked market (old bookmarks, search-engine entries, scanners): 404 instead of a 500.
                return NotFound("Market not found.");
            }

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

        [NonAction]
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

        [NonAction]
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
            // Legacy page: its view was removed (it already failed in the .NET Framework site); RecordMenuPanel1 is the live page.
            return NotFound();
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

        [Authorize(Roles = "Admin")]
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

        [Authorize(Roles = "Admin")]
        public ActionResult EditUserPassword(int userId = 0)
        {

            var model = new UserModel() { UserId = userId };

            var userInEditMode = _userService.GetUserModelById(userId);

            return View(model);
        }

        [Authorize(Roles = "Admin")]
        public ContentResult SaveUserImage(IEnumerable<IFormFile> files, int userId = 0)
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
                        var physicalPath = Path.Combine(AppConfig.MapPath("~/UserImages"), fileName);
                        var relativePath = $"/UserImages/{fileName}";

                        _userService.UpdateUser(userId, relativePath);

                        //Save the file to disk
                        using (var stream = new FileStream(physicalPath, FileMode.Create))
                        {
                            file.CopyTo(stream);
                        }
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

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateJsonRequest]
        public ActionResult DeleteUserImage([FromBody] UserIdRequest request)
        {
            var userId = request.UserId;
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

        [HttpPost]
        [Authorize(Roles = "Admin,Client")]
        [ValidateJsonRequest]
        public ActionResult DeleteChatHistory([FromBody] DeleteChatHistoryRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Model.SelectedDate))
                return Json("Select the Date To Delete", JsonRequestBehavior.AllowGet);

            if (!DateTime.TryParse(request.Model.SelectedDate, CultureInfo.GetCultureInfo("en-AU"),
                DateTimeStyles.None, out var selectedDate))
                return BadRequest(new { message = "Invalid date. Select the date to delete." });

            var model = new DeleteModel { Id = request.Model.Id, SelectedDate = selectedDate };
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

        [HttpPost]
        [Authorize(Roles = "Admin,Client")]
        [ValidateJsonRequest]
        public JsonResult SaveChartInfo([FromBody] GameRequest request)
        {
            var gameModel = request.GameModel;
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

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateJsonRequest]
        public JsonResult SaveDynamicChartData([FromBody] GameRequest request)
        {
            var gameModel = request.GameModel;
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

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateJsonRequest]
        public JsonResult CreateNewMarket([FromBody] GameRequest request)
        {
            var gameModel = request.GameModel;
            try
            {
                //validate if admin is creating the new market or not. This is extra safe net
                var user = HttpContext.Session.GetUser();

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
                _cache.Remove("MarketList");

                return Json(new { message = "New Market Created Successfully." });
            }
            catch (Exception ex)
            {
                Logger.Error(ex);
                return Json(new { message = "Error occured  " + "  " + ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateJsonRequest]
        public JsonResult SaveSocialLinks([FromBody] SocialLinksRequest request)
        {
            var model = request.Model;
            try
            {
                //validate if admin is creating the new market or not. This is extra safe net
                UserModel user = HttpContext.Session.GetUser();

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

        [NonAction]
        public bool ValidateDomain()
        {
            string domain = Request.Scheme + System.Uri.SchemeDelimiter + Request.Host.Value;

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

        [NonAction]
        public Boolean ValidateAdmin()
        {
            try
            {
                var url = "https://ksmvalidation.azurewebsites.net/api/validate";
                var client = new RestClient(new RestClientOptions(url)
                {
                    Timeout = System.Threading.Timeout.InfiniteTimeSpan
                });
                var request = new RestRequest();
                RestResponse response = client.Execute(request);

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

        [NonAction]
        public List<ResultMenucls> GetMarketList(string forumType)
        {
            if (!_cache.TryGetValue("MarketList", out List<ResultMenucls> cachedMarketList))
            {
                Logger.Info("Market List from cache is not found. Getting from Database for " + forumType);
                var resultMenulist = _userService.GetResultMenuList();
                _cache.Set("MarketList", resultMenulist);
                return resultMenulist;
            }
            else
            {
                //Logger.Info("Retreived Market List from cache for " + forumType);
                return cachedMarketList;
            }

        }

        //Generate RandomNo for OTP verification
        [NonAction]
        public int GenerateRandomNoForOTP()
        {
            int _min = 1000;
            int _max = 9999;
            Random _rdm = new Random();
            return _rdm.Next(_min, _max);
        }

        [HttpPost]
        [ValidateJsonRequest]
        public JsonResult SendOTP([FromBody] SendOtpRequest request)
        {
            var mobileNumber = request.MobileNumber;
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

        [HttpPost]
        [ValidateJsonRequest]
        public JsonResult OTPVerification([FromBody] VerifyOtpRequest request)
        {
            var mobileNumber = request.MobileNumber;
            var otp = request.Otp;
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
            var showInRedNumbers = AppConfig.Setting("ShowInRedNumbers");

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
                    ViewData = ((Controller)filterContext.Controller).ViewData,
                };

                return;
            }

            if (!Validate(filterContext, out string message))
            {
                var data = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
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

        [NonAction]
        public bool ValidateDomain(ActionExecutingContext filterContext)
        {
            var request = filterContext.HttpContext.Request;
            string domain = request.Scheme + System.Uri.SchemeDelimiter + request.Host.Value;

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
                var request = filterContext.HttpContext.Request;
                string domain = request.Scheme + System.Uri.SchemeDelimiter + request.Host.Value;

                var url = "https://ksmvalidation.azurewebsites.net/api/validation?domain=" + domain;

                var client = new RestClient(new RestClientOptions(url)
                {
                    Timeout = TimeSpan.FromMilliseconds(2000)
                });

                var req = new RestRequest();
                RestResponse response = client.Execute(req);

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

    public class GlobalViewDataAttribute : ActionFilterAttribute
    {
        private static UserRepository CreateUserService(HttpContext context)
        {
            var loggerFactory = context.RequestServices.GetRequiredService<ILoggerFactory>();
            return new UserRepository(loggerFactory.CreateLogger<UserRepository>(), loggerFactory, context.RequestServices.GetService<IMemoryCache>());
        }

        public override void OnResultExecuting(ResultExecutingContext filterContext)
        {
            if (filterContext.ActionDescriptor.EndpointMetadata.OfType<OverrideActionFiltersAttribute>().Any())
                return;

            var logger = filterContext.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger<GlobalViewDataAttribute>();
            var _userService = CreateUserService(filterContext.HttpContext);
            var cache = filterContext.HttpContext.RequestServices.GetRequiredService<IMemoryCache>();
            var controller = filterContext.Controller as Controller;

            if (filterContext.HttpContext.Session.GetUser() != null)
            {
                controller.ViewBag.IsAdmin = "Hello Foo";
            }

            // social links
            if (!cache.TryGetValue("Settings", out Dictionary<string, string> cacheSettings))
            {
                logger.Info("Settings List from cache is not found. Reading from database..");

                cacheSettings = _userService.GetSocialLinks();
                cache.Set("Settings", cacheSettings);
            }

            controller.ViewBag.WhatsappLink = cacheSettings.Where(o => o.Key == "WhatsappLink").FirstOrDefault().Value;
            controller.ViewBag.TelegramLink = cacheSettings.Where(o => o.Key == "TelegramLink").FirstOrDefault().Value;
            controller.ViewBag.CallMobileNumber = cacheSettings.Where(o => o.Key == "MobileNumber").FirstOrDefault().Value;
            base.OnResultExecuting(filterContext);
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