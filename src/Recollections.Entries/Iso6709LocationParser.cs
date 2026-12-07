using System.Globalization;
using System.Text.RegularExpressions;

namespace Neptuo.Recollections.Entries
{
    /// <summary>
    /// Parses decimal-degree ISO 6709 locations such as <c>+41.8523-087.6130+180.000/</c>.
    /// </summary>
    public static partial class Iso6709LocationParser
    {
        [GeneratedRegex(@"^([+-]\d+(?:\.\d+)?)([+-]\d+(?:\.\d+)?)([+-]\d+(?:\.\d+)?)?$", RegexOptions.CultureInvariant)]
        private static partial Regex LocationRegex();

        public static bool TryParse(string value, out double latitude, out double longitude, out double? altitude)
        {
            latitude = 0;
            longitude = 0;
            altitude = null;

            if (string.IsNullOrWhiteSpace(value))
                return false;

            var match = LocationRegex().Match(value.Trim().TrimEnd('/'));
            if (!match.Success)
                return false;

            if (!double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out latitude)
                || !double.TryParse(match.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out longitude))
            {
                return false;
            }

            if (match.Groups[3].Success && double.TryParse(match.Groups[3].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedAltitude))
                altitude = parsedAltitude;

            return true;
        }
    }
}
