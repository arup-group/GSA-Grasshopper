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
  public class NodeEnvelopeTests {
    [Theory]
    [InlineData(EnvelopeMethod.Minimum, -5, -8)]
    [InlineData(EnvelopeMethod.Maximum, 7, 3)]
    [InlineData(EnvelopeMethod.Absolute, 7, 8)]
    [InlineData(EnvelopeMethod.SignedAbsolute, 7, -8)]
    public void InMemoryDisplacementPermutations(EnvelopeMethod envelope, double first, double second) {
      var subset = new Dictionary<int, IList<IDisplacement>> {
        [11] = new List<IDisplacement> { Displacement(-5), Displacement(2), Displacement(7) },
        [23] = new List<IDisplacement> { Displacement(-8), Displacement(4), Displacement(3) },
      };
      Func<IDisplacement, IQuantity> selector = x => x.X.ToUnit(LengthUnit.Meter);

      var values = ResultsUtility.GetResultComponent(subset, selector, new List<int> { 3, 1 }, envelope);
      Assert.Equal(2, values.Count);
      Assert.Equal(first, values[11].Value);
      Assert.Equal(second, values[23].Value);
      Assert.Equal(2, ResultsUtility.GetResultComponent(subset, selector, new List<int> { 2 }, envelope)[11].Value);
      Assert.Equal(-5, ResultsUtility.GetResultComponent(subset, selector, null, envelope)[11].Value);
    }

    private static IDisplacement Displacement(double x) {
      return new Displacement(new Double6(x, 0, 0, 0, 0, 0));
    }

    [Fact]
    public void NodeDisplacementsEnvelopeTest() {
      // Assemble
      var result = (GsaResult)GsaResultTests.CombinationCaseResult(GsaFile.SteelDesignComplex, 4);

      // Act
      ReadOnlyCollection<int> nodeIds = result.NodeIds("442 to 468");
      IEntity0dResultSubset<IDisplacement, ResultVector6<Entity0dExtremaKey>> resultSet
        = result.NodeDisplacements.ResultSubset(nodeIds);

      foreach (object[] test in new TestDataGenerator()) {
        var component = (ResultVector6)test[0];
        var envelope = (EnvelopeMethod)test[1];
        List<double> expectedP1 = ExpectedDisplacementC4p1Values(component);
        List<double> expectedP2 = ExpectedDisplacementC4p2Values(component);
        ConcurrentDictionary<int, IQuantity> values = ResultsUtility.GetResultComponent(
          resultSet.Subset, DisplacementSelector(component), result.SelectedPermutationIds, envelope);

        int i = 0;
        foreach (int nodeId in nodeIds) {
          double expected = TestsResultHelper.Envelope(expectedP1[i], expectedP2[i++], envelope);
          double actual = values[nodeId].Value;
          Assert.Equal(expected, actual, DoubleComparer.Default);
        }
      }
    }

    [Fact]
    public void NodeReactionForceEnvelopeTest() {
      // Assemble
      var result = (GsaResult)GsaResultTests.CombinationCaseResult(GsaFile.SteelDesignComplex, 4);

      // Act
      ReadOnlyCollection<int> nodeIds = result.NodeIds("1324 to 1327");
      IEntity0dResultSubset<IReactionForce, ResultVector6<Entity0dExtremaKey>> resultSet
        = result.NodeReactionForces.ResultSubset(nodeIds);

      foreach (object[] test in new TestDataGenerator()) {
        var component = (ResultVector6)test[0];
        var envelope = (EnvelopeMethod)test[1];
        List<double?> expectedP1 = ExpectedReactionForceC4p1Values(component);
        List<double?> expectedP2 = ExpectedReactionForceC4p2Values(component);
        bool isInvalid = expectedP1.Any(x => x == null);
        if (isInvalid) {
          Assert.Throws<AggregateException>(() =>
          ResultsUtility.GetResultComponent(
            resultSet.Subset, ReactionForceSelector(component), result.SelectedPermutationIds, envelope));
          continue;
        }

        ConcurrentDictionary<int, IQuantity> values = ResultsUtility.GetResultComponent(
          resultSet.Subset, ReactionForceSelector(component), result.SelectedPermutationIds, envelope);

        int i = 0;
        foreach (int nodeId in nodeIds) {
          double expected = TestsResultHelper.Envelope(expectedP1[i], expectedP2[i++], envelope);
          double actual = values[nodeId].Value;
          Assert.Equal(expected, actual, DoubleComparer.Default);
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
        Array components = Enum.GetValues(typeof(ResultVector6));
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

    private Func<IDisplacement, IQuantity> DisplacementSelector(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return (r) => r.X.ToUnit(LengthUnit.Millimeter);
        case ResultVector6.Y: return (r) => r.Y.ToUnit(LengthUnit.Millimeter);
        case ResultVector6.Z: return (r) => r.Z.ToUnit(LengthUnit.Millimeter);
        case ResultVector6.Xyz: return (r) => r.Xyz.ToUnit(LengthUnit.Millimeter);
        case ResultVector6.Xx: return (r) => r.Xx;
        case ResultVector6.Yy: return (r) => r.Yy;
        case ResultVector6.Zz: return (r) => r.Zz;
        case ResultVector6.Xxyyzz: return (r) => r.Xxyyzz;
      }

      throw new NotImplementedException();
    }

    private Func<IReactionForce, IQuantity> ReactionForceSelector(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return (r) => r.XToUnit(ForceUnit.Kilonewton);
        case ResultVector6.Y: return (r) => r.YToUnit(ForceUnit.Kilonewton);
        case ResultVector6.Z: return (r) => r.ZToUnit(ForceUnit.Kilonewton);
        case ResultVector6.Xyz: return (r) => r.XyzToUnit(ForceUnit.Kilonewton);
        case ResultVector6.Xx: return (r) => r.XxToUnit(MomentUnit.KilonewtonMeter);
        case ResultVector6.Yy: return (r) => r.YyToUnit(MomentUnit.KilonewtonMeter);
        case ResultVector6.Zz: return (r) => r.ZzToUnit(MomentUnit.KilonewtonMeter);
        case ResultVector6.Xxyyzz: return (r) => r.XxyyzzToUnit(MomentUnit.KilonewtonMeter);
      }

      throw new NotImplementedException();
    }

    private List<double> ExpectedDisplacementC4p1Values(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return NodeDisplacementsC4p1.XInMillimeter();
        case ResultVector6.Y: return NodeDisplacementsC4p1.YInMillimeter();
        case ResultVector6.Z: return NodeDisplacementsC4p1.ZInMillimeter();
        case ResultVector6.Xyz: return NodeDisplacementsC4p1.XyzInMillimeter();
        case ResultVector6.Xx: return NodeDisplacementsC4p1.XxInRadian();
        case ResultVector6.Yy: return NodeDisplacementsC4p1.YyInRadian();
        case ResultVector6.Zz: return NodeDisplacementsC4p1.ZzInRadian();
        case ResultVector6.Xxyyzz: return NodeDisplacementsC4p1.XxyyzzInRadian();
      }

      throw new NotImplementedException();
    }

    private List<double> ExpectedDisplacementC4p2Values(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return NodeDisplacementsC4p2.XInMillimeter();
        case ResultVector6.Y: return NodeDisplacementsC4p2.YInMillimeter();
        case ResultVector6.Z: return NodeDisplacementsC4p2.ZInMillimeter();
        case ResultVector6.Xyz: return NodeDisplacementsC4p2.XyzInMillimeter();
        case ResultVector6.Xx: return NodeDisplacementsC4p2.XxInRadian();
        case ResultVector6.Yy: return NodeDisplacementsC4p2.YyInRadian();
        case ResultVector6.Zz: return NodeDisplacementsC4p2.ZzInRadian();
        case ResultVector6.Xxyyzz: return NodeDisplacementsC4p2.XxyyzzInRadian();
      }

      throw new NotImplementedException();
    }

    private List<double?> ExpectedReactionForceC4p1Values(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return NodeReactionForcesC4p1.XInKiloNewtons();
        case ResultVector6.Y: return NodeReactionForcesC4p1.YInKiloNewtons();
        case ResultVector6.Z: return NodeReactionForcesC4p1.ZInKiloNewtons();
        case ResultVector6.Xyz: return NodeReactionForcesC4p1.YzInKiloNewtons();
        case ResultVector6.Xx: return NodeReactionForcesC4p1.XxInKiloNewtonsPerMeter();
        case ResultVector6.Yy: return NodeReactionForcesC4p1.YyInKiloNewtonsPerMeter();
        case ResultVector6.Zz: return NodeReactionForcesC4p1.ZzInKiloNewtonsPerMeter();
        case ResultVector6.Xxyyzz:
          return NodeReactionForcesC4p1.XxyyzzInKiloNewtonsPerMeter();
      }

      throw new NotImplementedException();
    }

    private List<double?> ExpectedReactionForceC4p2Values(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return NodeReactionForcesC4p2.XInKiloNewtons();
        case ResultVector6.Y: return NodeReactionForcesC4p2.YInKiloNewtons();
        case ResultVector6.Z: return NodeReactionForcesC4p2.ZInKiloNewtons();
        case ResultVector6.Xyz: return NodeReactionForcesC4p2.YzInKiloNewtons();
        case ResultVector6.Xx: return NodeReactionForcesC4p2.XxInKiloNewtonsPerMeter();
        case ResultVector6.Yy: return NodeReactionForcesC4p2.YyInKiloNewtonsPerMeter();
        case ResultVector6.Zz: return NodeReactionForcesC4p2.ZzInKiloNewtonsPerMeter();
        case ResultVector6.Xxyyzz:
          return NodeReactionForcesC4p2.XxyyzzInKiloNewtonsPerMeter();
      }

      throw new NotImplementedException();
    }
  }
}
