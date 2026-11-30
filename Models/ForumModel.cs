using KSM.Presentation.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace KSM.Presentation.Models
{
    public class ForumModel
    {
        public int UserId { get; set; }
        public int FromUserId { get; set; }
        public string UserName { get; set; }
        public string UserImageUrl { get; set; }
        [AllowHtml]
        public string Subject { get; set; }
        public int ForumId { get; set; }
        public int LastpostId { get; set; }
        public DateTime CreatedDate { get; set; }
        public List<ForumPostModel> ForumPosts { get; set; }
        public int ForumType { get; set; }
        public User User { get; set; }
        public ForumPost ForumPost { get; set; }

        public int GameMarketId { get; set; }
        public string GameMarket { get; set; }
        public string LatestComment { get; set; }
        public int IsLoggedInUserAnAdmin { get; set; }
        public int LikeCount { get; set; }

    }
}