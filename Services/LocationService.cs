using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using Windows.Devices.Geolocation;
using ZmanimTray.Models;

namespace ZmanimTray.Services;

public sealed record PlaceResult(LocationInfo Location, string Detail)
{
    public string Title => Location.Name;
}

public static class LocationService
{
    static readonly HttpClient Http = CreateClient();

    static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("ZmanimTray/1.0 (Windows desktop zmanim app)");
        return c;
    }

    /// <summary>
    /// Gets a fix from Windows location services. Fills in a place name and elevation
    /// when online; falls back to the previous ones if the device has not moved far.
    /// </summary>
    public static async Task<LocationInfo> GetDeviceLocationAsync(LocationInfo? previous)
    {
        var access = await Geolocator.RequestAccessAsync();
        if (access != GeolocationAccessStatus.Allowed)
            throw new InvalidOperationException(Loc.T(
                "Location access is off. Turn on Location (and \"Let desktop apps access your location\") in Windows Settings › Privacy & security › Location, or choose a location in Settings."));

        var locator = new Geolocator { DesiredAccuracy = PositionAccuracy.Default };
        var pos = await locator.GetGeopositionAsync(TimeSpan.FromMinutes(5), TimeSpan.FromSeconds(20));
        var p = pos.Coordinate.Point.Position;

        var loc = new LocationInfo
        {
            Latitude = Math.Round(p.Latitude, 5),
            Longitude = Math.Round(p.Longitude, 5),
            TimeZoneId = "", // device location always uses the computer's time zone
        };

        bool moved = previous is null
            || DistanceKm(previous.Latitude, previous.Longitude, loc.Latitude, loc.Longitude) > 2
            || string.IsNullOrWhiteSpace(previous.Name);

        if (!moved)
        {
            loc.Name = previous!.Name;
            loc.Elevation = previous.Elevation;
            return loc;
        }

        loc.Name = await ReverseGeocodeAsync(loc.Latitude, loc.Longitude) ?? "";
        loc.Elevation = await GetElevationAsync(loc.Latitude, loc.Longitude)
                        ?? (p.Altitude is > -500 and < 9000 ? p.Altitude : 0);
        return loc;
    }

    public static async Task<List<PlaceResult>> SearchAsync(string query, CancellationToken ct = default)
    {
        var url = $"https://geocoding-api.open-meteo.com/v1/search?count=10&language={Loc.GeoLanguage}&format=json&name="
                  + Uri.EscapeDataString(query.Trim());
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(url, ct));
        var results = new List<PlaceResult>();
        if (!doc.RootElement.TryGetProperty("results", out var arr)) return results;

        foreach (var r in arr.EnumerateArray())
        {
            string Str(string prop) => r.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
            var name = Str("name");
            var admin = Str("admin1");
            var country = Str("country");
            var title = string.Join(", ", new[] { name, admin }.Where(x => x.Length > 0).Distinct());
            var loc = new LocationInfo
            {
                Name = title,
                Latitude = r.GetProperty("latitude").GetDouble(),
                Longitude = r.GetProperty("longitude").GetDouble(),
                Elevation = r.TryGetProperty("elevation", out var e) && e.ValueKind == JsonValueKind.Number ? e.GetDouble() : 0,
                TimeZoneId = Str("timezone"),
            };
            var detail = string.Join(" · ", new[]
            {
                country,
                $"{loc.Latitude.ToString("0.###", CultureInfo.InvariantCulture)}, {loc.Longitude.ToString("0.###", CultureInfo.InvariantCulture)}",
                loc.TimeZoneId,
            }.Where(x => x.Length > 0));
            results.Add(new PlaceResult(loc, detail));
        }
        return results;
    }

    static async Task<string?> ReverseGeocodeAsync(double lat, double lon)
    {
        try
        {
            var url = string.Create(CultureInfo.InvariantCulture,
                $"https://nominatim.openstreetmap.org/reverse?format=jsonv2&zoom=10&accept-language={Loc.GeoLanguage}&lat={lat}&lon={lon}");
            using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
            if (!doc.RootElement.TryGetProperty("address", out var a)) return null;
            string? Get(string k) => a.TryGetProperty(k, out var v) ? v.GetString() : null;
            var city = Get("city") ?? Get("town") ?? Get("village") ?? Get("hamlet") ?? Get("municipality") ?? Get("county");
            var state = Get("state") ?? Get("country");
            return string.Join(", ", new[] { city, state }.Where(x => !string.IsNullOrWhiteSpace(x)));
        }
        catch { return null; }
    }

    public static async Task<double?> GetElevationAsync(double lat, double lon)
    {
        try
        {
            var url = string.Create(CultureInfo.InvariantCulture,
                $"https://api.open-meteo.com/v1/elevation?latitude={lat}&longitude={lon}");
            using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
            var arr = doc.RootElement.GetProperty("elevation");
            return arr.GetArrayLength() > 0 ? Math.Max(0, arr[0].GetDouble()) : null;
        }
        catch { return null; }
    }

    static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        double dLat = (lat2 - lat1) * Math.PI / 180, dLon = (lon2 - lon1) * Math.PI / 180;
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(lat1 * Math.PI / 180) * Math.Cos(lat2 * Math.PI / 180) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * R * Math.Asin(Math.Sqrt(a));
    }
}
