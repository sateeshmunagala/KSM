using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KSM.Presentation.Models
{
    public class UserModel
    {
        public int UserId { get; set; }
        public Boolean IsAdmin { get; set; }
        public Boolean IsUserExpert { get; set; }
        public string UserName { get; set; }
        public string MobileNumber { get; set; }
        public string EmailId { get; set; }
        public bool IsActive { get; set; }
        public bool IsBlocked { get; set; }
        public bool IsApproved { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime UpdatedDate { get; set; }
        public string Password { get; set; }
        public string ReTypePassword { get; set; }
        public string ImageUrl { get; set; }
        public string Gender { get; set; }
        public string City { get; set; }
        public string DateOfBirth { get; set; }
        public int TotalForumPosts { get; set; }
        public int TotalExpertForumPosts { get; set; }

        public bool IsClient { get; set; }

        public string ImagePath { get; set; }
        public string OTP { get; set; }

        public bool IsOTPVerified { get; set; }

    }
}