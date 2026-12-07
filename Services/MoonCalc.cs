namespace ZmanimTray.Services;

/// <summary>
/// The moon's height above the horizon, and when it rises and sets. A port of the moon formulas in
/// SunCalc by Vladimir Agafonkin (https://github.com/mourner/suncalc, BSD 2-Clause), which are based on
/// "Astronomy Answers" by Paul Schlyter. Accurate to a few minutes, which is enough to tell whether
/// the moon is up.
/// </summary>
public static class MoonCalc
{
    const double Rad = Math.PI / 180;
    const double J1970 = 2440588, J2000 = 2451545;
    const double Obliquity = Rad * 23.4397;
    // The moon's centre is at this height when its top edge touches the horizon (its radius, about 0.133°).
    const double HorizonOffset = 0.133 * Rad;

    static double ToDays(DateTimeOffset t) =>
        t.ToUnixTimeMilliseconds() / 86400000.0 - 0.5 + J1970 - J2000;

    /// <summary>Height of the moon's centre above the horizon, in radians, with refraction.</summary>
    public static double Altitude(DateTimeOffset time, double latitude, double longitude)
    {
        double d = ToDays(time);
        double lw = Rad * -longitude, phi = Rad * latitude;

        // Geocentric ecliptic coordinates of the moon.
        double L = Rad * (218.316 + 13.176396 * d);   // mean longitude
        double M = Rad * (134.963 + 13.064993 * d);   // mean anomaly
        double F = Rad * (93.272 + 13.229350 * d);    // mean distance
        double l = L + Rad * 6.289 * Math.Sin(M);     // longitude
        double b = Rad * 5.128 * Math.Sin(F);         // latitude

        double ra = Math.Atan2(Math.Sin(l) * Math.Cos(Obliquity) - Math.Tan(b) * Math.Sin(Obliquity), Math.Cos(l));
        double dec = Math.Asin(Math.Sin(b) * Math.Cos(Obliquity) + Math.Cos(b) * Math.Sin(Obliquity) * Math.Sin(l));

        double H = Rad * (280.16 + 360.9856235 * d) - lw - ra; // hour angle
        double h = Math.Asin(Math.Sin(phi) * Math.Sin(dec) + Math.Cos(phi) * Math.Cos(dec) * Math.Cos(H));
        return h + Refraction(h);
    }

    static double Refraction(double h)
    {
        if (h < 0) h = 0; // the formula only works for positive heights
        return 0.0002967 / Math.Tan(h + 0.00312536 / (h + 0.08901179));
    }

    /// <summary>True when any part of the moon is above the horizon.</summary>
    public static bool IsUp(DateTimeOffset time, double latitude, double longitude) =>
        Altitude(time, latitude, longitude) > -HorizonOffset;

    /// <summary>The last moonset before <paramref name="time"/>, looking back up to 26 hours.</summary>
    public static DateTimeOffset? LastSet(DateTimeOffset time, double latitude, double longitude) =>
        FindCrossing(time, -1, rising: false, latitude, longitude);

    /// <summary>The next moonrise after <paramref name="time"/>, looking ahead up to 26 hours.</summary>
    public static DateTimeOffset? NextRise(DateTimeOffset time, double latitude, double longitude) =>
        FindCrossing(time, +1, rising: true, latitude, longitude);

    // Steps 10 minutes at a time until the moon crosses the horizon in the wanted direction,
    // then narrows it down to the minute.
    static DateTimeOffset? FindCrossing(DateTimeOffset from, int direction, bool rising, double lat, double lon)
    {
        var step = TimeSpan.FromMinutes(10) * direction;
        var a = from;
        bool upA = IsUp(a, lat, lon);
        for (int i = 0; i < 26 * 6; i++)
        {
            var b = a + step;
            bool upB = IsUp(b, lat, lon);
            // Going forward a rise is down→up; going back a set is (earlier) up → (later) down.
            var (earlier, later, upEarlier, upLater) = direction > 0 ? (a, b, upA, upB) : (b, a, upB, upA);
            if (upEarlier != upLater && upLater == rising)
            {
                while (later - earlier > TimeSpan.FromMinutes(1))
                {
                    var mid = earlier + (later - earlier) / 2;
                    if (IsUp(mid, lat, lon) == upEarlier) earlier = mid; else later = mid;
                }
                return later;
            }
            a = b;
            upA = upB;
        }
        return null;
    }
}
