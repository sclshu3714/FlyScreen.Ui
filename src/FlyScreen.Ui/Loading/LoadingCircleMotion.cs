namespace FlyScreen.Ui.Loading;

/// <summary>对标 HandyControl / WPF <c>LoadingCircle</c> 旋转与可见性（供 MAUI / Avalonia 定时器驱动）。</summary>
public static class LoadingCircleMotion
{
    public static double GetDotAngleDegrees(
        int index,
        double dotInterval,
        double dotOffSet,
        double dotSpeed,
        double elapsedSeconds,
        double dotDelayMilliseconds)
    {
        var subAngle = -dotInterval * index;
        if (dotSpeed <= 0) return subAngle;

        var local = elapsedSeconds - dotDelayMilliseconds * index / 1000d;
        if (local < 0) return subAngle;

        var t = local % dotSpeed;
        var angle = SampleAngle(t, dotSpeed, dotOffSet);
        return angle + subAngle;
    }

    public static bool GetDotVisible(
        bool needHidden,
        int index,
        double dotSpeed,
        double elapsedSeconds,
        double dotDelayMilliseconds)
    {
        if (!needHidden) return true;
        if (dotSpeed <= 0) return true;

        var local = elapsedSeconds - dotDelayMilliseconds * index / 1000d;
        if (local < 0) return false;

        const double hideTail = 0.4;
        var cycle = dotSpeed + hideTail;
        var phase = local % cycle;
        return phase < dotSpeed;
    }

    private static double SampleAngle(double t, double dotSpeed, double dotOffSet)
    {
        static double Frac(double speed, double fraction) => speed * fraction;

        var s = dotSpeed / 7;
        var seg = new (double end, double value, bool easeOut, bool easeIn)[]
        {
            (Frac(dotSpeed, 0.75 / 7), 180, true, false),
            (Frac(dotSpeed, 2.75 / 7), 180 + dotOffSet, false, false),
            (Frac(dotSpeed, 3.5 / 7), 360, false, true),
            (Frac(dotSpeed, 4.25 / 7), 540, true, false),
            (Frac(dotSpeed, 6.25 / 7), 540 + dotOffSet, false, false),
            (dotSpeed, 720, false, true)
        };

        var from = 0d;
        var prevEnd = 0d;
        foreach (var (end, value, easeOut, easeIn) in seg)
        {
            if (t <= end)
            {
                var span = end - prevEnd;
                var u = span > 0 ? (t - prevEnd) / span : 1;
                if (easeOut) u = LoadingEasing.PowerEaseOut(u);
                else if (easeIn) u = LoadingEasing.PowerEaseIn(u);
                return from + (value - from) * u;
            }

            from = value;
            prevEnd = end;
        }

        return 720;
    }
}