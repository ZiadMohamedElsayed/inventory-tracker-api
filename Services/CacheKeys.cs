using Microsoft.Extensions.Caching.Memory;

namespace InventoryTrackerApi.Services;

/// <summary>
/// Cache keys and version helpers shared by the controllers. List responses
/// include the collection version in their key, so bumping the version
/// invalidates every cached page at once.
/// </summary>
public static class CacheKeys
{
    public const string InventoryListVersion = "cache:inventory:list:version";
    public const string OrderListVersion = "cache:orders:list:version";

    public static string InventoryList(int page, int pageSize, int version) =>
        $"cache:inventory:list:{version}:page{page}:size{pageSize}";

    public static string InventoryItem(int id) => $"cache:inventory:item:{id}";

    public static string OrderList(int page, int pageSize, int version) =>
        $"cache:orders:list:{version}:page{page}:size{pageSize}";

    public static string Order(int id) => $"cache:orders:order:{id}";
}

public static class CacheExtensions
{
    public static int GetVersion(this IMemoryCache cache, string key) =>
        cache.GetOrCreate(key, _ => 0);

    public static void BumpVersion(this IMemoryCache cache, string key) =>
        cache.Set(key, cache.GetVersion(key) + 1);
}
