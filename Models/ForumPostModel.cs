using System;
using System.Collections.Generic;
using System.Linq;

namespace KSM.Presentation.Models
{
    public class ForumPostModel
    {
        public int UserId { get; set; }

        public int FromUserId { get; set; }
        public int ForumId { get; set; }

        public string Text { get; set; }
        public string Subject { get; set; }
        public DateTime CreatedDate { get; set; }
        public string CommentedByUserName { get; set; }
    }
}