using System.Collections.Generic;

using GsaAPI;

using GsaGH.Components;
using GsaGH.Parameters;

using GsaGHTests.Components.Geometry;
using GsaGHTests.Helpers;

using OasysGH.Components;

using Rhino.Geometry;

using Xunit;

namespace GsaGHTests.Parameters {
  [Collection("GrasshopperFixture collection")]
  public class GsaElement3dTest {
    private readonly GsaElement3d _element3d;

    public GsaElement3dTest() {
      var mesh = new Mesh();
      _element3d = new GsaElement3d(mesh);
    }

    public static GsaElement3dGoo CreateFromElementsFromMembers() {
      GH_OasysComponent m3d = CreateMember3dTests.ComponentMother();
      var elemFromMem = new CreateElementsFromMembers();
      elemFromMem.CreateAttributes();
      ComponentTestHelper.SetInput(elemFromMem,
        ComponentTestHelper.GetOutput(CreateMember3dTests.ComponentMother()),
        3);
      return (GsaElement3dGoo)ComponentTestHelper.GetOutput(elemFromMem, 3);
    }

    public static GsaElement3d CreateSingleTetrahedron() {
      var mesh = new Mesh();
      mesh.Vertices.Add(0, 0, 0);
      mesh.Vertices.Add(1, 0, 0);
      mesh.Vertices.Add(0, 1, 0);
      mesh.Vertices.Add(0, 0, 1);
      mesh.Faces.AddFace(0, 2, 1);
      mesh.Faces.AddFace(0, 1, 3);
      mesh.Faces.AddFace(1, 2, 3);
      mesh.Faces.AddFace(2, 0, 3);
      mesh.Ngons.AddNgon(MeshNgon.Create(
        new List<int> { 0, 1, 2, 3 }, new List<int> { 0, 1, 2, 3 }));
      var property = new GsaProperty3d(
        new GsaCustomMaterial(GsaMaterialTest.TestAnalysisMaterial(), 99));
      property.ApiProp3d.Name = "Tetrahedron property";
      return new GsaElement3d(mesh) {
        Prop3ds = new List<GsaProperty3d> { property },
      };
    }

    [Fact]
    public void DuplicateTest() {
      GsaElement3d original = CreateSingleTetrahedron();
      Assert.Equal(ElementType.TETRA4, Assert.Single(original.ApiElements).Type);

      var duplicate = new GsaElement3d(original);

      Duplicates.AreEqual(original, duplicate, new List<string> { "Guid" });
      Assert.NotEqual(original.Guid, duplicate.Guid);
      Assert.Equal(original.ApiElements[0].Type, Assert.Single(duplicate.ApiElements).Type);
      Assert.Equal(Assert.Single(original.TopoInt), Assert.Single(duplicate.TopoInt));
      Assert.Equal(Assert.Single(original.FaceInt), Assert.Single(duplicate.FaceInt));
      GsaProperty3d property = Assert.Single(duplicate.Prop3ds);
      Assert.Equal("Tetrahedron property", property.ApiProp3d.Name);
      Assert.Equal("myMat", property.Material.Name);
      Assert.Equal(205000, property.Material.AnalysisMaterial.ElasticModulus);
      Assert.Equal(7800, property.Material.AnalysisMaterial.Density);
      Assert.NotSame(original.Topology, duplicate.Topology);
      Assert.NotSame(original.ApiElements[0], duplicate.ApiElements[0]);
      duplicate.ApiElements[0].Group = 42;
      Assert.NotEqual(duplicate.ApiElements[0].Group, original.ApiElements[0].Group);
      duplicate.NgonMesh.Vertices.SetVertex(0, 2, 0, 0);
      Assert.Equal(0, original.NgonMesh.Vertices[0].X);
    }

    [Fact]
    public void CreateElement3dFromMeshShouldSetNgonMesh() {
      Assert.NotNull(_element3d.NgonMesh);
    }

    [Fact]
    public void CreateElement3dFromMeshShouldSetNgonMeshToOpen() {
      Assert.False(_element3d.NgonMesh.IsClosed);
    }

    [Fact]
    public void CreateElement3dFromMeshShouldSetIdsToEmptyList() {
      Assert.Empty(_element3d.Ids);
    }

    [Fact]
    public void CreateElement3dFromMeshShouldSetApiElementsToEmptyList() {
      Assert.Empty(_element3d.ApiElements);
    }

    [Fact]
    public void CreateElement3dFromMeshShouldSetTopologyToEmptyList() {
      Assert.Empty(_element3d.Topology);
    }

    [Fact]
    public void CreateElement3dFromMeshShouldSetTopoIntToEmptyList() {
      Assert.Empty(_element3d.TopoInt);
    }

    [Fact]
    public void CreateElement3dFromMeshShouldSetFaceIntToEmptyList() {
      Assert.Empty(_element3d.FaceInt);
    }
  }
}
