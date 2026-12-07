using System.Collections.Generic;

using GsaGH.Parameters.Results;
using GsaGHTests.Parameters.Results;

namespace GsaGHTests.Components.Results {
  public class NodeResultTestFixture {
    private readonly Dictionary<string, GsaResult> _results = new Dictionary<string, GsaResult>();

    public GsaResult Analysis(string file, int caseId) {
      string key = $"A:{file}:{caseId}";
      if (!_results.TryGetValue(key, out GsaResult result)) {
        result = (GsaResult)GsaResultTests.AnalysisCaseResult(file, caseId);
        _results.Add(key, result);
      }
      return result;
    }

    public GsaResult Combination(string file, int caseId, IEnumerable<int> permutations = null) {
      string key = $"C:{file}:{caseId}:{(permutations == null ? "default" : string.Join(",", permutations))}";
      if (!_results.TryGetValue(key, out GsaResult result)) {
        result = (GsaResult)GsaResultTests.CombinationCaseResult(file, caseId, permutations);
        _results.Add(key, result);
      }
      return result;
    }
  }
}
