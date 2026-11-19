using System.Collections.Generic;

using GsaGH.Parameters.Results;

using Xunit;

namespace GsaGHTests.Parameters.Results {
  public class NodeResultsCacheTests {
    [Fact]
    public void GetMissingKeysEmptyTest() {
      var cache = new Dictionary<int, IList<IDisplacement>>();

      var missingIds = cache.GetMissingKeys(new[] { 442 });

      Assert.Equal(442, Assert.Single(missingIds));
    }

    [Fact]
    public void GetMissingKeysUpdateTest() {
      var cache = new Dictionary<int, IList<IDisplacement>> {
        { 442, new List<IDisplacement>() },
      };

      var missingIds = cache.GetMissingKeys(new[] { 442, 444 });

      Assert.Equal(444, Assert.Single(missingIds));
    }
  }
}
