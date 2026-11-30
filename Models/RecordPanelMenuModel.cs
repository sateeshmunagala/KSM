using KSM.Presentation.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace KSM.Presentation.Models
{
    public class RecordPanelMenuModel
    {
        public int? WeekNumber { get; set; }

        public List<RecordMenuPanel_Result> RecordPanel { get; set; }

        public List<GameChartPanel_Result> ChartPanel { get; set; }

        public RecordMenuPanel_Result WeekDayModel { get; set; }

        public bool ShowInRed { get; set; }
    }
}