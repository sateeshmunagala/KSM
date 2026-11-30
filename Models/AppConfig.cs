using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Hosting;

namespace KSM.Presentation.Models
{
    /// <summary>
    /// Static accessor replacing ConfigurationManager.AppSettings and HttpRuntime/HostingEnvironment usage.
    /// Initialized once in Program.cs.
    /// </summary>
    public static class AppConfig
    {
        public static IConfiguration Configuration { get; private set; }
        public static IMemoryCache Cache { get; private set; }
        public static IWebHostEnvironment Environment { get; private set; }

        public static void Initialize(IConfiguration configuration, IMemoryCache cache, IWebHostEnvironment environment)
        {
            Configuration = configuration;
            Cache = cache;
            Environment = environment;
        }

        public static string Setting(string key) => Configuration?["AppSettings:" + key];

        public static string EntitiesConnectionString
        {
            get
            {
                var cs = Configuration?.GetConnectionString("KSMEntities") ?? string.Empty;
                if (cs.TrimStart().StartsWith("metadata=", System.StringComparison.OrdinalIgnoreCase))
                    return cs;
                return "metadata=res://*/Repository.KSMEntities.csdl|res://*/Repository.KSMEntities.ssdl|res://*/Repository.KSMEntities.msl;provider=System.Data.SqlClient;provider connection string=\"" + cs + "\"";
            }
        }

        /// <summary>Maps "~/path" to a physical path under wwwroot (Linux safe).</summary>
        public static string MapPath(string virtualPath)
        {
            var relative = virtualPath.TrimStart('~', '/', '\\');
            return System.IO.Path.Combine(Environment.WebRootPath, relative);
        }
    }
}
