using KSM.Presentation.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace KSM.Presentation.Repository
{
    public partial class UserRepository
    {
        public int countPerPage = 20;
        private readonly ILogger<UserRepository> Logger;
        private readonly ILogger forumPostsLogger;
        private readonly IMemoryCache _cache;

        private static (string Username, string Password) GetSmsCredentials()
        {
            var username = AppConfig.Setting("SMSUsername");
            var password = AppConfig.Setting("SMSPassword");

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("SMS gateway credentials are not configured.");

            return (username, password);
        }

        public UserRepository(ILogger<UserRepository> logger = null, ILoggerFactory loggerFactory = null, IMemoryCache cache = null)
        {
            Logger = logger ?? NullLogger<UserRepository>.Instance;
            forumPostsLogger = loggerFactory?.CreateLogger("ForumPostsLogger") ?? NullLogger.Instance;
            _cache = cache;
        }
        public UserModel CreateUser(UserModel user)
        {
            var autoApproveFlag = AppConfig.Setting("GuessingForumAutoApproveRegisteredUsersFlag");

            using (var db = new KSMEntities())
            {
                User newUser = new User
                {
                    UserName = user.UserName.Trim(),
                    MobileNumber = user.MobileNumber.Trim(),
                    IsActive = true,
                    IsBlocked = false,
                    Password = user.Password.Trim(),
                    UpdatedDate = DateTime.Now,
                    CreatedDate = DateTime.Now,
                    EmailId = user.EmailId,
                    //DOB = Convert.ToDateTime(user.DateOfBirth),
                    City = user.City,
                    //Gender = (user.Gender == "Male") ? true : false,
                    IsAdmin = false,
                    IsApproved = Convert.ToBoolean(autoApproveFlag)
                };

                db.Users.Add(newUser);
                db.SaveChanges();

                //set newly created userid
                user.UserId = newUser.UserId;
                return user;
            }
        }

        public UserModel Login(UserModel user)
        {
            UserModel userobj = new UserModel();

            if (user != null)
            {
                try
                {
                    using (var KDB = new KSMEntities())
                    {
                        User usertbl = KDB.Users.Where(o => o.MobileNumber == user.MobileNumber && o.Password == user.Password).FirstOrDefault();

                        if (usertbl != null)
                        {
                            userobj.MobileNumber = usertbl.MobileNumber;
                            userobj.Password = usertbl.Password;
                        }
                        else
                        {
                            return userobj;
                        }
                    }
                }
                catch (Exception ex)
                {
                    string exceptionmessage = ex.Message;
                }
            }

            return userobj;
        }

        public UserModel GetUser(UserModel user)
        {
            UserModel userobj = null;

            if (user != null)
            {
                try
                {
                    using (var db = new KSMEntities())
                    {
                        var usertbl = db.Users
                                        .Where(o => (o.MobileNumber == user.UserName || o.UserName == user.UserName)
                                                && o.Password == user.Password.Trim()
                                                && o.IsBlocked == false
                                                && o.IsApproved == true
                                                && o.IsActive == true)
                                        .FirstOrDefault();

                        if (usertbl != null)
                        {
                            userobj = new UserModel
                            {
                                UserName = usertbl.UserName,
                                MobileNumber = usertbl.MobileNumber,
                                Password = usertbl.Password,
                                UserId = usertbl.UserId,
                                IsAdmin = usertbl.IsAdmin == true ? true : false,
                                IsUserExpert = usertbl.IsUserExpert == true ? true : false,
                                IsClient = usertbl.IsClient ?? false,
                                //ImageUrl = usertbl.ImagePath,
                                ImagePath = usertbl.ImagePath,
                                IsApproved = usertbl.IsApproved ?? false,
                                IsBlocked = usertbl.IsBlocked ?? false,
                            };
                        }
                        else
                        {
                            return userobj;
                        }
                    }

                }
                catch (Exception ex)
                {
                    string exceptionmessage = ex.Message;
                    return userobj;
                }
            }
            return userobj;
        }

        public UserModel GetUserModelById(int userId)
        {
            UserModel userobj = null;

            if (userId > 0)
            {
                try
                {
                    using (var db = new KSMEntities())
                    {
                        // The number of guessing-forum posts is counted in SQL. Loading all posts of the user
                        // (Include) just to count them was slow for active posters on every login restore.
                        userobj = MapUserModel(UserWithForumCount(db, userId).FirstOrDefault());
                    }
                }
                catch (Exception ex)
                {
                    string exceptionmessage = ex.Message;
                    return userobj;
                }
            }

            return userobj;
        }

        public async Task<UserModel> GetUserModelByIdAsync(int userId)
        {
            UserModel userobj = null;

            if (userId > 0)
            {
                try
                {
                    using (var db = new KSMEntities())
                    {
                        userobj = MapUserModel(await UserWithForumCount(db, userId).FirstOrDefaultAsync());
                    }
                }
                catch (Exception ex)
                {
                    string exceptionmessage = ex.Message;
                    return userobj;
                }
            }

            return userobj;
        }

        private sealed class UserWithForumCountRow
        {
            public User User { get; set; }
            public int ForumPostCount { get; set; }
        }

        private static IQueryable<UserWithForumCountRow> UserWithForumCount(KSMEntities db, int userId)
        {
            return db.Users
                     .Where(o => o.UserId == userId
                             && o.IsBlocked == false
                             && o.IsApproved == true)
                     .Select(o => new UserWithForumCountRow { User = o, ForumPostCount = o.Fora.Count() });
        }

        private static UserModel MapUserModel(UserWithForumCountRow row)
        {
            if (row == null)
                return null;

            var usertbl = row.User;

            return new UserModel
            {
                UserName = usertbl.UserName,
                MobileNumber = usertbl.MobileNumber,
                Password = usertbl.Password,
                UserId = usertbl.UserId,
                IsAdmin = usertbl.IsAdmin == true ? true : false,
                IsUserExpert = usertbl.IsUserExpert == true ? true : false,
                CreatedDate = Convert.ToDateTime(usertbl.CreatedDate),
                DateOfBirth = usertbl.DOB.HasValue ? usertbl.DOB.Value.ToString("dd MMMM yyyy") : "Not Updated",
                TotalForumPosts = row.ForumPostCount,
                UpdatedDate = usertbl.UpdatedDate.HasValue ? usertbl.UpdatedDate.Value : DateTime.MinValue,
                IsClient = usertbl.IsClient ?? false,
                ImagePath = usertbl.ImagePath
            };
        }

        public List<UserModel> GetAllUsers()
        {
            var userlist = new List<UserModel>();

            using (var db = new KSMEntities())
            {
                var tableuserslist = db.Users.Where(x => x.IsActive == true).ToList();

                foreach (var item in tableuserslist)
                {
                    var user = new UserModel
                    {
                        UserId = item.UserId,
                        UserName = item.UserName,
                        MobileNumber = item.MobileNumber,
                        IsActive = Convert.ToBoolean(item.IsActive),
                        IsBlocked = Convert.ToBoolean(item.IsBlocked),
                        IsApproved = Convert.ToBoolean(item.IsApproved),
                        UpdatedDate = Convert.ToDateTime(item.UpdatedDate),
                        CreatedDate = Convert.ToDateTime(item.CreatedDate),
                        EmailId = item.EmailId,
                        Password = item.Password,
                        IsUserExpert = item.IsUserExpert ?? false,
                        IsClient = item.IsClient ?? false
                    };

                    userlist.Add(user);
                }
            }
            return userlist;
        }

        public string GetUserByUserid(int userId)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == userId).FirstOrDefault();
                return user.EmailId;
            }
        }

        public bool GetUserByMobileNumber(string mobileNumber)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.MobileNumber == mobileNumber.Trim()).FirstOrDefault();

                if (user != null)
                    return true;

                return false;
            }
        }

        public bool GetUserByUserName(string userName)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserName.ToUpper() == userName.Trim().ToUpper()).FirstOrDefault();

                if (user != null)
                    return true;

                return false;
            }
        }

        public string GetClientMarketListByUserid(int userId)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == userId).FirstOrDefault();
                return user.ImagePath;
            }
        }

        public Boolean DeleteUserImage(int userId)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == userId).FirstOrDefault();

                if (user != null)
                {
                    user.EmailId = string.Empty;
                    db.SaveChanges();
                    return true;
                }
                return false;
            }
        }

        public void DeleteChatHistory(int id, DateTime selectedDate)
        {
            using (var db = new KSMEntities())
            {
                Logger.LogInformation("DeleteChatHistory " + selectedDate.Year.ToString() + "__Month: " + selectedDate.Month.ToString() + "__Day: " + selectedDate.Day.ToString());

                var dateToDelete = selectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                Logger.LogInformation(dateToDelete);

                var queryDeleteExpertForum = $"delete from [BestForum] Where CreatedOnUtc < '{dateToDelete}'";
                var queryDeleteChattingForum = $"delete from [Forum] Where CreatedOnUtc < '{dateToDelete}'";
                var queryDeleteGuessingForum = $"delete from [ForumTwo] Where CreatedOnUtc < '{dateToDelete}'";

                db.Database.ExecuteSqlRaw(queryDeleteExpertForum);
                db.Database.ExecuteSqlRaw(queryDeleteChattingForum);
                db.Database.ExecuteSqlRaw(queryDeleteGuessingForum);

                ForumDataCache.Invalidate();
            }
        }

        public MenuResultDetailModel GetMenuResultDetailByMenuResultId(int id)
        {
            using (var db = new KSMEntities())
            {
                var item = db.MenuResultDetails
                             .Where(o => o.MenuId == id && o.CreatedDate > DateTime.Today)
                             .FirstOrDefault();
                if (item == null)
                {
                    return new MenuResultDetailModel();
                }
                var menuResultDetail = new MenuResultDetailModel()
                {
                    Id = item.Id,
                    MenuId = item.MenuId,
                    MenuName = item.ResultMenu.MenuName,
                    CreatedDate = item.CreatedDate,
                    OpenOne = item.OpenOne,
                    OpenTwo = item.OpenTwo,
                    CloseOne = item.CloseOne,
                    CloseTwo = item.CloseTwo
                };

                return menuResultDetail;
            }
        }

        public FreeGameMenuModel GetFreeGameMenuByMenuId(int id)
        {
            using (var db = new KSMEntities())
            {
                var item = db.FreeGameMenus
                             .Where(o => o.MenuId == id).OrderByDescending(o => o.CreatedDate)
                             .FirstOrDefault();
                if (item != null)
                {
                    var menuResultDetail = new FreeGameMenuModel()
                    {
                        Id = item.Id,
                        FreeGameMenuDate = item.CreatedDate ?? DateTime.Now,
                        MenuId = item.MenuId ?? 0,
                        Open = item.Open.Trim(),
                        Jodi = item.Jodi.Trim(),
                        Panna = item.Panna.Trim(),
                    };

                    return menuResultDetail;
                }

                return new FreeGameMenuModel();
            }
        }

        public List<ResultMenucls> GetResultMenuList()
        {
            List<ResultMenucls> resultMenulist = new List<ResultMenucls>();

            using (var db = new KSMEntities())
            {
                List<ResultMenu> resultMenuTbl = db.ResultMenus.Where(x => x.IsActive == true).ToList();

                foreach (var item in resultMenuTbl)
                {
                    var menucls = new ResultMenucls();
                    menucls.MenuId = item.MenuId;
                    menucls.MenuName = item.MenuName;
                    menucls.IsActive = Convert.ToBoolean(item.IsActive);
                    menucls.IsBlocked = Convert.ToBoolean(item.IsActive);
                    resultMenulist.Add(menucls);
                }
            }

            return resultMenulist;
        }

        public List<FreeGameMenuModel> GetFreeMenuGameList()
        {
            var list = new List<FreeGameMenuModel>();

            using (var db = new KSMEntities())
            {
                var freeMenuItems = db.FreeGameMenus.ToList();

                foreach (var item in freeMenuItems)
                {
                    var gameItem = new FreeGameMenuModel
                    {
                        MenuId = item.MenuId ?? 0,
                        Open = item.Open,
                        Jodi = item.Jodi,
                        Panna = item.Panna,
                        FreeGameMenuDate = item.CreatedDate ?? DateTime.Now
                    };

                    list.Add(gameItem);
                }
            }

            return list;
        }

        public void SaveFreeGameMenu(FreeGameMenuModel menuModel)
        {
            using (var db = new KSMEntities())
            {

                var gameMenu = db.FreeGameMenus
                             .Where(o => o.MenuId == menuModel.MenuId)
                             .FirstOrDefault();

                //Create new
                if (gameMenu == null)
                {
                    var item = new FreeGameMenu
                    {
                        Open = menuModel.Open.Trim(),
                        Jodi = menuModel.Jodi.Trim(),
                        Panna = menuModel.Panna.Trim(),
                        IsActive = true,
                        CreatedDate = menuModel.FreeGameMenuDate,
                        UpdatedDate = DateTime.Now,
                        MenuId = menuModel.MenuId
                    };

                    db.FreeGameMenus.Add(item);
                    db.SaveChanges();
                }
                else
                {
                    //Update existing
                    gameMenu.Open = menuModel.Open.Trim();
                    gameMenu.Jodi = menuModel.Jodi.Trim();
                    gameMenu.Panna = menuModel.Panna.Trim();
                    gameMenu.IsActive = true;
                    gameMenu.CreatedDate = menuModel.FreeGameMenuDate;
                    gameMenu.UpdatedDate = DateTime.Now;
                    gameMenu.MenuId = menuModel.MenuId;
                    db.SaveChanges();
                }
            }
        }

        public void SaveForumPost(ForumModel forumModel)
        {
            using (var db = new KSMEntities())
            {
                if (forumModel.ForumType == 3)
                {
                    var itemBestForum = new BestForum
                    {
                        UserId = forumModel.UserId,
                        Subject = forumModel.Subject.Trim(),
                        LatestComment = forumModel.LatestComment,
                        CreatedOnUtc = DateTime.Now,
                        GameId = forumModel.GameMarketId
                    };

                    db.BestForums.Add(itemBestForum);
                    db.SaveChanges();
                    return;
                }

                if (forumModel.ForumType == 2)
                {
                    var itemBestForum = new ForumTwo
                    {
                        UserId = forumModel.UserId,
                        Subject = forumModel.Subject.Trim(),
                        LatestComment = forumModel.LatestComment,
                        CreatedOnUtc = DateTime.Now,
                        GameId = forumModel.GameMarketId
                    };

                    db.ForumTwoes.Add(itemBestForum);
                    db.SaveChanges();
                    return;
                }

                if (forumModel.ForumType == 1)
                {
                    var item = new Forum
                    {
                        UserId = forumModel.UserId,
                        Subject = forumModel.Subject.Trim(),
                        LatestComment = forumModel.LatestComment,
                        CreatedOnUtc = DateTime.Now,
                        GameId = forumModel.GameMarketId
                    };

                    db.Fora.Add(item);
                    db.SaveChanges();
                    return;
                }

            }
        }

        public void LikeForumPost(ForumModel forumModel)
        {
            using (var db = new KSMEntities())
            {
                var forum = db.ForumTwoes.Where(o => o.Id == forumModel.ForumId).FirstOrDefault();

                if (forum != null)
                {
                    forum.LastPostId = forum.LastPostId ?? 0 + 1;
                    db.SaveChanges();
                }
            }
        }

        public void DeleteForumPost(ForumModel model)
        {
            using (var db = new KSMEntities())
            {
                if (model.ForumType == 0)
                {
                    //guessing forum
                    var forumPost = db.Fora.Where(o => o.Id == model.ForumId).FirstOrDefault();

                    //log the user post to log file before deleting
                    if (forumPost != null)
                    {
                        var jsonModel = new
                        {
                            forumPost.Id,
                            forumPost.UserId,
                            forumPost.Subject,
                            forumPost.CreatedOnUtc,
                            forumPost.LatestComment,
                            forumPost.GameId,
                            model.ForumType
                        };

                        forumPostsLogger.LogInformation(JsonSerializer.Serialize(jsonModel));
                    }

                    db.Fora.Remove(forumPost);
                    db.SaveChanges();
                }
                if (model.ForumType == 3)
                {
                    //expert forum
                    var forumPost = db.BestForums.Where(o => o.Id == model.ForumId).FirstOrDefault();

                    //log the user post to log file before deleting
                    if (forumPost != null)
                    {
                        var jsonModel = new
                        {
                            forumPost.Id,
                            forumPost.UserId,
                            forumPost.Subject,
                            forumPost.CreatedOnUtc,
                            forumPost.LatestComment,
                            forumPost.GameId,
                            model.ForumType
                        };

                        forumPostsLogger.LogInformation(JsonSerializer.Serialize(jsonModel));
                    }

                    db.BestForums.Remove(forumPost);
                    db.SaveChanges();
                }
                if (model.ForumType == 1)
                {
                    //chatting forum
                    var forumPost = db.ForumTwoes.Where(o => o.Id == model.ForumId).FirstOrDefault();

                    //log the user post to log file before deleting
                    if (forumPost != null)
                    {
                        var jsonModel = new
                        {
                            forumPost.Id,
                            forumPost.UserId,
                            forumPost.Subject,
                            forumPost.CreatedOnUtc,
                            forumPost.LatestComment,
                            forumPost.GameId,
                            model.ForumType
                        };

                        forumPostsLogger.LogInformation(JsonSerializer.Serialize(jsonModel));
                    }

                    db.ForumTwoes.Remove(forumPost);
                    db.SaveChanges();
                }
            }
        }

        //added by roja
        public void SaveForumPostTwo(ForumModel forumModel)
        {
            using (var db = new KSMEntities())
            {
                var item = new ForumTwo
                {
                    UserId = forumModel.UserId,
                    Subject = forumModel.Subject,
                    CreatedOnUtc = DateTime.Now
                };

                db.ForumTwoes.Add(item);
                db.SaveChanges();
            }
        }
        public void SaveForumComment(ForumModel forumModel)
        {
            using (var db = new KSMEntities())
            {
                var item = new ForumPost
                {
                    UserId = forumModel.FromUserId,
                    Text = forumModel.Subject,
                    ForumId = forumModel.ForumId,
                    CreatedOnUtc = DateTime.Now
                };

                db.ForumPosts.Add(item);
                db.SaveChanges();
            }
        }

        public int GetTotalForumPostsCount(int forumType)
        {
            return ForumDataCache.GetOrAddCount("count|" + forumType, () => CountForumPosts(forumType));
        }

        public Task<int> GetTotalForumPostsCountAsync(int forumType)
        {
            return ForumDataCache.GetOrAddCountAsync("count|" + forumType, () => CountForumPostsAsync(forumType));
        }

        private int CountForumPosts(int forumType)
        {
            using (var db = new KSMEntities())
            {
                if (forumType == 0)
                    return db.Fora.Count();
                if (forumType == 3)
                    return db.BestForums.Count();
                if (forumType == 1)
                    return db.ForumTwoes.Count();

                return 0;
            }
        }

        private async Task<int> CountForumPostsAsync(int forumType)
        {
            using (var db = new KSMEntities())
            {
                if (forumType == 0)
                    return await db.Fora.CountAsync();
                if (forumType == 3)
                    return await db.BestForums.CountAsync();
                if (forumType == 1)
                    return await db.ForumTwoes.CountAsync();

                return 0;
            }
        }

        public int GetTotalTrickZonePostsCount()
        {
            using (var db = new KSMEntities())
            {
                return db.ForumTwoes.Where(o => o.User.IsBlocked == false).Count();
            }
        }

        public int GetTotalBestForumPostsCount()
        {
            return ForumDataCache.GetOrAddCount("count|best", () =>
            {
                using (var db = new KSMEntities())
                {
                    return db.BestForums.Where(o => o.User.IsBlocked == false).Count();
                }
            });
        }

        public Task<int> GetTotalBestForumPostsCountAsync()
        {
            return ForumDataCache.GetOrAddCountAsync("count|best", async () =>
            {
                using (var db = new KSMEntities())
                {
                    return await db.BestForums.Where(o => o.User.IsBlocked == false).CountAsync();
                }
            });
        }

        public List<ForumModel> GetAllTrickZonePosts(int pageNo, string searchString)
        {
            //var countPerPage = 25;

            if (!string.IsNullOrEmpty(searchString))
                countPerPage = 1000;

            var pageNumber = (pageNo == 0) ? 1 : pageNo;
            var skipCount = (pageNo == 0) ? 0 : (pageNumber - 1) * countPerPage;

            var list = new List<ForumModel>();
            IQueryable<ForumTwo> forumPosts = null;

            using (var db = new KSMEntities())
            {

                if (!string.IsNullOrEmpty(searchString))
                {
                    forumPosts = db.ForumTwoes.Where(o => o.User.IsBlocked == false && o.User.UserName.Contains(searchString))
                                            .OrderByDescending(o => o.CreatedOnUtc)
                                            .AsQueryable();
                }
                else
                {
                    forumPosts = db.ForumTwoes.Where(o => o.User.IsBlocked == false)
                                        .OrderByDescending(o => o.CreatedOnUtc)
                                        .Skip(skipCount)
                                        .Take(countPerPage)
                                        .AsQueryable();
                }

                //var forumPosts = db.ForumTwoes.Where(o => o.User.IsBlocked == false)
                //                        .OrderByDescending(o => o.CreatedOnUtc)
                //                        .Skip(skipCount)
                //                        .Take(countPerPage)
                //                        .AsQueryable();

                foreach (var forum in forumPosts)
                {
                    var forumPostList = new List<ForumPostModel>();

                    var item = new ForumModel
                    {
                        UserId = forum.UserId,
                        UserName = forum.User.UserName,
                        ForumId = forum.Id,
                        Subject = forum.Subject,
                        CreatedDate = forum.CreatedOnUtc,
                        //UserImageUrl = GetUserImageUrl(forum.UserId)
                    };

                    foreach (var forumPostItem in forum.ForumTwoPosts)
                    {
                        var forumPost = new ForumPostModel
                        {
                            UserId = forumPostItem.UserId ?? 0,
                            CommentedByUserName = forumPostItem.User.UserName,
                            ForumId = forum.Id,
                            Text = forumPostItem.Text,
                            CreatedDate = forumPostItem.CreatedOnUtc ?? DateTime.Now
                        };

                        forumPostList.Add(forumPost);
                    }

                    item.ForumPosts = forumPostList;

                    list.Add(item);
                }
            }

            return list.ToList();
        }

        public List<ForumModel> GetAllForumPosts(int pageNo, string searchString, int userId, bool showoriginal = false, int selectedMarketId = 0)
        {
            if (!string.IsNullOrEmpty(searchString) || !ForumDataCache.IsCacheablePage(pageNo))
                return LoadForumPosts(pageNo, searchString, userId, showoriginal, selectedMarketId);

            return ForumDataCache.GetOrAdd("guess|" + pageNo + "|" + userId + "|" + showoriginal + "|" + selectedMarketId,
                () => LoadForumPosts(pageNo, searchString, userId, showoriginal, selectedMarketId));
        }

        public async Task<List<ForumModel>> GetAllForumPostsAsync(int pageNo, string searchString, int userId, bool showoriginal = false, int selectedMarketId = 0)
        {
            if (!string.IsNullOrEmpty(searchString) || !ForumDataCache.IsCacheablePage(pageNo))
                return await LoadForumPostsAsync(pageNo, searchString, userId, showoriginal, selectedMarketId);

            return await ForumDataCache.GetOrAddAsync("guess|" + pageNo + "|" + userId + "|" + showoriginal + "|" + selectedMarketId,
                () => LoadForumPostsAsync(pageNo, searchString, userId, showoriginal, selectedMarketId));
        }

        private List<ForumModel> LoadForumPosts(int pageNo, string searchString, int userId, bool showoriginal, int selectedMarketId)
        {
            using (var db = new KSMEntities())
            {
                var posts = BuildForumQuery(db, pageNo, searchString, userId, showoriginal, selectedMarketId).ToList();

                // One query for the market names of this page instead of one query per post.
                var marketIds = ForumMarketIds(posts);
                var marketNames = new Dictionary<int, string>();
                if (marketIds.Count > 0)
                {
                    foreach (var market in db.ResultMenus.Where(o => marketIds.Contains(o.MenuId)))
                    {
                        if (!marketNames.ContainsKey(market.MenuId))
                            marketNames[market.MenuId] = market.MenuName;
                    }
                }

                return MapForumPosts(posts, marketNames);
            }
        }

        private async Task<List<ForumModel>> LoadForumPostsAsync(int pageNo, string searchString, int userId, bool showoriginal, int selectedMarketId)
        {
            using (var db = new KSMEntities())
            {
                var posts = await BuildForumQuery(db, pageNo, searchString, userId, showoriginal, selectedMarketId).ToListAsync();

                var marketIds = ForumMarketIds(posts);
                var marketNames = new Dictionary<int, string>();
                if (marketIds.Count > 0)
                {
                    var markets = await db.ResultMenus.Where(o => marketIds.Contains(o.MenuId)).ToListAsync();
                    foreach (var market in markets)
                    {
                        if (!marketNames.ContainsKey(market.MenuId))
                            marketNames[market.MenuId] = market.MenuName;
                    }
                }

                return MapForumPosts(posts, marketNames);
            }
        }

        private static List<int> ForumMarketIds(List<Forum> posts)
        {
            return posts.Where(o => o.GameId.HasValue && o.GameId.Value != 0)
                        .Select(o => o.GameId.Value)
                        .Distinct()
                        .ToList();
        }

        private IQueryable<Forum> BuildForumQuery(KSMEntities db, int pageNo, string searchString, int userId, bool showoriginal, int selectedMarketId)
        {
            //var countPerPage = 25;

            if (!string.IsNullOrEmpty(searchString))
                countPerPage = 500;

            var pageNumber = (pageNo == 0) ? 1 : pageNo;
            var skipCount = (pageNo == 0) ? 0 : (pageNumber - 1) * countPerPage;

            IQueryable<Forum> forumPosts = null;

            {
                if (!string.IsNullOrEmpty(searchString))
                {
                    forumPosts = db.Fora.Where(o => o.User.IsBlocked == false && o.User.UserName.Contains(searchString))
                                            .OrderByDescending(o => o.CreatedOnUtc)
                                            //.Skip(skipCount)
                                            //.Take(countPerPage)
                                            .AsQueryable();
                }
                else
                {
                    if (userId > 0)
                    {
                        if (showoriginal == true)
                        {
                            forumPosts = db.Fora.Where(o => o.User.IsBlocked == false && o.UserId == userId && o.LatestComment == string.Empty)
                                        .OrderByDescending(o => o.CreatedOnUtc)
                                        .Skip(skipCount)
                                        .Take(countPerPage)
                                        .AsQueryable();
                        }
                        else
                        {
                            forumPosts = db.Fora.Where(o => o.User.IsBlocked == false && o.UserId == userId)
                                        .OrderByDescending(o => o.CreatedOnUtc)
                                        //.Skip(skipCount)
                                        //.Take(countPerPage)
                                        .AsQueryable();
                        }
                    }
                    else if (selectedMarketId > 0)
                    {
                        forumPosts = db.Fora.Where(o => o.User.IsBlocked == false && o.GameId == selectedMarketId && o.LatestComment == null)
                                            .OrderByDescending(o => o.CreatedOnUtc)
                                            .Skip(skipCount)
                                            .Take(countPerPage)
                                            .AsQueryable();
                    }
                    else
                    {
                        if (showoriginal == true)
                        {
                            forumPosts = db.Fora.Where(o => o.User.IsBlocked == false && o.LatestComment == null)
                                       .OrderByDescending(o => o.CreatedOnUtc)
                                       .Skip(skipCount)
                                       .Take(countPerPage)
                                       .AsQueryable();
                        }
                        else
                        {
                            forumPosts = db.Fora.Where(o => o.User.IsBlocked == false)
                                      .OrderByDescending(o => o.CreatedOnUtc)
                                      .Skip(skipCount)
                                      .Take(countPerPage)
                                      .AsQueryable();
                        }

                    }
                }

                return forumPosts;
            }
        }

        private static List<ForumModel> MapForumPosts(List<Forum> posts, Dictionary<int, string> marketNames)
        {
            var list = new List<ForumModel>();

            foreach (var forum in posts)
            {
                var forumPostList = new List<ForumPostModel>();

                var item = new ForumModel
                {
                    UserId = forum.UserId,
                    UserName = forum.User.UserName,
                    ForumId = forum.Id,
                    Subject = forum.Subject,
                    CreatedDate = forum.CreatedOnUtc,
                    //UserImageUrl = GetUserImageUrl(forum.UserId),
                    LatestComment = forum.LatestComment,
                    GameMarketId = forum.GameId ?? 0,
                    GameMarket = (forum.GameId.HasValue && marketNames.TryGetValue(forum.GameId.Value, out var marketName)) ? marketName : string.Empty
                };

                item.ForumPosts = forumPostList;
                list.Add(item);
            }

            return list;
        }

        public string GetMarketNameByMarketId(int? marketId)
        {
            var gameMarketId = marketId ?? 0;

            if (gameMarketId == 0)
                return string.Empty;

            using (var db = new KSMEntities())
            {
                var forumPost = db.ResultMenus.Where(o => o.MenuId == marketId).FirstOrDefault();
                if (forumPost != null)
                    return forumPost.MenuName;
            }

            return string.Empty;
        }

        public List<ForumModel> GetAllBestForumPosts(int pageNo, string searchString, int userId, bool showoriginal = false)
        {
            if (!string.IsNullOrEmpty(searchString) || !ForumDataCache.IsCacheablePage(pageNo))
                return LoadBestForumPosts(pageNo, searchString, userId, showoriginal);

            return ForumDataCache.GetOrAdd("best|" + pageNo + "|" + userId + "|" + showoriginal,
                () => LoadBestForumPosts(pageNo, searchString, userId, showoriginal));
        }

        public async Task<List<ForumModel>> GetAllBestForumPostsAsync(int pageNo, string searchString, int userId, bool showoriginal = false)
        {
            if (!string.IsNullOrEmpty(searchString) || !ForumDataCache.IsCacheablePage(pageNo))
                return await LoadBestForumPostsAsync(pageNo, searchString, userId, showoriginal);

            return await ForumDataCache.GetOrAddAsync("best|" + pageNo + "|" + userId + "|" + showoriginal,
                () => LoadBestForumPostsAsync(pageNo, searchString, userId, showoriginal));
        }

        private List<ForumModel> LoadBestForumPosts(int pageNo, string searchString, int userId, bool showoriginal)
        {
            using (var db = new KSMEntities())
            {
                return MapBestForumPosts(BuildBestForumQuery(db, pageNo, searchString, userId, showoriginal).ToList());
            }
        }

        private async Task<List<ForumModel>> LoadBestForumPostsAsync(int pageNo, string searchString, int userId, bool showoriginal)
        {
            using (var db = new KSMEntities())
            {
                return MapBestForumPosts(await BuildBestForumQuery(db, pageNo, searchString, userId, showoriginal).ToListAsync());
            }
        }

        private IQueryable<BestForum> BuildBestForumQuery(KSMEntities db, int pageNo, string searchString, int userId, bool showoriginal)
        {
            //var countPerPage = 25;

            //if (!string.IsNullOrEmpty(searchString))
            //    countPerPage = 500;

            var pageNumber = (pageNo == 0) ? 1 : pageNo;
            var skipCount = (pageNo == 0) ? 0 : (pageNumber - 1) * countPerPage;

            IQueryable<BestForum> forumPosts = null;

            {

                if (!string.IsNullOrEmpty(searchString))
                {
                    forumPosts = db.BestForums.Where(o => o.User.IsBlocked == false && o.User.UserName.Contains(searchString))
                                            .OrderByDescending(o => o.CreatedOnUtc)
                                            .Skip(skipCount)
                                            .Take(countPerPage)
                                            .AsQueryable();
                }
                else
                {
                    if (userId > 0)
                    {
                        if (showoriginal == true)
                        {
                            forumPosts = db.BestForums.Where(o => o.User.IsBlocked == false && o.UserId == userId && o.LatestComment == null)
                                       .OrderByDescending(o => o.CreatedOnUtc)
                                       .Skip(skipCount)
                                       .Take(countPerPage)
                                       .AsQueryable();
                        }
                        else
                        {
                            forumPosts = db.BestForums.Where(o => o.User.IsBlocked == false && o.UserId == userId)
                                       .OrderByDescending(o => o.CreatedOnUtc)
                                       .Skip(skipCount)
                                       .Take(countPerPage)
                                       .AsQueryable();
                        }
                    }
                    else
                    {
                        if (showoriginal == true)
                        {
                            forumPosts = db.BestForums.Where(o => o.User.IsBlocked == false && o.LatestComment == null)
                                      .OrderByDescending(o => o.CreatedOnUtc)
                                      .Skip(skipCount)
                                      .Take(countPerPage)
                                      .AsQueryable();
                        }
                        else
                        {
                            forumPosts = db.BestForums.Where(o => o.User.IsBlocked == false)
                                      .OrderByDescending(o => o.CreatedOnUtc)
                                      .Skip(skipCount)
                                      .Take(countPerPage)
                                      .AsQueryable();
                        }
                    }

                }

                return forumPosts;
            }
        }

        private static List<ForumModel> MapBestForumPosts(List<BestForum> posts)
        {
            var list = new List<ForumModel>();

            foreach (var forum in posts)
            {
                var forumPostList = new List<ForumPostModel>();

                var item = new ForumModel
                {
                    UserId = forum.UserId,
                    UserName = forum.User.UserName,
                    ForumId = forum.Id,
                    Subject = forum.Subject?.Trim(),
                    CreatedDate = forum.CreatedOnUtc ?? DateTime.MinValue,
                    //UserImageUrl = GetUserImageUrl(forum.UserId),
                    LatestComment = forum.LatestComment != null ? forum.LatestComment.Trim() : string.Empty
                };

                item.ForumPosts = forumPostList;

                list.Add(item);
            }

            return list;
        }

        public Forum GetForumPostByUserid(int forumId)
        {
            using (var db = new KSMEntities())
            {
                var forumPost = db.Fora.Where(o => o.Id == forumId).FirstOrDefault();
                return forumPost;
            }
        }

        public BestForum GetBestForumPostByUserid(int forumId)
        {
            using (var db = new KSMEntities())
            {
                var forumPost = db.BestForums.Where(o => o.Id == forumId).FirstOrDefault();
                return forumPost;
            }
        }

        public ForumTwo GetChattingForumPostByUserid(int forumId)
        {
            using (var db = new KSMEntities())
            {
                var forumPost = db.ForumTwoes.Where(o => o.Id == forumId).FirstOrDefault();
                return forumPost;
            }
        }

        public List<ForumModel> GetAllChattingForumPosts(int pageNo, string searchString, int userId, bool showoriginal = false)
        {
            if (!string.IsNullOrEmpty(searchString) || !ForumDataCache.IsCacheablePage(pageNo))
                return LoadChattingForumPosts(pageNo, searchString, userId, showoriginal);

            return ForumDataCache.GetOrAdd("chat|" + pageNo + "|" + userId + "|" + showoriginal,
                () => LoadChattingForumPosts(pageNo, searchString, userId, showoriginal));
        }

        public async Task<List<ForumModel>> GetAllChattingForumPostsAsync(int pageNo, string searchString, int userId, bool showoriginal = false)
        {
            if (!string.IsNullOrEmpty(searchString) || !ForumDataCache.IsCacheablePage(pageNo))
                return await LoadChattingForumPostsAsync(pageNo, searchString, userId, showoriginal);

            return await ForumDataCache.GetOrAddAsync("chat|" + pageNo + "|" + userId + "|" + showoriginal,
                () => LoadChattingForumPostsAsync(pageNo, searchString, userId, showoriginal));
        }

        private List<ForumModel> LoadChattingForumPosts(int pageNo, string searchString, int userId, bool showoriginal)
        {
            using (var db = new KSMEntities())
            {
                return MapChattingForumPosts(BuildChattingForumQuery(db, pageNo, searchString, userId, showoriginal).ToList());
            }
        }

        private async Task<List<ForumModel>> LoadChattingForumPostsAsync(int pageNo, string searchString, int userId, bool showoriginal)
        {
            using (var db = new KSMEntities())
            {
                return MapChattingForumPosts(await BuildChattingForumQuery(db, pageNo, searchString, userId, showoriginal).ToListAsync());
            }
        }

        private IQueryable<ForumTwo> BuildChattingForumQuery(KSMEntities db, int pageNo, string searchString, int userId, bool showoriginal)
        {
            //var countPerPage = 25;

            if (!string.IsNullOrEmpty(searchString))
                countPerPage = 500;

            var pageNumber = (pageNo == 0) ? 1 : pageNo;
            var skipCount = (pageNo == 0) ? 0 : (pageNumber - 1) * countPerPage;

            IQueryable<ForumTwo> forumPosts = null;

            {

                if (!string.IsNullOrEmpty(searchString))
                {
                    forumPosts = db.ForumTwoes.Where(o => o.User.IsBlocked == false && o.User.UserName.Contains(searchString))
                                            .OrderByDescending(o => o.CreatedOnUtc)
                                            .AsQueryable();
                }
                else
                {
                    if (userId > 0)
                    {

                        if (showoriginal == true)
                        {
                            forumPosts = db.ForumTwoes.Where(o => o.User.IsBlocked == false && o.UserId == userId && o.LatestComment == null)
                                      .OrderByDescending(o => o.CreatedOnUtc)
                                      .Skip(skipCount)
                                      .Take(countPerPage)
                                      .AsQueryable();
                        }
                        else
                        {
                            forumPosts = db.ForumTwoes.Where(o => o.User.IsBlocked == false && o.UserId == userId)
                                      .OrderByDescending(o => o.CreatedOnUtc)
                                      //.Skip(skipCount)
                                      //.Take(countPerPage)
                                      .AsQueryable();
                        }
                    }
                    else
                    {
                        if (showoriginal == true)
                        {
                            forumPosts = db.ForumTwoes.Where(o => o.User.IsBlocked == false && o.LatestComment == null)
                                        .OrderByDescending(o => o.CreatedOnUtc)
                                        .Skip(skipCount)
                                        .Take(countPerPage)
                                        .AsQueryable();
                        }
                        else
                        {
                            forumPosts = db.ForumTwoes.Where(o => o.User.IsBlocked == false)
                                        .OrderByDescending(o => o.CreatedOnUtc)
                                        .Skip(skipCount)
                                        .Take(countPerPage)
                                        .AsQueryable();
                        }
                    }
                }


                return forumPosts;
            }
        }

        private static List<ForumModel> MapChattingForumPosts(List<ForumTwo> posts)
        {
            var list = new List<ForumModel>();

            foreach (var forum in posts)
            {
                var forumPostList = new List<ForumPostModel>();

                var item = new ForumModel
                {
                    UserId = forum.UserId,
                    UserName = forum.User.UserName,
                    ForumId = forum.Id,
                    Subject = forum.Subject,
                    CreatedDate = forum.CreatedOnUtc,
                    LikeCount = forum.LastPostId ?? 0, //This is for only Forum Two ie chatting forum
                    //UserImageUrl = GetUserImageUrl(forum.UserId),
                    LatestComment = forum.LatestComment
                };

                item.ForumPosts = forumPostList;

                list.Add(item);
            }

            return list;
        }
        public Forum GetForumTwoPostByUserid(int forumId)
        {
            Forum forumTwo = new Forum();

            using (var db = new KSMEntities())
            {
                var forumTwoPost = db.ForumTwoes.Where(o => o.Id == forumId).FirstOrDefault();

                forumTwo.Id = forumTwoPost.Id;
                forumTwo.LastPostId = forumTwoPost.LastPostId;
                forumTwo.LastPostUserId = forumTwoPost.LastPostUserId;
                forumTwo.UserId = forumTwoPost.UserId;
                forumTwo.Subject = forumTwoPost.Subject;
                return forumTwo;
            }
        }

        public string GetUserNameByUserid(int userId)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == userId).FirstOrDefault();
                return user.UserName;
            }
        }

        public int SaveResultMenudetails(ResultMenuModel resultMenuModel)
        {
            var menuId = 0;

            //UpdateMenuResult();

            DateTime baseDate = DateTime.Today;

            var today = baseDate;
            int diff = (7 + (baseDate.DayOfWeek - DayOfWeek.Monday)) % 7;

            var thisWeekStart = baseDate.AddDays(-1 * diff).Date;
            var thisWeekEnd = thisWeekStart.AddDays(7).AddSeconds(-1);
            var dayOfWeek = baseDate.DayOfWeek.ToString();

            using (var db = new KSMEntities())
            {
                var item = db.MenuResultDetails.Where(o => o.Id == resultMenuModel.Id && o.CreatedDate > DateTime.Today).FirstOrDefault();

                if (item != null)
                {
                    item.OpenOne = resultMenuModel.OpenOne;
                    item.OpenTwo = resultMenuModel.OpenTwo;
                    item.CloseOne = resultMenuModel.CloseOne;
                    item.CloseTwo = resultMenuModel.CloseTwo;
                    item.UpdatedDate = DateTime.Now;
                    item.MenuId = resultMenuModel.MenuId;
                    db.SaveChanges();
                    menuId = item.Id;
                }
                else
                {
                    var newItem = new MenuResultDetail
                    {
                        OpenOne = resultMenuModel.OpenOne,
                        OpenTwo = resultMenuModel.OpenTwo,
                        CloseOne = resultMenuModel.CloseOne,
                        CloseTwo = resultMenuModel.CloseTwo,
                        CreatedDate = DateTime.Now,
                        UpdatedDate = DateTime.Now,
                        MenuId = resultMenuModel.MenuId,
                        WeekStartDate = thisWeekStart,
                        WeekEndDate = thisWeekEnd,
                        WeekDay = dayOfWeek,
                        //WeekNumber = GetWeekNumberOfMonth(baseDate),
                        WeekNumber = GetWeekNumber(baseDate)
                    };

                    db.MenuResultDetails.Add(newItem);
                    db.SaveChanges();

                    menuId = newItem.Id;
                }

                if (resultMenuModel.PostGameResultInForums == false)
                    CreateGameResultAsForumPost(resultMenuModel);

            }

            return menuId;
        }

        public void CreateGameResultAsForumPost(ResultMenuModel model)
        {
            using (var db = new KSMEntities())
            {
                //get game name
                var gameName = GetMarketName(model.MenuId);

                var postSubject = $"{gameName} Game Result";
                var finalPanna = $"{model.OpenOne}-{model.OpenTwo}{model.CloseOne}-{model.CloseTwo}";
                var format = $"Posted By: Admin </br></br> {postSubject} </br> {finalPanna}";

                //convert ResultMenuModel to ForumModel
                var forumModel = new ForumModel()
                {
                    UserId = 3,
                    Subject = format,
                    LastpostId = 1,
                    CreatedDate = DateTime.Now,
                    GameMarketId = model.MenuId,
                };

                //forumModel.ForumType = 1;
                //SaveForumPost(forumModel);

                for (int i = 1; i < 4; i++)
                {
                    forumModel.ForumType = i;
                    postSubject = $@"<p>!! ◉ !❈!✶! !✶!❈! ◉ !!</p><p> !※!LIVE RESULTS!※!</p><p>✺✧ {gameName} ✧ ✺</p><p>─ ─ ─ ─ ─ ─ ─<br/> {finalPanna} <br/>─ ─ ─ ─ ─ ─ ─</p><p> !!! ◉ !❈!✶!!!❈! ◉ !!!</p> ";

                    forumModel.Subject = postSubject;
                    SaveForumPost(forumModel);
                }
            }
        }

        public List<MenuResultDetailModel> GetMenuDetails()
        {
            List<MenuResultDetailModel> menuResultdetailsmodellist = new List<MenuResultDetailModel>();

            //using (var db = new KSMEntities())
            //{
            //    var resultMenuTbl = db.MenuResultDetails.Where(o => o.CreatedDate > DateTime.Today).AsQueryable();

            //    foreach (var item in resultMenuTbl)
            //    {
            //        var menucls = new MenuResultDetailModel();
            //        menucls.Id = item.Id;
            //        menucls.MenuId = item.MenuId;
            //        menucls.MenuName = item.ResultMenu.MenuName.Trim();
            //        menucls.CreatedDate = item.CreatedDate;
            //        menucls.OpenOne = item.OpenOne;
            //        menucls.OpenTwo = item.OpenTwo;
            //        menucls.CloseOne = item.CloseOne;
            //        menucls.CloseTwo = item.CloseTwo;

            //        menucls.FinalPanna = $"{item.OpenOne}-{item.OpenTwo}{item.CloseOne}-{item.CloseTwo}";

            //        menuResultdetailsmodellist.Add(menucls);
            //    }
            //    return menuResultdetailsmodellist;
            //}

            using (var db = new KSMEntities())
            {
                var gameList = from lst1 in db.ResultMenus
                               join lst2 in db.MenuResultDetails on lst1.MenuId equals lst2.MenuId into yG
                               from y1 in yG.OrderByDescending(f => f.UpdatedDate).Select(f => f).Take(1).DefaultIfEmpty()
                               where lst1.IsActive == true
                               //from y1 in yG.Where(f => f.CreatedDate > DateTime.Today).DefaultIfEmpty()
                               select new
                               {
                                   lst1.MenuId,
                                   lst1.MenuName,
                                   lst1.OpenTime,
                                   lst1.CloseTime,
                                   lst1.DisplayOrder,
                                   lst1.IsActive,

                                   y1.OpenOne,
                                   y1.OpenTwo,
                                   y1.CloseOne,
                                   y1.CloseTwo,
                                   y1.CreatedDate,
                                   y1.UpdatedDate
                               };

                //consider active markets
                var lstGames = gameList.ToList().OrderByDescending(x => x.UpdatedDate);

                foreach (var item in lstGames)
                {
                    var game = new MenuResultDetailModel();

                    game.Id = item.MenuId;
                    game.MenuId = item.MenuId;
                    game.MenuName = item.MenuName.Trim().ToUpper();
                    game.DisplayOrder = item.DisplayOrder ?? 30;
                    game.IsActive = item.IsActive ?? true;

                    game.OpenOne = item.OpenOne;
                    game.OpenTwo = item.OpenTwo;
                    game.CloseOne = item.CloseOne;
                    game.CloseTwo = item.CloseTwo;

                    game.CreatedDate = item.CreatedDate;
                    game.UpdatedDate = item.UpdatedDate;

                    var openTimeSpan = item.OpenTime ?? TimeSpan.FromSeconds(2);
                    var closeTimeSpan = item.CloseTime ?? TimeSpan.FromSeconds(2);

                    //game.OpenTime = DateTime.Today.Add(openTimeSpan).ToString("hh:mm tt");
                    //game.CloseTime = DateTime.Today.Add(closeTimeSpan).ToString("hh:mm tt");

                    var currentTimeSpan = System.DateTime.Today.TimeOfDay;

                    //game.CanPlayOpen = currentTimeSpan < openTimeSpan;
                    //game.CanPlayClose = currentTimeSpan < closeTimeSpan;

                    game.FinalPanna = $"{game.OpenOne}-{game.OpenTwo}{game.CloseOne}-{game.CloseTwo}";

                    menuResultdetailsmodellist.Add(game);
                }

                return menuResultdetailsmodellist;
            }
        }

        public List<ResultMenuModel> GetMarketList()
        {
            var resultMenuModelList = new List<ResultMenuModel>();

            using (var db = new KSMEntities())
            {
                var resultMenuList = db.ResultMenus.Where(o => o.IsActive == true && o.IsBlocked == false).ToList();

                foreach (var item in resultMenuList)
                {
                    var menuItem = new ResultMenuModel
                    {
                        Id = item.MenuId,
                        MenuId = item.MenuId,
                        MenuName = item.MenuName?.ToUpper(),
                        PanelDisplayName = item.PanelDisplayName?.ToUpper(),
                        DisplayOrder = item.DisplayOrder ?? 0,
                        MarketDays = item.MarketDays ?? 7
                    };

                    resultMenuModelList.Add(menuItem);
                }
            }

            return resultMenuModelList;
        }

        public bool BlockUser(int id)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == id).FirstOrDefault();

                if (user != null)
                {
                    user.IsBlocked = true;
                    db.SaveChanges();
                    return true;
                }
            }

            return false;
        }

        public bool UnBlockUser(int id)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == id).FirstOrDefault();

                if (user != null)
                {
                    user.IsBlocked = false;
                    db.SaveChanges();
                    return true;
                }
            }

            return false;
        }

        public bool ApproveUser(int id, bool isClient = false)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == id).FirstOrDefault();

                if (user != null)
                {
                    user.IsApproved = true;
                    user.IsClient = isClient;
                    db.SaveChanges();
                    return true;
                }
            }

            return false;
        }

        public bool DeleteUser(int id)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == id).FirstOrDefault();

                if (user != null)
                {
                    //delete user -- de activate user
                    user.IsActive = false;
                    //db.Users.Remove(user);
                    db.SaveChanges();
                    return true;
                }
            }

            return false;
        }

        public bool PromoteUserToExpertForum(int id)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == id).FirstOrDefault();

                if (user != null)
                {
                    user.IsUserExpert = true;
                    db.SaveChanges();
                    return true;
                }
            }
            return false;
        }

        public List<RecordMenuModel> GetRecordMenu(int menuId)
        {
            var KDB = new KSMEntities();
            List<RecordMenuModel> recordMenuModelList = new List<RecordMenuModel>();

            List<MenuResultDetail> menuresultlist = KDB.MenuResultDetails.Where(o => o.MenuId == menuId).OrderBy(o => o.UpdatedDate).ToList();

            foreach (var item in menuresultlist)
            {
                RecordMenuModel menuModel = new RecordMenuModel();
                menuModel.MenuId = item.MenuId;
                menuModel.OpenTwo = item.OpenTwo;
                menuModel.CloseOne = item.CloseOne;

                recordMenuModelList.Add(menuModel);
            }
            return recordMenuModelList;
        }

        public List<RecordMenuPanel_Result> GetRecordMenuPanel(int menuId)
        {
            List<RecordMenuModel> recordMenuModelList = new List<RecordMenuModel>();

            using (var db = new KSMEntities())
            {
                var data = db.RecordMenuPanel(menuId).ToList();
                return data;
            }

        }

        public List<GameChartPanel_Result> GetChartPanel(int gameId, int gameTypeId)
        {
            using (var db = new KSMEntities())
            {
                var data = db.GameChartPanel(gameId, gameTypeId).ToList();
                return data;
            }
        }

        //added by roja
        public string GetRecordMenuName(int menuId = 1)
        {
            var KDB = new KSMEntities();

            var game = KDB.ResultMenus.Where(o => o.MenuId == menuId).FirstOrDefault();

            if (game != null)
            {
                //if (resultmenuName.MenuId == 2)
                //{
                //    menuName = "Time Bazar Record";
                //}
                //if (resultmenuName.MenuId == 3)
                //{
                //    menuName = "Milan Day Record ";
                //}
                //if (resultmenuName.MenuId == 4)
                //{
                //    menuName = "Milan Night Record";
                //}
                //if (resultmenuName.MenuId == 5)
                //{
                //    menuName = "Rajdhani Day Record";
                //}
                //if (resultmenuName.MenuId == 6)
                //{
                //    menuName = "Rajdhani Night Record";
                //}
                //if (resultmenuName.MenuId == 7)
                //{
                //    menuName = "Kalyan Record";
                //}
                //if (resultmenuName.MenuId == 8)
                //{
                //    menuName = "Main Ratan Record";
                //}

                return game.MenuName + " Record";
            }

            return " Record";
        }

        public string GetMarketName(int menuId)
        {
            using (var context = new KSMEntities())
            {
                var game = context.ResultMenus.Where(o => o.MenuId == menuId).FirstOrDefault();
                if (game != null)
                    return game.MenuName;
            }

            return string.Empty;
        }

        public string GetUserImageUrl(int userId)
        {
            var physicalPath = "../../App_Data/UserImages";
            var image = $"{physicalPath}/UserImage_{userId}";

            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == userId).FirstOrDefault();
                return user.EmailId;
            }

        }

        public void UpdateUser(int userId, string imageUrl)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == userId).FirstOrDefault();

                user.EmailId = imageUrl;
                db.SaveChanges();
            }
        }

        public void UpdateUserPassword(int userId, string newPassword)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(o => o.UserId == userId).FirstOrDefault();
                user.Password = newPassword.Trim();
                user.UpdatedDate = System.DateTime.Now;
                user.OTP = "user password has been modified";

                db.SaveChanges();
            }
        }

        public int UpdateMenuResult()
        {
            var menuId = 0;

            using (var db = new KSMEntities())
            {
                var items = db.MenuResultDetails.ToList();

                foreach (var item in items)
                {
                    DateTime baseDate = item.CreatedDate ?? DateTime.Now;

                    int diff = (7 + (baseDate.DayOfWeek - DayOfWeek.Monday)) % 7;
                    var thisWeekStart = baseDate.AddDays(-1 * diff).Date;

                    //var thisWeekStart = baseDate.AddDays(-(int)baseDate.DayOfWeek);
                    var thisWeekEnd = thisWeekStart.AddDays(7).AddSeconds(-1);
                    var dayOfWeek = baseDate.DayOfWeek.ToString();

                    item.WeekStartDate = thisWeekStart;
                    item.WeekEndDate = thisWeekEnd;
                    // item.WeekNumber = GetWeekNumberOfMonth(baseDate);
                    item.WeekNumber = GetWeekNumber(baseDate);
                    item.WeekDay = dayOfWeek;
                    db.SaveChanges();
                }
            }

            return menuId;
        }

        private int GetWeekNumberOfMonth(DateTime date)
        {
            date = date.Date;
            DateTime firstMonthDay = new DateTime(date.Year, date.Month, 1);
            DateTime firstMonthMonday = firstMonthDay.AddDays((DayOfWeek.Monday + 7 - firstMonthDay.DayOfWeek) % 7);
            if (firstMonthMonday > date)
            {
                firstMonthDay = firstMonthDay.AddMonths(-1);
                firstMonthMonday = firstMonthDay.AddDays((DayOfWeek.Monday + 7 - firstMonthDay.DayOfWeek) % 7);
            }
            return (date - firstMonthMonday).Days / 7 + 1;
        }

        public int GetWeekNumber(DateTime date)
        {
            CultureInfo ciCurr = CultureInfo.CurrentCulture;
            int weekNum = ciCurr.Calendar.GetWeekOfYear(date, CalendarWeekRule.FirstDay, DayOfWeek.Monday);
            return weekNum;
        }

        public void SaveChartInfo(GameModel gameModel)
        {
            //DateTime baseDate = gameModel.GameDate;
            //DateTime baseDate = DateTime.Parse(gameModel.GameDate);
            DateTime baseDate = System.DateTime.MinValue;

            Logger.LogInformation("SaveChartInfo Method");

            //baseDate = Convert.ToDateTime(gameModel.GameDate);
            Logger.LogInformation(baseDate.ToString());

            try
            {
                baseDate = DateTime.ParseExact(gameModel.GameDate, "dd-MM-yyyy", null);
            }
            catch (FormatException ex)
            {
                Logger.LogError(ex, "Error parsing GameDate");
                baseDate = DateTime.ParseExact(gameModel.GameDate, "dd-MM-yyyy HH:mm:ss", null);
                Logger.LogInformation(baseDate.ToString());
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error parsing GameDate");
                throw;
            }

            //var today = baseDate;
            int diff = (7 + (baseDate.DayOfWeek - DayOfWeek.Monday)) % 7;

            var thisWeekStart = baseDate.AddDays(-1 * diff).Date;
            var thisWeekEnd = thisWeekStart.AddDays(7).AddSeconds(-1);
            var dayOfWeek = baseDate.DayOfWeek.ToString();
            var nextDay = baseDate.AddHours(1);

            using (var db = new KSMEntities())
            {
                ////var item = db.GameCharts.Where(o => o.GameId == gameModel.GameId
                ////                                    && o.ChartDate.Value >= baseDate && o.ChartDate.Value < nextDay
                ////                                   )
                ////                                    .AsQueryable();

                var item = db.GameCharts.Where(o => o.GameId == gameModel.GameId
                                                   && o.ChartDate.Value.Year == baseDate.Year
                                                   && o.ChartDate.Value.Month == baseDate.Month
                                                   && o.ChartDate.Value.Day == baseDate.Day)
                                                   .FirstOrDefault();

                if (item != null)
                {
                    //update the record
                    item.GameId = gameModel.GameId;
                    item.OpenPatty = gameModel.OpenPatty;
                    item.Jodi = gameModel.Jodi;
                    item.ClosePatty = gameModel.ClosePatty;
                    item.ChartDate = baseDate;
                    item.UpdatedDate = DateTime.Now;
                    db.SaveChanges();
                }
                else
                {
                    //create the record
                    var newItem = new GameChart
                    {
                        GameId = gameModel.GameId,
                        OpenPatty = gameModel.OpenPatty,
                        Jodi = gameModel.Jodi,
                        ClosePatty = gameModel.ClosePatty,
                        ChartDate = baseDate,
                        //ChartDate = gameModel.GameDate,
                        //DateTime.ParseExact(str, "dd.MM.yyyy", null);

                        CreatedDate = DateTime.Now,
                        WeekStartDate = thisWeekStart,
                        WeekEndDate = thisWeekEnd,
                        WeekDay = dayOfWeek,
                        //WeekNumber = GetWeekNumberOfMonth(baseDate),
                        WeekNumber = GetWeekNumber(baseDate)
                    };

                    Logger.LogInformation(newItem.ChartDate.ToString());
                    Logger.LogInformation(JsonSerializer.Serialize(newItem));

                    db.GameCharts.Add(newItem);
                    db.SaveChanges();
                }
            }
        }

        public void SaveDynamicChartData(GameModel gameModel)
        {
            //DateTime marketChartStartDate = System.DateTime.MinValue;

            Logger.LogInformation("SaveChartInfo Method");
            //Logger.Info(marketChartStartDate.ToString());

            string[] formats = { "dd-MM-yyyy", "dd-MM-yyyy HH:mm:ss" };

            DateTime.TryParseExact(gameModel.MarketChartStartDate, formats, CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out DateTime marketChartStartDate);

            try
            {
                //marketChartStartDate = DateTime.ParseExact(gameModel.GameDate, "dd-MM-yyyy", null);
            }
            catch (FormatException ex)
            {
                Logger.LogError(ex, "Error saving dynamic chart data");
                //marketChartStartDate = DateTime.ParseExact(gameModel.GameDate, "dd-MM-yyyy HH:mm:ss", null);
                Logger.LogInformation(marketChartStartDate.ToString());
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error saving dynamic chart data");
                throw;
            }

            using (var db = new KSMEntities())
            {
                var item = db.ResultMenus.Where(o => o.MenuId == gameModel.GameId).FirstOrDefault();

                if (item != null)
                {
                    //update the record
                    item.MarketDays = gameModel.MarketDays;
                    item.ChartStartDate = marketChartStartDate;
                    item.UpdatedDate = DateTime.Now;
                    db.SaveChanges();
                }
            }
        }

        public void CreateNewMarket(GameModel gameModel)
        {
            using (var db = new KSMEntities())
            {
                var item = db.ResultMenus.Where(o => o.MenuName.Trim().ToUpper() == gameModel.MarketName.Trim().ToUpper())
                             .FirstOrDefault();

                if (item == null)
                {
                    //Create new record
                    var newItem = new ResultMenu
                    {
                        MenuName = gameModel.MarketName.Trim(),
                        //PanelDisplayName = gameModel.PanelDisplayName?.Trim().ToUpper(),
                        PanelDisplayName = gameModel.MarketName.Trim().ToUpper() + " PANEL CHART",
                        IsActive = true,
                        IsBlocked = false,
                        CreatedDate = DateTime.Now
                    };

                    db.ResultMenus.Add(newItem);
                    db.SaveChanges();
                }
                else
                {
                    throw new Exception("Market is already Present.");
                }
            }
        }

        public void SaveSocialLinks(SocialLink model)
        {
            using (var db = new KSMEntities())
            {
                if (model.Name == "WhatsappLink")
                {
                    var item = db.Settings
                            .Where(o => o.Name == "WhatsappLink")
                            .FirstOrDefault();

                    if (item != null)
                    {
                        item.Value = model.WhatsappLink;
                        db.SaveChanges();
                    }
                    else
                        throw new Exception("Whatsapp Link Setting Not Found.");
                }
                if (model.Name == "TelegramLink")
                {
                    var item1 = db.Settings
                                  .Where(o => o.Name == "TelegramLink")
                                  .FirstOrDefault();

                    if (item1 != null)
                    {
                        item1.Value = model.TelegramLink;
                        db.SaveChanges();
                    }
                    else
                        throw new Exception("TelegramLink Setting Not Found.");
                }
                if (model.Name == "MobileNumber")
                {
                    var item2 = db.Settings
                                  .Where(o => o.Name == "MobileNumber")
                                  .FirstOrDefault();

                    if (item2 != null)
                    {
                        item2.Value = model.MobileNumber;
                        db.SaveChanges();
                    }
                    else
                    {
                        Setting setting = new Setting
                        {
                            Name = "MobileNumber",
                            Value = model.MobileNumber
                        };

                        db.Settings.Add(setting);
                        db.SaveChanges();
                    }
                }
            }
        }

        public Dictionary<string, string> GetSocialLinks()
        {
            var settings = new Dictionary<string, string>();

            using (var db = new KSMEntities())
            {
                var links = db.Settings
                        .Where(o => o.Name == "WhatsappLink" 
                                 || o.Name == "TelegramLink"
                                 || o.Name == "MobileNumber").ToList();

                foreach (var item in links)
                {
                    settings.Add(item.Name, item.Value);
                }
            }

            return settings;
        }

        public List<ForumModel> GetUserPosts(int userId, int forumTypeId)
        {
            var list = new List<ForumModel>();
            var forumList = new List<ForumModel>();
            IQueryable<Forum> forumPosts = null;

            using (var db = new KSMEntities())
            {
                if (forumTypeId == 1)
                {
                    forumPosts = db.Fora.Include("User").Where(o => o.UserId == userId)
                                  .OrderByDescending(o => o.CreatedOnUtc)
                                  .AsQueryable();

                    foreach (var forum in forumPosts)
                    {
                        var forumPostList = new List<ForumPostModel>();

                        var item = new ForumModel
                        {
                            UserId = forum.UserId,
                            UserName = forum.User.UserName,
                            ForumId = forum.Id,
                            Subject = forum.Subject,
                            CreatedDate = forum.CreatedOnUtc,
                            //UserImageUrl = GetUserImageUrl(forum.UserId)
                        };

                        //foreach (var forumPostItem in forum.ForumPosts)
                        //{
                        //    var forumPost = new ForumPostModel
                        //    {
                        //        UserId = forumPostItem.UserId,
                        //        CommentedByUserName = forumPostItem.UserId.ToString(),
                        //        ForumId = forum.ForumId,
                        //        Text = forumPostItem.Text,
                        //        //CreatedDate = forumPostItem.CreatedOnUtc ?? DateTime.Now
                        //    };

                        //    forumPostList.Add(forumPost);
                        //}

                        item.ForumPosts = forumPostList;

                        list.Add(item);
                    }
                }
                else if (forumTypeId == 2)
                {
                    forumList = db.BestForums.Include("User").Where(o => o.UserId == userId).ToList().Select(forum => new ForumModel()
                    {
                        UserId = userId,
                        Subject = forum.Subject,
                        UserName = forum.User.UserName,
                        CreatedDate = forum.CreatedOnUtc ?? DateTime.MinValue
                    }).ToList();
                }
                else
                {
                    forumList = db.ForumTwoes.Include("User").Where(o => o.UserId == userId).ToList().Select(forum => new ForumModel()
                    {
                        UserId = userId,
                        Subject = forum.Subject,
                        UserName = forum.User.UserName,
                        CreatedDate = forum.CreatedOnUtc
                    }).ToList();
                }

                return list.ToList();
            }
        }

        public int GetUserIdByName(string userName)
        {
            using (var db = new KSMEntities())
            {
                if (userName.Trim().Length > 0)
                {
                    var user = db.Users.Where(o => o.UserName.Contains(userName)).FirstOrDefault();
                    return user != null ? user.UserId : 0;
                }
                return 0;
            }
        }

        public async Task<int> GetUserIdByNameAsync(string userName)
        {
            using (var db = new KSMEntities())
            {
                if (userName.Trim().Length > 0)
                {
                    var user = await db.Users.Where(o => o.UserName.Contains(userName)).FirstOrDefaultAsync();
                    return user != null ? user.UserId : 0;
                }
                return 0;
            }
        }

        // Exact (trimmed) user name match, used to read the old plain login cookie. GetUserIdByNameAsync is a
        // substring search and would log a visitor in as some other user whose name merely contains the text.
        public async Task<int> GetUserIdByExactNameAsync(string userName)
        {
            var name = (userName ?? string.Empty).Trim();
            if (name.Length == 0)
                return 0;
            using (var db = new KSMEntities())
            {
                var userId = await db.Users.Where(o => o.UserName.Trim() == name)
                                           .Select(o => o.UserId)
                                           .FirstOrDefaultAsync();
                return userId;
            }
        }

        public void SaveReport(int searchingUserId, int searchedUserId)
        {
            using (var db = new KSMEntities())
            {
                if (searchedUserId == 0 || searchingUserId == 0)
                    return;

                var todaysDate = DateTime.Now.Date;
                var thisHour = DateTime.Now.Hour;

                var isExisting = db.Reports.Any(o => o.SearchedUserId == searchedUserId
                                               && o.SearchingUserId == searchingUserId
                                               && o.SearchedDateTime == todaysDate
                                               //&& o.SearchedDateTime.Value.Hour == thisHour
                                               );

                if (isExisting)
                    return;

                var report = new Report
                {
                    SearchedUserId = searchedUserId,
                    SearchingUserId = searchingUserId,
                    SearchedDateTime = DateTime.Now.Date
                };

                db.Reports.Add(report);
                db.SaveChanges();
            }
        }

        public List<ReportModel> GetReport(int type)
        {
            var reportList = new List<ReportModel>();


            using (var db = new KSMEntities())
            {
                if (type == 1)//All Time
                {
                    var reports = db.AllTimeReport().ToList();

                    foreach (var item in reports)
                    {
                        var model = new ReportModel
                        {
                            //Date = item.Date ?? DateTime.MinValue,
                            UserName = item.UserName,
                            Count = item.Count ?? 0
                        };
                        reportList.Add(model);
                    }
                    return reportList;
                }

                if (type == 2)//Today report
                {
                    var reports = db.TodayReport().ToList();

                    foreach (var item in reports)
                    {
                        var model = new ReportModel
                        {
                            Date = item.Date ?? DateTime.MinValue,
                            UserName = item.UserName,
                            Count = item.Count ?? 0
                        };
                        reportList.Add(model);
                    }
                    return reportList;
                }

                if (type == 3)//Yesterday
                {
                    var reports = db.YesterdayReport().ToList();
                    foreach (var item in reports)
                    {
                        var model = new ReportModel
                        {
                            Date = item.Date ?? DateTime.MinValue,
                            UserName = item.UserName,
                            Count = item.Count ?? 0
                        };

                        reportList.Add(model);
                    }
                    return reportList;
                }
            }

            return reportList;

        }

        public void RemoveCache(string urlToRemove)
        {
            // Replaces HttpResponse.RemoveOutputCacheItem: evicts the server-side output cache entry for the page.
            AppConfig.EvictOutputCache(Controllers.LegacyOutputCachePolicy.TagForUrl(urlToRemove));

            Logger.LogInformation("Cache Removed for url | " + urlToRemove + " | at | " + DateTime.Now.ToString());
        }

        public void RemoveDonutCache(string actionMethod)
        {
            // Replaces MvcDonutCaching OutputCacheManager.RemoveItems("Home", action).
            AppConfig.EvictOutputCache(Controllers.LegacyOutputCachePolicy.TagFor("Home", actionMethod));

            Logger.LogInformation("Donut Cache Removed for url | Home/" + actionMethod + " | at | " + DateTime.Now.ToString());
        }

        public void SaveClientMarketList(int userId, string selectedMarketList)
        {
            using (var db = new KSMEntities())
            {
                var user = db.Users.Where(x => x.UserId == userId).FirstOrDefault();

                if (user != null)
                {
                    user.ImagePath = selectedMarketList;
                }

                db.SaveChanges();
            }
        }

        public void DeleteMarket(int marketId)
        {
            using (var db = new KSMEntities())
            {
                var market = db.ResultMenus.Where(x => x.MenuId == marketId).FirstOrDefault();
                market.IsActive = false;
                db.SaveChanges();

                //db.ResultMenus.Remove(market);
            }
        }

        public bool SendOTP(string mobileNumber, int otp)
        {
            try
            {
                var apiResult = SendOTPWithAPI(mobileNumber, otp);
                return apiResult;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error in sending OTP");
                return false;
            }
        }

        public bool SendOTPWithAPI(string mobileNumber, int otp)
        {
            try
            {
                HttpClient client = new HttpClient();
                //client.BaseAddress = new Uri(URL);

                // Add an Accept header for JSON format.
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                var credentials = GetSmsCredentials();
                var gatewayUrl = AppConfig.Setting("OTPSMSUrl");
                if (!Uri.TryCreate(gatewayUrl, UriKind.Absolute, out var gatewayUri))
                    throw new InvalidOperationException("SMS gateway URL is not configured correctly.");

                var message = $"Your OTP for registration is {otp}. Valid for 1 hours.INTECH";
                var query = string.Join("&", new[]
                {
                    "userid=" + Uri.EscapeDataString(credentials.Username),
                    "password=" + Uri.EscapeDataString(credentials.Password),
                    "sender=SMSPPL",
                    "mobileno=" + Uri.EscapeDataString(mobileNumber),
                    "msg=" + Uri.EscapeDataString(message),
                    "peid=1701158036727349102",
                    "tpid=1407168007314988777"
                });
                gatewayUri = new UriBuilder(gatewayUri) { Query = query }.Uri;
                var requestUri = gatewayUri.ToString();

                //var content = BuildSMSOTPString(mobileNumber);
                //var request = client.PostAsync(baseAddress, content);

                //var request = client.GetAsync(baseAddress, content);
                //HttpResponseMessage response = request.Result;

                var response = client.GetAsync(requestUri).Result;
                string apiResponse = string.Empty;

                if (response.IsSuccessStatusCode)
                    apiResponse = response.Content.ReadAsStringAsync().Result;
                else
                    apiResponse = response.ReasonPhrase;

                using (var db = new KSMEntities())
                {
                    var otpRecord = db.OTPVerifications.Where(x => x.MobileNumber == mobileNumber.Trim())
                                      .OrderByDescending(x => x.CreatedDate)
                                      .FirstOrDefault();

                    //if (otpRecord != null)
                    //{
                    //    otpRecord.APIResponse = apiResponse;
                    //    otpRecord.OTP = otp.ToString();
                    //    otpRecord.SMSMessage = requestUri;
                    //    otpRecord.UpdatedDate = DateTime.Now;
                    //    db.SaveChanges();
                    //}
                    //else
                    //{

                    //create new record
                    OTPVerification record = new OTPVerification
                    {
                        MobileNumber = mobileNumber.Trim(),
                        APIResponse = apiResponse,
                        OTP = otp.ToString(),
                        SMSMessage = "OTP SMS request submitted",
                        CreatedDate = DateTime.Now
                    };

                    db.OTPVerifications.Add(record);
                    db.SaveChanges();

                    //}

                    Logger.LogInformation("Response from SMS api saved for mobilenumber " + mobileNumber);
                }

                client.Dispose();
                return true;
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error in sending OTP");

                return false;
            }

        }

        public HttpContent BuildSMSOTPString(string mobileNumber)
        {
            var credentials = GetSmsCredentials();

            var pairs = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("userid", credentials.Username),
                new KeyValuePair<string, string>("password", credentials.Password),
                new KeyValuePair<string, string>("sender", "SMSHYD"),
                new KeyValuePair<string, string>("mobileno", mobileNumber),
                new KeyValuePair<string, string>("msg", "Your OTP for Change of Name"),
                new KeyValuePair<string, string>("peid", "1201159107652078564"),
                new KeyValuePair<string, string>("tpid", "1507164145344065941"),
                //new KeyValuePair<string, string>("mobileno", mobileNumber),

            };

            var content = new FormUrlEncodedContent(pairs);
            return content;
        }

        public void OTPVerification(string mobileNumber, string message)
        {
            try
            {
                using (var db = new KSMEntities())
                {
                    var otpRecord = db.OTPVerifications.Where(x => x.MobileNumber == mobileNumber.Trim()).FirstOrDefault();

                    if (otpRecord != null)
                    {
                        otpRecord.StringColumn1 = message?.ToString();
                        otpRecord.UpdatedDate = DateTime.Now;
                        //otpRecord.IsOTPVerified = true;
                        db.SaveChanges();
                        Logger.LogInformation("OTP Verified for mobilenumber " + mobileNumber);
                    }

                }

            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Error in OTP Verification");
            }
        }
    }
}