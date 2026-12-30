using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace KSM.Presentation.Repository
{
    public partial class KSMEntities
    {
        private sealed record PoolSetting(string Source, string Result);

        private static PoolSetting _poolSetting = new PoolSetting(null, null);

        // The default pool holds 100 connections. During a burst of slow requests that is used up and every other
        // request fails with "timeout obtaining a connection from the pool", so use 200 unless the connection
        // string sets its own value. The result is remembered so it is built only when the string changes.
        private static string WithPoolDefaults(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                return connectionString;

            var current = _poolSetting;
            if (current.Source == connectionString)
                return current.Result;

            var result = connectionString;
            try
            {
                var builder = new SqlConnectionStringBuilder(connectionString);
                if (!builder.ShouldSerialize("Max Pool Size"))
                {
                    builder.MaxPoolSize = 200;
                    result = builder.ConnectionString;
                }
            }
            catch (ArgumentException)
            {
                result = connectionString;
            }

            _poolSetting = new PoolSetting(connectionString, result);
            return result;
        }

        // Saves that change a forum table or a user (for example blocking one) invalidate the shared forum data cache.
        private bool ChangesAffectForumData()
        {
            return ChangeTracker.Entries().Any(e =>
                e.State != EntityState.Unchanged && e.State != EntityState.Detached
                && (e.Entity is Forum || e.Entity is BestForum || e.Entity is ForumTwo
                    || e.Entity is ForumPost || e.Entity is ForumTwoPost || e.Entity is User));
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            var affectsForums = ChangesAffectForumData();
            var result = base.SaveChanges(acceptAllChangesOnSuccess);
            if (affectsForums)
                ForumDataCache.Invalidate();
            return result;
        }

        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            var affectsForums = ChangesAffectForumData();
            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            if (affectsForums)
                ForumDataCache.Invalidate();
            return result;
        }
    }
}
