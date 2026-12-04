using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

using Double6 = GsaAPI.Double6;

using GsaGH.Helpers;
using GsaGH.Helpers.GsaApi;
using GsaGH.Parameters.Results;

using GsaGHTests.Helper;


using OasysUnits;
using OasysUnits.Units;

using Xunit;

namespace GsaGHTests.Parameters.Results {
  [Collection("GrasshopperFixture collection")]
  public class Entity2dDisplacementEnvelopeTests {
    [Theory]
    [InlineData(EnvelopeMethod.Minimum, -5, -6)]
    [InlineData(EnvelopeMethod.Maximum, 7, 4)]
    [InlineData(EnvelopeMethod.Absolute, 7, 6)]
    [InlineData(EnvelopeMethod.SignedAbsolute, 7, -6)]
    public void InMemoryDisplacementPermutations(EnvelopeMethod envelope, double first, double second) {
      var subset = new Dictionary<int, IList<IMeshQuantity<IDisplacement>>> {
        [11] = new List<IMeshQuantity<IDisplacement>> {
          Displacements(-5, 4), Displacements(2, 9), Displacements(7, -6)
        },
        [23] = new List<IMeshQuantity<IDisplacement>> {
          Displacements(4, -5), Displacements(9, 2), Displacements(-6, 7)
        },
      };
      Func<IDisplacement, IQuantity> selector = x => x.X.ToUnit(LengthUnit.Meter);
      var values = ResultsUtility.GetResultComponent(subset, selector, new List<int> { 3, 1 }, envelope);
      Assert.Equal(2, values.Count);
      Assert.Equal(new[] { first, second, first, second }, values[11].Select(x => x.Value));
      Assert.Equal(new[] { second, first, second, first }, values[23].Select(x => x.Value));
      Assert.Equal(new[] { 2.0, 9.0, 2.0, 9.0 }, ResultsUtility.GetResultComponent(
        subset, selector, new List<int> { 2 }, envelope)[11].Select(x => x.Value));
      Assert.Equal(new[] { -5.0, 4.0, -5.0, 4.0 }, ResultsUtility.GetResultComponent(
        subset, selector, null, envelope)[11].Select(x => x.Value));
    }

    private static IMeshQuantity<IDisplacement> Displacements(double first, double second) {
      return new Entity2dTriDisplacement(new List<Double6> {
        new Double6(second, 0, 0, 0, 0, 0), new Double6(first, 0, 0, 0, 0, 0),
        new Double6(second, 0, 0, 0, 0, 0), new Double6(first, 0, 0, 0, 0, 0)
      }.AsReadOnly());
    }

    [Fact]
    public void Element2dDisplacementsEnvelopeTest() {
      // Assemble
      var result = (GsaResult)GsaResultTests.CombinationCaseResult(GsaFile.Element2dSimple, 2);

      // Act
      ReadOnlyCollection<int> elementIds = result.ElementIds("420 430 440 445", 2);
      IMeshResultSubset<IMeshQuantity<IDisplacement>, IDisplacement, ResultVector6<Entity2dExtremaKey>> resultSet
        = result.Element2dDisplacements.ResultSubset(elementIds);

      foreach (object[] test in new TestDataGenerator()) {
        var component = (ResultVector6)test[0];
        var envelope = (EnvelopeMethod)test[1];
        List<double> expectedP1 = ExpectedDisplacementC2p1Values(component);
        List<double> expectedP2 = ExpectedDisplacementC2p2Values(component);
        ConcurrentDictionary<int, IList<IQuantity>> values = ResultsUtility.GetResultComponent(resultSet.Subset, Selector(component), result.SelectedPermutationIds, envelope);

        int i = 0;
        foreach (int elementId in elementIds) {
          for (int vertex = 0; vertex < values[elementId].Count; vertex++) {
            double expected = TestsResultHelper.Envelope(expectedP1[i], expectedP2[i++], envelope);
            double actual = values[elementId][vertex].Value;
            Assert.Equal(expected, actual, DoubleComparer.Default);
          }
        }
      }
    }

    private class TestDataGenerator : IEnumerable<object[]> {
      private readonly List<object[]> _data = GetAllComponents();

      public IEnumerator<object[]> GetEnumerator() {
        return _data.GetEnumerator();
      }

      IEnumerator IEnumerable.GetEnumerator() {
        return GetEnumerator();
      }

      private static List<object[]> GetAllComponents() {
        var data = new List<object[]>();
        var components = new List<ResultVector6> {
          ResultVector6.X,
          ResultVector6.Y,
          ResultVector6.Z,
          ResultVector6.Xyz
        };
        Array envelopes = Enum.GetValues(typeof(EnvelopeMethod));
        foreach (ResultVector6 component in components) {
          foreach (EnvelopeMethod envelope in envelopes) {
            data.Add(new object[] {
              component, envelope
            });
          }
        }

        return data;
      }
    }

    private Func<IDisplacement, IQuantity> Selector(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return (r) => r.X.ToUnit(LengthUnit.Millimeter);
        case ResultVector6.Y: return (r) => r.Y.ToUnit(LengthUnit.Millimeter);
        case ResultVector6.Z: return (r) => r.Z.ToUnit(LengthUnit.Millimeter);
        case ResultVector6.Xyz: return (r) => r.Xyz.ToUnit(LengthUnit.Millimeter);
      }

      throw new NotImplementedException();
    }

    private List<double> ExpectedDisplacementC2p1Values(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return Element2dDisplacementsC2p1.XInMillimeter();
        case ResultVector6.Y: return Element2dDisplacementsC2p1.YInMillimeter();
        case ResultVector6.Z: return Element2dDisplacementsC2p1.ZInMillimeter();
        case ResultVector6.Xyz: return Element2dDisplacementsC2p1.XyzInMillimeter();
      }

      throw new NotImplementedException();
    }

    private List<double> ExpectedDisplacementC2p2Values(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return Element2dDisplacementsC2p2.XInMillimeter();
        case ResultVector6.Y: return Element2dDisplacementsC2p2.YInMillimeter();
        case ResultVector6.Z: return Element2dDisplacementsC2p2.ZInMillimeter();
        case ResultVector6.Xyz: return Element2dDisplacementsC2p2.XyzInMillimeter();
      }

      throw new NotImplementedException();
    }
  }
}
