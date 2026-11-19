using System.Collections.Generic;
using System.Collections.ObjectModel;

using GsaGH.Parameters.Results;

using Moq;
using Xunit;

namespace GsaGHTests.Parameters.Results {
  public class Element1dResultSubsetTests {
    [Fact]
    public void GetMissingKeysTests() {
      var cache = CreateCache();
      var positions = new ReadOnlyCollection<double>(new[] { 0.0, 1.0 });

      var missingIds = cache.GetMissingKeysAndPositions(new[] { 2 }, positions);

      Assert.Equal(2, Assert.Single(missingIds));
    }

    [Fact]
    public void GetMissingKeysAndPositionsTests() {
      var cache = CreateCache();
      var positions = new ReadOnlyCollection<double>(new[] { 0.0, 1.0 });

      var missingIds = cache.GetMissingKeysAndPositions(new[] { 1 }, positions);

      Assert.Equal(1, Assert.Single(missingIds));
    }

    private static Dictionary<int, IList<IEntity1dQuantity<IDisplacement>>> CreateCache() {
      var quantity = new Mock<IEntity1dQuantity<IDisplacement>>();
      quantity.SetupGet(x => x.Results).Returns(new Dictionary<double, IDisplacement> {
        { 0.0, null },
      });
      return new Dictionary<int, IList<IEntity1dQuantity<IDisplacement>>> {
        { 1, new List<IEntity1dQuantity<IDisplacement>> { quantity.Object } },
      };
    }
  }
}
