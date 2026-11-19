using System.Collections.Generic;
using System.Collections.ObjectModel;

using Moq;
using Xunit;

namespace GsaGH.Parameters.Results {
  public class CacheUtilityTest {
    [Theory]
    [InlineData(true, 3, true)]
    [InlineData(true, -3, true)]
    [InlineData(true, 2, false)]
    [InlineData(false, -3, true)]
    public void GetMissingKeysTests(bool hasCachedKey, int newKeyId, bool newKeyIsMissing) {
      var cache = new Dictionary<int, IList<IDisplacement>>();
      if (hasCachedKey) {
        cache.Add(2, new List<IDisplacement>());
      }

      var missingIds = cache.GetMissingKeys(new[] { newKeyId });

      if (newKeyIsMissing) {
        Assert.Equal(newKeyId, Assert.Single(missingIds));
      } else {
        Assert.Empty(missingIds);
      }
    }

    [Theory]
    [InlineData(true, 3, true)]
    [InlineData(true, -3, true)]
    [InlineData(true, 2, false)]
    [InlineData(false, -3, true)]
    public void GetMissingKeysAndPositionsTests(bool hasCachedKey, int newKeyId, bool newKeyIsMissing) {
      var cache = new Dictionary<int, IList<IEntity1dQuantity<IDisplacement>>>();
      if (hasCachedKey) {
        var quantity = new Mock<IEntity1dQuantity<IDisplacement>>();
        quantity.SetupGet(x => x.Results).Returns(new Dictionary<double, IDisplacement> {
          { 0.0, null },
          { 1.0, null },
        });
        cache.Add(2, new List<IEntity1dQuantity<IDisplacement>> { quantity.Object });
      }

      var positions = new ReadOnlyCollection<double>(new[] { 0.0, 1.0 });
      var missingIds = cache.GetMissingKeysAndPositions(new[] { newKeyId }, positions);

      if (newKeyIsMissing) {
        Assert.Equal(newKeyId, Assert.Single(missingIds));
      } else {
        Assert.Empty(missingIds);
      }
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(-4, false)]
    public void GetSubsetIsValidWhenKeyIsValid(int newKey, bool newKeyIsValid) {
      var cache = new Dictionary<int, IList<IEntity1dQuantity<IDisplacement>>> {
        { 2, new List<IEntity1dQuantity<IDisplacement>>() },
        { 3, new List<IEntity1dQuantity<IDisplacement>>() },
        { 5, new List<IEntity1dQuantity<IDisplacement>>() },
      };

      var subset = cache.GetSubset(new[] { newKey });

      if (newKeyIsValid) {
        Assert.Same(cache[newKey], Assert.Single(subset).Value);
        Assert.True(subset.ContainsKey(newKey));
      } else {
        Assert.Empty(subset);
      }
    }
  }
}
