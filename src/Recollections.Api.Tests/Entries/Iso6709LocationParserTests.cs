using Neptuo.Recollections.Entries;
using Xunit;

namespace Neptuo.Recollections.Tests.Entries;

public class Iso6709LocationParserTests
{
    [Theory]
    [InlineData("+41.8523-087.6130/", 41.8523, -87.613, null)]
    [InlineData("+41.8523-087.6130+180.000/", 41.8523, -87.613, 180.0)]
    [InlineData("-34.6037-058.3816/", -34.6037, -58.3816, null)]
    [InlineData("+31.5590+035.4732-430.000/", 31.559, 35.4732, -430.0)]
    public void TryParse_SignedComponents_ReturnsSignedValues(string value, double expectedLatitude, double expectedLongitude, double? expectedAltitude)
    {
        Assert.True(Iso6709LocationParser.TryParse(value, out var latitude, out var longitude, out var altitude));
        Assert.Equal(expectedLatitude, latitude, precision: 5);
        Assert.Equal(expectedLongitude, longitude, precision: 5);
        Assert.Equal(expectedAltitude, altitude);
    }
}
