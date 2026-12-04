namespace HealthClock.Models;

/// <summary>
/// 一条休息活动建议，例如走动、远眺或喝水。
/// </summary>
public sealed class ActivityItem
{
    /// <summary>
    /// 活动名称，显示在提醒卡片标题位置。
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 活动说明，指导用户具体怎么做。
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// 是否参与随机轮换。
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// 创建当前活动的深拷贝。
    /// </summary>
    /// <returns>与当前实例内容一致的新实例。</returns>
    public ActivityItem Clone()
    {
        return new ActivityItem
        {
            Name = Name,
            Description = Description,
            Enabled = Enabled
        };
    }
}
