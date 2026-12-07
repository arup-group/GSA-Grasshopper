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
  public class Entity1dEnvelopeTests {
    [Theory]
    [InlineData(EnvelopeMethod.Minimum, -5, -6)]
    [InlineData(EnvelopeMethod.Maximum, 7, 4)]
    [InlineData(EnvelopeMethod.Absolute, 7, 6)]
    [InlineData(EnvelopeMethod.SignedAbsolute, 7, -6)]
    public void InMemoryDisplacementPermutations(EnvelopeMethod envelope, double first, double second) {
      var subset = new Dictionary<int, IList<IEntity1dQuantity<IDisplacement>>> {
        [11] = new List<IEntity1dQuantity<IDisplacement>> {
          Displacements(-5, 4), Displacements(2, 9), Displacements(7, -6)
        },
        [23] = new List<IEntity1dQuantity<IDisplacement>> {
          Displacements(4, -5), Displacements(9, 2), Displacements(-6, 7)
        },
      };
      Func<IDisplacement, IQuantity> selector = x => x.X.ToUnit(LengthUnit.Meter);
      var values = ResultsUtility.GetResultComponent(subset, selector, new List<int> { 3, 1 }, envelope);
      Assert.Equal(2, values.Count);
      Assert.Equal(new[] { first, second }, values[11].Select(x => x.Value));
      Assert.Equal(new[] { second, first }, values[23].Select(x => x.Value));
      Assert.Equal(new[] { 2.0, 9.0 }, ResultsUtility.GetResultComponent(
        subset, selector, new List<int> { 2 }, envelope)[11].Select(x => x.Value));
      Assert.Equal(new[] { -5.0, 4.0 }, ResultsUtility.GetResultComponent(
        subset, selector, null, envelope)[11].Select(x => x.Value));
    }

    private static IEntity1dQuantity<IDisplacement> Displacements(double first, double second) {
      return new Entity1dDisplacement(
        new List<Double6> { new Double6(first, 0, 0, 0, 0, 0), new Double6(second, 0, 0, 0, 0, 0) }.AsReadOnly(),
        new List<double> { 0, 1 }.AsReadOnly());
    }

    [Fact]
    public void Element1dDisplacementsEnvelopeTest() {
      // Assemble
      var result = (GsaResult)GsaResultTests.CombinationCaseResult(GsaFile.SteelDesignComplex, 4);
      int positionsCount = 4;

      // Act
      ReadOnlyCollection<int> elementIds = result.ElementIds("24 to 30", 1);
      IEntity1dResultSubset<IDisplacement, ResultVector6<Entity1dExtremaKey>> resultSet
        = result.Element1dDisplacements.ResultSubset(elementIds, positionsCount);

      foreach (object[] test in new TestDataGenerator()) {
        var component = (ResultVector6)test[0];
        var envelope = (EnvelopeMethod)test[1];
        List<double> expectedP1 = ExpectedDisplacementC4p1Values(component);
        List<double> expectedP2 = ExpectedDisplacementC4p2Values(component);
        ConcurrentDictionary<int, IList<IQuantity>> values = ResultsUtility.GetResultComponent(resultSet.Subset, DisplacementSelector(component), result.SelectedPermutationIds, envelope);

        int i = 0;
        foreach (int elementId in elementIds) {
          IEnumerable<int> positions = Enumerable.Range(0, positionsCount);
          foreach (int position in positions) {
            double expected = TestsResultHelper.Envelope(expectedP1[i], expectedP2[i++], envelope);
            double actual = values[elementId][position].Value;
            Assert.Equal(expected, actual, DoubleComparer.Default);
          }
        }
      }
    }

    [Fact]
    public void Element1dForcesAndMomentsEnvelopeTest() {
      // Assemble
      var result = (GsaResult)GsaResultTests.CombinationCaseResult(GsaFile.SteelDesignComplex, 4);
      int positionsCount = 5;

      // Act
      ReadOnlyCollection<int> elementIds = result.ElementIds("2 to 6", 1);
      IEntity1dResultSubset<IInternalForce, ResultVector6<Entity1dExtremaKey>> resultSet
        = result.Element1dInternalForces.ResultSubset(elementIds, positionsCount);

      foreach (object[] test in new TestDataGenerator()) {
        var component = (ResultVector6)test[0];
        var envelope = (EnvelopeMethod)test[1];
        List<double> expectedP1 = ExpectedForcesAndMomentsC4p1Values(component);
        List<double> expectedP2 = ExpectedForcesAndMomentsC4p2Values(component);
        ConcurrentDictionary<int, IList<IQuantity>> values = ResultsUtility.GetResultComponent(resultSet.Subset, ForceSelector(component), result.SelectedPermutationIds, envelope);

        int i = 0;
        foreach (int elementId in elementIds) {
          IEnumerable<int> positions = Enumerable.Range(0, positionsCount);
          foreach (int position in positions) {
            double expected = TestsResultHelper.Envelope(expectedP1[i], expectedP2[i++], envelope);
            double actual = values[elementId][position].Value;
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

    private Func<IInternalForce, IQuantity> ForceSelector(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return (r) => r.X.ToUnit(ForceUnit.Kilonewton);
        case ResultVector6.Y: return (r) => r.Y.ToUnit(ForceUnit.Kilonewton);
        case ResultVector6.Z: return (r) => r.Z.ToUnit(ForceUnit.Kilonewton);
        case ResultVector6.Xyz: return (r) => r.Xyz.ToUnit(ForceUnit.Kilonewton);
        case ResultVector6.Xx: return (r) => r.Xx.ToUnit(MomentUnit.KilonewtonMeter);
        case ResultVector6.Yy: return (r) => r.Yy.ToUnit(MomentUnit.KilonewtonMeter);
        case ResultVector6.Zz: return (r) => r.Zz.ToUnit(MomentUnit.KilonewtonMeter);
        case ResultVector6.Xxyyzz: return (r) => r.Xxyyzz.ToUnit(MomentUnit.KilonewtonMeter);
      }

      throw new NotImplementedException();
    }

    private List<double> ExpectedDisplacementC4p1Values(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return Element1dDisplacementsC4p1.XInMillimeter();
        case ResultVector6.Y: return Element1dDisplacementsC4p1.YInMillimeter();
        case ResultVector6.Z: return Element1dDisplacementsC4p1.ZInMillimeter();
        case ResultVector6.Xyz: return Element1dDisplacementsC4p1.XyzInMillimeter();
        case ResultVector6.Xx: return Element1dDisplacementsC4p1.XxInRadian();
        case ResultVector6.Yy: return Element1dDisplacementsC4p1.YyInRadian();
        case ResultVector6.Zz: return Element1dDisplacementsC4p1.ZzInRadian();
        case ResultVector6.Xxyyzz: return Element1dDisplacementsC4p1.XxyyzzInRadian();
      }

      throw new NotImplementedException();
    }

    private List<double> ExpectedDisplacementC4p2Values(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return Element1dDisplacementsC4p2.XInMillimeter();
        case ResultVector6.Y: return Element1dDisplacementsC4p2.YInMillimeter();
        case ResultVector6.Z: return Element1dDisplacementsC4p2.ZInMillimeter();
        case ResultVector6.Xyz: return Element1dDisplacementsC4p2.XyzInMillimeter();
        case ResultVector6.Xx: return Element1dDisplacementsC4p2.XxInRadian();
        case ResultVector6.Yy: return Element1dDisplacementsC4p2.YyInRadian();
        case ResultVector6.Zz: return Element1dDisplacementsC4p2.ZzInRadian();
        case ResultVector6.Xxyyzz: return Element1dDisplacementsC4p2.XxyyzzInRadian();
      }

      throw new NotImplementedException();
    }

    private List<double> ExpectedForcesAndMomentsC4p1Values(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return Element1dForcesAndMomentsC4p1.XInKiloNewton();
        case ResultVector6.Y: return Element1dForcesAndMomentsC4p1.YInKiloNewton();
        case ResultVector6.Z: return Element1dForcesAndMomentsC4p1.ZInKiloNewton();
        case ResultVector6.Xyz: return Element1dForcesAndMomentsC4p1.YzInKiloNewton();
        case ResultVector6.Xx: return Element1dForcesAndMomentsC4p1.XxInKiloNewtonMeter();
        case ResultVector6.Yy: return Element1dForcesAndMomentsC4p1.YyInKiloNewtonMeter();
        case ResultVector6.Zz: return Element1dForcesAndMomentsC4p1.ZzInKiloNewtonMeter();
        case ResultVector6.Xxyyzz: return Element1dForcesAndMomentsC4p1.YyzzInKiloNewtonMeter();
      }

      throw new NotImplementedException();
    }

    private List<double> ExpectedForcesAndMomentsC4p2Values(ResultVector6 component) {
      switch (component) {
        case ResultVector6.X: return Element1dForcesAndMomentsC4p2.XInKiloNewton();
        case ResultVector6.Y: return Element1dForcesAndMomentsC4p2.YInKiloNewton();
        case ResultVector6.Z: return Element1dForcesAndMomentsC4p2.ZInKiloNewton();
        case ResultVector6.Xyz: return Element1dForcesAndMomentsC4p2.YzInKiloNewton();
        case ResultVector6.Xx: return Element1dForcesAndMomentsC4p2.XxInKiloNewtonMeter();
        case ResultVector6.Yy: return Element1dForcesAndMomentsC4p2.YyInKiloNewtonMeter();
        case ResultVector6.Zz: return Element1dForcesAndMomentsC4p2.ZzInKiloNewtonMeter();
        case ResultVector6.Xxyyzz: return Element1dForcesAndMomentsC4p2.YyzzInKiloNewtonMeter();
      }

      throw new NotImplementedException();
    }
  }
}
