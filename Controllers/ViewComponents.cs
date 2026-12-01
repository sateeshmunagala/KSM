using System.Collections.Generic;
using System.Linq;
using KSM.Presentation.Repository;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace KSM.Presentation.Controllers
{
    // Replaces Html.Action("HomePageResult", "Home") from MVC 5.
    public class HomePageResultViewComponent : ViewComponent
    {
        private readonly UserRepository _userService;

        public HomePageResultViewComponent(ILoggerFactory loggerFactory, IMemoryCache cache)
        {
            _userService = new UserRepository(loggerFactory.CreateLogger<UserRepository>(), loggerFactory, cache);
        }

        public IViewComponentResult Invoke()
        {
            var menulist = _userService.GetMenuDetails().Where(x => x.IsActive == true).ToList();

            return View("~/Views/Home/HomePageResultPartial.cshtml", menulist);
        }
    }

    // Replaces Html.RenderAction("MarketChartPartial" / "RecordMenuPartial", "Home") from MVC 5.
    // File names match the on-disk casing so the lookups also work on case-sensitive file systems.
    public class StaticChartViewComponent : ViewComponent
    {
        private static readonly Dictionary<int, (string Panel, string Jodi)> Charts = new Dictionary<int, (string, string)>
        {
            [1] = ("time-bazar-panel-chart", "time-bazar-jodi"),
            [3] = ("milan-day-panel-chart", "Milan-day-jodi"),
            [4] = ("Rajdhani-day-panel-chart", "Rajdhani-day-jodi"),
            [5] = ("kalyan-panel-chart", "kalyan-jodi"),
            [7] = ("milan-night-panel-chart", "Milan-night-jodi"),
            [8] = ("Rajdhani-night-panel-chart", "Rajdhani-night-jodi"),
            [10] = ("sridevi-day-panel-chart", "sridevi-day-jodi"),
            [12] = ("sridevi-night-panel-chart", "sridevi-night-jodi"),
            [15] = ("mainbazar-panel-chart", "main-bazar-jodi")
        };

        public IViewComponentResult Invoke(string folder, int id, bool isPanel)
        {
            // the "Static" folder only holds markets 1-8
            if (!Charts.TryGetValue(id, out var chart) || (folder == "Static" && id > 8))
                return Content(string.Empty);

            return View($"~/Views/{folder}/{(isPanel ? chart.Panel : chart.Jodi)}.cshtml");
        }
    }
}
