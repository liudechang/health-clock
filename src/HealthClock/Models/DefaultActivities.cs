namespace HealthClock.Models;

/// <summary>
/// 首次启动时使用的默认休息活动清单。
/// </summary>
public static class DefaultActivities
{
    /// <summary>
    /// 创建一套默认活动，覆盖走动、护眼、补水与拉伸四类需求。
    /// </summary>
    /// <returns>可直接写入配置的活动集合。</returns>
    public static List<ActivityItem> Create()
    {
        return new List<ActivityItem>
        {
            new()
            {
                Name = "起身走动",
                Description = "站起来走动 2 分钟，活动下肢，促进血液循环。"
            },
            new()
            {
                Name = "远眺放松",
                Description = "看向 6 米以外的远处 20 秒，放松睫状肌，缓解视疲劳。"
            },
            new()
            {
                Name = "喝一口水",
                Description = "慢慢喝下约 200 毫升温水，补充水分。"
            },
            new()
            {
                Name = "肩颈拉伸",
                Description = "缓慢转动颈部与肩膀各 10 次，放松久坐紧张的肌肉。"
            },
            new()
            {
                Name = "手腕放松",
                Description = "手腕上下左右各拉伸 10 秒，缓解鼠标手。"
            },
            new()
            {
                Name = "深呼吸",
                Description = "做 5 次腹式深呼吸，吸气 4 秒、呼气 6 秒，放松神经。"
            }
        };
    }
}
