namespace Notepads.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Windows.Storage;
    using Windows.Storage.AccessCache;

    public static class MRUService
    {
        public static bool TryAdd(IStorageItem item)
        {
            try
            {
                Windows.Storage.AccessCache.StorageApplicationPermissions.MostRecentlyUsedList
                    .Add(item, string.Empty, RecentStorageItemVisibility.AppAndSystem);
                return true;
            }
            catch (Exception ex)
            {
                AnalyticsService.TrackEvent("MRUService_FailedToAddStorageItemToMRU", new Dictionary<string, string>()
                {
                    { "Exception", ex.ToString() }
                });
                return false;
            }
        }

        public static string GetEntriesSignature()
        {
            try
            {
                return string.Join("|", StorageApplicationPermissions.MostRecentlyUsedList.Entries.Select(entry => entry.Token));
            }
            catch (Exception ex)
            {
                LoggingService.LogError($"[{nameof(MRUService)}] Failed to read the most recently used list: {ex.Message}");
                return null;
            }
        }

        public static async Task<IList<IStorageItem>> GetMostRecentlyUsedListAsync(int top = 10)
        {
            IList<IStorageItem> items = new List<IStorageItem>();

            try
            {
                var mru = Windows.Storage.AccessCache.StorageApplicationPermissions.MostRecentlyUsedList;

                for (int i = 0; i < mru.Entries.Count; i++)
                {
                    if (i >= top) break;

                    try
                    {
                        items.Add(await mru.GetItemAsync(mru.Entries[i].Token, AccessCacheOptions.SuppressAccessTimeUpdate));
                    }
                    catch (Exception)
                    {
                        continue;
                    }
                }
            }
            catch (Exception ex)
            {
                AnalyticsService.TrackEvent("MRUService_FailedToGetMRU", new Dictionary<string, string>()
                {
                    { "Exception", ex.ToString() }
                });
            }

            return items;
        }

        public static void ClearAll()
        {
            try
            {
                Windows.Storage.AccessCache.StorageApplicationPermissions.MostRecentlyUsedList.Clear();
            }
            catch (Exception ex)
            {
                AnalyticsService.TrackEvent("MRUService_FailedToClearMRU", new Dictionary<string, string>()
                {
                    { "Exception", ex.ToString() }
                });
            }
        }
    }
}