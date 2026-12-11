using System.Globalization;

namespace FlyScreen.Ui.Appearance;

/// <summary>跨平台 HSV ↔ RGB 与十六进制解析（控件库 ColorPicker 共用）。</summary>
public static class ColorMath
{
    public static void RgbToHsv(byte r, byte g, byte b, out double h, out double s, out double v)
    {
        var rf = r / 255d;
        var gf = g / 255d;
        var bf = b / 255d;
        var max = Math.Max(rf, Math.Max(gf, bf));
        var min = Math.Min(rf, Math.Min(gf, bf));
        var delta = max - min;

        v = max;
        s = max <= 0 ? 0 : delta / max;

        if (delta <= 0)
        {
            h = 0;
            return;
        }

        if (Math.Abs(max - rf) < double.Epsilon)
            h = 60d * (((gf - bf) / delta) % 6d);
        else if (Math.Abs(max - gf) < double.Epsilon)
            h = 60d * (((bf - rf) / delta) + 2d);
        else
            h = 60d * (((rf - gf) / delta) + 4d);

        if (h < 0)
            h += 360d;
    }

    public static void HsvToRgb(double h, double s, double v, out byte r, out byte g, out byte b)
    {
        h = ((h % 360d) + 360d) % 360d;
        s = Math.Clamp(s, 0, 1);
        v = Math.Clamp(v, 0, 1);

        var c = v * s;
        var x = c * (1 - Math.Abs((h / 60d) % 2d - 1));
        var m = v - c;

        double rf, gf, bf;
        if (h < 60) { rf = c; gf = x; bf = 0; }
        else if (h < 120) { rf = x; gf = c; bf = 0; }
        else if (h < 180) { rf = 0; gf = c; bf = x; }
        else if (h < 240) { rf = 0; gf = x; bf = c; }
        else if (h < 300) { rf = x; gf = 0; bf = c; }
        else { rf = c; gf = 0; bf = x; }

        r = (byte)Math.Round((rf + m) * 255d);
        g = (byte)Math.Round((gf + m) * 255d);
        b = (byte)Math.Round((bf + m) * 255d);
    }

    public static string ToHex(byte a, byte r, byte g, byte b, bool includeAlpha) =>
        includeAlpha && a != 255
            ? string.Create(CultureInfo.InvariantCulture, $"#{a:X2}{r:X2}{g:X2}{b:X2}")
            : string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}");

    public static bool TryParseHex(string? text, out byte a, out byte r, out byte g, out byte b)
    {
        a = 255;
        r = g = b = 0;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var s = text.Trim();
        if (s.StartsWith('#'))
            s = s[1..];
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            s = s[2..];

        if (s.Length is not (3 or 4 or 6 or 8))
            return false;

        try
        {
            if (s.Length is 3 or 4)
            {
                // #RGB / #ARGB → duplicate nibbles
                if (s.Length == 4)
                {
                    a = ExpandNibble(s[0]);
                    r = ExpandNibble(s[1]);
                    g = ExpandNibble(s[2]);
                    b = ExpandNibble(s[3]);
                }
                else
                {
                    r = ExpandNibble(s[0]);
                    g = ExpandNibble(s[1]);
                    b = ExpandNibble(s[2]);
                }
                return true;
            }

            if (s.Length == 8)
            {
                a = byte.Parse(s[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                r = byte.Parse(s[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                g = byte.Parse(s[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                b = byte.Parse(s[6..8], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return true;
            }

            r = byte.Parse(s[..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            g = byte.Parse(s[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            b = byte.Parse(s[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static byte ExpandNibble(char c)
    {
        var n = byte.Parse(c.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return (byte)((n << 4) | n);
    }

    /// <summary>常用预设色（不含主题动态色）。</summary>
    public static readonly (string Name, string Hex)[] CommonPresets =
    [
        ("White", "#FFFFFF"),
        ("Black", "#000000"),
        ("Gray", "#6B7280"),
        ("Red", "#EF4444"),
        ("Orange", "#F97316"),
        ("Amber", "#F59E0B"),
        ("Green", "#22C55E"),
        ("Teal", "#14B8A6"),
        ("Blue", "#2563EB"),
        ("Indigo", "#6366F1"),
        ("Purple", "#A855F7"),
        ("Pink", "#EC4899")
    ];
}
