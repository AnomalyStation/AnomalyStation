using Xunit;

namespace Anomaly.Analyzers.Tests;

public class TextKeysGeneratorTests
{
    [Fact]
    public void NamesThatWouldShareAFieldAreToldApartWhateverTheirOrder()
    {
        foreach (string[] names in new[] { new[] { "tesla-cannon", "tesla_cannon", "new" }, new[] { "new", "tesla_cannon", "tesla-cannon" } })
        {
            var fields = TextKeysGenerator.FieldNames(names);
            Assert.Equal("tesla_cannon", fields["tesla-cannon"]);
            Assert.Equal("tesla_cannon__2", fields["tesla_cannon"]);
            Assert.Equal("@new", fields["new"]);
        }
    }
}
