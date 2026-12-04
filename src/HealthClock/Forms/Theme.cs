namespace HealthClock.Forms;

/// <summary>
/// 统一的配色与字体定义，保证各窗口视觉一致。
/// </summary>
internal static class Theme
{
    /// <summary>
    /// 界面统一使用的字体族。
    /// </summary>
    public const string FontFamilyName = "Microsoft YaHei UI";

    /// <summary>
    /// 主色，用于按钮与强调元素。
    /// </summary>
    public static readonly Color Accent = Color.FromArgb(47, 125, 98);

    /// <summary>
    /// 主色按下与悬停时的深色。
    /// </summary>
    public static readonly Color AccentDark = Color.FromArgb(36, 98, 77);

    /// <summary>
    /// 窗口背景色。
    /// </summary>
    public static readonly Color Background = Color.White;

    /// <summary>
    /// 次级控件背景色。
    /// </summary>
    public static readonly Color Surface = Color.FromArgb(243, 246, 244);

    /// <summary>
    /// 主要文字颜色。
    /// </summary>
    public static readonly Color TextPrimary = Color.FromArgb(31, 41, 55);

    /// <summary>
    /// 次要文字颜色。
    /// </summary>
    public static readonly Color TextSecondary = Color.FromArgb(107, 114, 128);

    /// <summary>
    /// 边框与分隔线颜色。
    /// </summary>
    public static readonly Color Border = Color.FromArgb(222, 228, 224);

    /// <summary>
    /// 标题字体。
    /// </summary>
    public static readonly Font TitleFont = new(FontFamilyName, 15F, FontStyle.Bold);

    /// <summary>
    /// 正文字体。
    /// </summary>
    public static readonly Font BodyFont = new(FontFamilyName, 10F);

    /// <summary>
    /// 辅助说明字体。
    /// </summary>
    public static readonly Font SmallFont = new(FontFamilyName, 9F);

    /// <summary>
    /// 休息倒计时字体。
    /// </summary>
    public static readonly Font CountdownFont = new(FontFamilyName, 34F, FontStyle.Bold);

    /// <summary>
    /// 主按钮字体。
    /// </summary>
    public static readonly Font PrimaryButtonFont = new(FontFamilyName, 10F, FontStyle.Bold);
}
