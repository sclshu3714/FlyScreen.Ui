namespace FlyScreen.Ui.Loading;

/// <summary>加载指示样式（对标 HandyControl LoadingLine / LoadingCircle 演示变体）。</summary>
public enum LoadingIndicatorKind
{
    /// <summary>直线圆点（默认直径）。</summary>
    Line = 0,

    /// <summary>直线圆点加大（DotDiameter=10）。</summary>
    LineLarge = 1,

    /// <summary>环形圆点。</summary>
    Circle = 2,

    /// <summary>环形圆点浅色（用于强调色底块上，对标 LoadingCircleLight）。</summary>
    CircleLight = 3
}
