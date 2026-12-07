namespace FlyScreen.Ui.Loading;

/// <summary>对标 HandyControl / WPF <c>LoadingLine</c> 关键帧的水平位移（供 MAUI / Avalonia 定时器驱动）。</summary>
public static class LoadingLineMotion
{
    public const double MoveLength = 80;
    public const double UniformScale = 0.6;

    public readonly record struct Metrics(double Width, double SpeedDownLength, double SpeedUniformLength);

    public static Metrics ComputeMetrics(
        double actualWidth,
        double minWidth,
        int dotCount,
        double dotInterval,
        double dotDiameter)
    {
        var centerWidth = dotDiameter * dotCount + dotInterval * (dotCount - 1) + MoveLength;
        var width = actualWidth > 1 ? actualWidth : Math.Max(minWidth, centerWidth + MoveLength);
        var speedDownLength = (width - MoveLength) / 2;
        var speedUniformLength = centerWidth / 2;
        return new(width, speedDownLength, speedUniformLength);
    }

    /// <summary>圆点左边缘相对画布的 X（含 HC 负向错峰 margin）。</summary>
    public static double GetDotLeft(
        Metrics metrics,
        int index,
        double dotInterval,
        double dotDiameter,
        double dotSpeed,
        double elapsedSeconds,
        double dotDelayMilliseconds)
    {
        if (dotSpeed <= 0) return -(dotInterval + dotDiameter) * index;
        var baseOffset = -(dotInterval + dotDiameter) * index;
        var local = elapsedSeconds - dotDelayMilliseconds * index / 1000d;
        if (local < 0) return baseOffset;

        var t = local % dotSpeed;
        var t1 = dotSpeed * (1 - UniformScale) / 2;
        var t2 = dotSpeed * (1 + UniformScale) / 2;
        var x0 = baseOffset;
        var x1 = metrics.SpeedDownLength + baseOffset;
        var x2 = metrics.SpeedDownLength + metrics.SpeedUniformLength + baseOffset;
        var x3 = metrics.Width + baseOffset + metrics.SpeedUniformLength;

        if (t <= t1)
        {
            var u = t1 > 0 ? t / t1 : 1;
            return x0 + (x1 - x0) * LoadingEasing.PowerEaseOut(u);
        }

        if (t <= t2)
        {
            var u = t2 > t1 ? (t - t1) / (t2 - t1) : 1;
            return x1 + (x2 - x1) * u;
        }

        {
            var u = t2 < dotSpeed ? (t - t2) / (dotSpeed - t2) : 1;
            return x2 + (x3 - x2) * LoadingEasing.PowerEaseIn(u);
        }
    }
}

internal static class LoadingEasing
{
    public static double PowerEaseOut(double t)
    {
        t = Clamp01(t);
        var inv = 1 - t;
        return 1 - inv * inv;
    }

    public static double PowerEaseIn(double t)
    {
        t = Clamp01(t);
        return t * t;
    }

    private static double Clamp01(double t) => t < 0 ? 0 : t > 1 ? 1 : t;
}