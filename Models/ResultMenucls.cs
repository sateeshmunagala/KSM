using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KSM.Presentation.Models
{
    public class ResultMenucls
    {
        public int MenuId { get; set; }
        public string MenuName { get; set; }
        public bool IsActive { get; set; }
        public bool IsBlocked { get; set; }
        public string PanelDisplayName { get; set; }
        public string DisplayOrder { get; set; }
        public int MarketDays { get; set; }

        public bool IsSelected { get; set; }
    }
}