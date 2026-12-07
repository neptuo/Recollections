using Neptuo.Recollections.Entries;
using Neptuo.Recollections.Tests.TestData.Images;
using Xunit;

namespace Neptuo.Recollections.Tests.Entries;

/// <summary>
/// Validates that ImagePropertyReader correctly parses EXIF GPS data and produces finite, in-range coordinates.
/// Uses synthetic fixture to avoid shipping personal data.
/// </summary>
[Collection(nameof(TestFixtureCollection))]
public class ImagePropertyReaderRegressionTests
{
    [Fact]
    public void SyntheticExifImage_CanBeReadWithFiniteCoordinates()
    {
        using var stream = File.OpenRead(GetSyntheticImagePath());
        using var reader = new ImagePropertyReader(stream);

        var latitude = reader.FindLatitude();
        var longitude = reader.FindLongitude();
        var altitude = reader.FindAltitude();

        Assert.NotNull(latitude);
        Assert.NotNull(longitude);
        Assert.NotNull(altitude);
        Assert.Equal(10.5d, latitude.Value, precision: 2);
        Assert.Equal(20.75d, longitude.Value, precision: 2);
        Assert.Equal(150.0d, altitude.Value, precision: 1);
        Assert.True(double.IsFinite(latitude.Value));
        Assert.True(double.IsFinite(longitude.Value));
        Assert.True(AltitudeBounds.IsValid(altitude));
    }

    [Fact]
    public void SyntheticExifImage_WithSouthAndWestReferences_ReturnsNegativeCoordinates()
    {
        var imagePath = Path.Combine(Path.GetTempPath(), $"synthetic-exif-gps-{Guid.NewGuid():N}.jpg");
        try
        {
            SyntheticExifImageGenerator.GenerateFixture(imagePath, latitude: -41.85228, longitude: -87.613);

            using var stream = File.OpenRead(imagePath);
            using var reader = new ImagePropertyReader(stream);

            var latitude = reader.FindLatitude();
            var longitude = reader.FindLongitude();
            Assert.NotNull(latitude);
            Assert.NotNull(longitude);
            Assert.Equal(-41.85228d, latitude.Value, precision: 5);
            Assert.Equal(-87.613d, longitude.Value, precision: 5);
        }
        finally
        {
            if (File.Exists(imagePath))
                File.Delete(imagePath);
        }
    }

    private static string GetSyntheticImagePath()
        => Path.Combine(AppContext.BaseDirectory, "TestData", "Images", "synthetic-exif-gps.jpg");
}
