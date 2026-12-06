using System.Text.Json;

namespace Ventema.Application.Common.Geo;

public static class GeoJsonHelper
{
    /// <summary>
    /// Validates a GeoJSON string and attempts to compute an approximate centroid (lat, lng)
    /// from the outer ring of a Polygon or Feature&lt;Polygon&gt; when no explicit pin is set.
    /// </summary>
    public static bool TryValidateAndGetCentroid(
        string? geoJson,
        out (double Latitude, double Longitude)? centroid)
    {
        centroid = null;
        if (string.IsNullOrWhiteSpace(geoJson))
        {
            return true;
        }

        try
        {
            using var doc = JsonDocument.Parse(geoJson);
            var root = doc.RootElement;

            var geometry = root;
            if (root.TryGetProperty("type", out var typeProp) &&
                string.Equals(typeProp.GetString(), "Feature", StringComparison.OrdinalIgnoreCase) &&
                root.TryGetProperty("geometry", out var innerGeom))
            {
                geometry = innerGeom;
            }

            if (!geometry.TryGetProperty("type", out var geomTypeProp))
            {
                return false;
            }

            var geomType = geomTypeProp.GetString();
            if (string.Equals(geomType, "Polygon", StringComparison.OrdinalIgnoreCase) &&
                geometry.TryGetProperty("coordinates", out var rings) &&
                rings.ValueKind == JsonValueKind.Array &&
                rings.GetArrayLength() > 0)
            {
                var outerRing = rings[0];
                if (outerRing.ValueKind == JsonValueKind.Array && outerRing.GetArrayLength() >= 3)
                {
                    double sumLat = 0;
                    double sumLng = 0;
                    int count = 0;

                    var totalPoints = outerRing.GetArrayLength();
                    // Exclude closing duplicate vertex if present
                    var limit = totalPoints > 3 ? totalPoints - 1 : totalPoints;

                    for (var i = 0; i < limit; i++)
                    {
                        var coord = outerRing[i];
                        if (coord.ValueKind == JsonValueKind.Array && coord.GetArrayLength() >= 2 &&
                            coord[0].TryGetDouble(out var lng) &&
                            coord[1].TryGetDouble(out var lat))
                        {
                            if (lat is < -90 or > 90 || lng is < -180 or > 180)
                            {
                                return false;
                            }

                            sumLng += lng;
                            sumLat += lat;
                            count++;
                        }
                    }

                    if (count >= 3)
                    {
                        centroid = (Math.Round(sumLat / count, 6), Math.Round(sumLng / count, 6));
                        return true;
                    }
                }
            }

            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
