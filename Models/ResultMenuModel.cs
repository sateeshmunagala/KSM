using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KSM.Presentation.Models
{
    public class ResultMenuModel
    {
        public int GameMarketId { get; set; }
        public int Id { get; set; }
        public string OpenOne { get; set; }
        public string OpenTwo { get; set; }
        public string CloseOne { get; set; }
        public string CloseTwo { get; set; }
        public int MenuId { get; set; }
        public string Operation { get; set; }
        public string MenuName { get; set; }        
        public string PanelDisplayName { get; set; }
        public int DisplayOrder { get; set; }
        public int MarketDays { get; set; }
        public int MarketChartStartDate { get; set; }
        public bool PostGameResultInForums { get; set; }

    }

    public class GameModel
    {
        public int GameId { get; set; }
        public string OpenPatty { get; set; }
        public string Jodi { get; set; }
        public string ClosePatty { get; set; }
        public string GameDate { get; set; }
        public string PanelDisplayName { get; set; }
        public string MarketName { get; set; }

        public int MarketDays { get; set; }

        public string MarketChartStartDate { get; set; }
    }

    public class Setting
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Value { get; set; }
    }

    public class SocialLink
    {
        public int Id { get; set; }

        public string Name { get; set; }
        public string WhatsappLink { get; set; }
        public string TelegramLink { get; set; }
        public string MobileNumber { get; set; }
    }
}