using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using KSM.Presentation.Models;
using Microsoft.Extensions.Caching.Memory;

namespace KSM.Presentation.Repository
{
    /// <summary>
    /// Short-lived shared cache for the forum lists and totals. The lists are the same for every visitor, so the
    /// page output cache (which only serves anonymous visitors) is complemented by this data cache for everyone.
    /// Concurrent misses for the same key share ONE database call. Any save that touches the forum tables or the
    /// users bumps a version number (see KSMEntities.SaveChanges), so new posts and deletes show up immediately.
    /// </summary>
    public static class ForumDataCache
    {
        public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(5);
        private static int _version;

        public static int Version => Volatile.Read(ref _version);

        public static void Invalidate() => Interlocked.Increment(ref _version);

        // Only normal browsing depth is cached, so a bot asking for thousands of different pages cannot fill the cache.
        public static bool IsCacheablePage(int pageNo) => pageNo >= 0 && pageNo <= 20;

        private static string FullKey(string key) => "forumdata:v" + Version + ":" + key;

        public static List<T> GetOrAdd<T>(string key, Func<List<T>> load)
        {
            var cache = AppConfig.Cache;
            if (cache == null)
                return load();

            var fullKey = FullKey(key);
            var lazy = cache.GetOrCreate(fullKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = Lifetime;
                return new Lazy<List<T>>(load, LazyThreadSafetyMode.ExecutionAndPublication);
            });

            try
            {
                return new List<T>(lazy.Value);
            }
            catch
            {
                cache.Remove(fullKey);
                throw;
            }
        }

        public static async Task<List<T>> GetOrAddAsync<T>(string key, Func<Task<List<T>>> load)
        {
            var cache = AppConfig.Cache;
            if (cache == null)
                return await load();

            var fullKey = FullKey(key);
            var shared = cache.GetOrCreate(fullKey, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = Lifetime;
                return new Lazy<Task<List<T>>>(load, LazyThreadSafetyMode.ExecutionAndPublication);
            });

            try
            {
                return new List<T>(await shared.Value);
            }
            catch
            {
                cache.Remove(fullKey);
                throw;
            }
        }

        public static int GetOrAddCount(string key, Func<int> load)
        {
            return GetOrAdd(key, () => new List<int> { load() })[0];
        }

        public static async Task<int> GetOrAddCountAsync(string key, Func<Task<int>> load)
        {
            return (await GetOrAddAsync(key, async () => new List<int> { await load() }))[0];
        }
    }
}
