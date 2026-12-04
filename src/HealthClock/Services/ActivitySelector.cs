using HealthClock.Models;

namespace HealthClock.Services;

/// <summary>
/// 从活动清单中随机挑选若干条不重复的建议。
/// </summary>
public static class ActivitySelector
{
    /// <summary>
    /// 随机挑选指定数量的活动。
    /// </summary>
    /// <param name="activities">候选活动集合。</param>
    /// <param name="count">期望挑选的数量。</param>
    /// <returns>不重复的活动列表，数量不足时返回全部可用活动。</returns>
    public static IReadOnlyList<ActivityItem> Pick(IReadOnlyList<ActivityItem> activities, int count)
    {
        if (activities.Count == 0 || count <= 0)
        {
            return Array.Empty<ActivityItem>();
        }

        var pool = new List<ActivityItem>(activities);
        var result = new List<ActivityItem>(Math.Min(count, pool.Count));
        var targetCount = Math.Min(count, pool.Count);

        while (result.Count < targetCount)
        {
            var index = Random.Shared.Next(pool.Count);
            result.Add(pool[index]);
            pool.RemoveAt(index);
        }

        return result;
    }
}
