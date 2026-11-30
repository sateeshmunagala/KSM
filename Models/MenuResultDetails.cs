using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KSM.Presentation.Models
{
    public class MenuResultDetailModel
    {
        public int Id { get; set; }
        public string OpenOne { get; set; }
        public string OpenTwo { get; set; }
        public string CloseOne { get; set; }
        public string CloseTwo { get; set; }
        public Nullable<System.DateTime> CreatedDate { get; set; }
        public Nullable<System.DateTime> UpdatedDate { get; set; }
        public bool IsActive { get; set; }
        public bool IsBlocked { get; set; }
        public int MenuId { get; set; }
        public string MenuName { get; set; }
        public string FinalPanna { get; set; }
        public List<FreeGameMenuModel> FreeGameMenuList { get; set; }

        public int DisplayOrder { get; set; }
        
    }
}