using NUnit.Framework;
using UnityEngine;
using GridMap.Building;
using GridMap.Terrain;

namespace GridMap.Module.Tests
{
    public class BuildingSystemTests
    {
        [Test]
        public void StartPlacement_SetsIsPlacing()
        {
            var go = new GameObject("TestBuildingSystem");
            var bs = go.AddComponent<GridBuildingSystem>();
            var building = ScriptableObject.CreateInstance<BuildingDataSO>();
            building.buildingName = "Test";
            building.size = Vector2Int.one;

            bs.StartPlacement(building);

            Assert.IsTrue(bs.IsPlacing);
            bs.CancelPlacement();
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(building);
        }

        [Test]
        public void CancelPlacement_ClearsIsPlacing()
        {
            var go = new GameObject("TestBuildingSystem");
            var bs = go.AddComponent<GridBuildingSystem>();
            var building = ScriptableObject.CreateInstance<BuildingDataSO>();
            building.buildingName = "Test";
            building.size = Vector2Int.one;

            bs.StartPlacement(building);
            bs.CancelPlacement();

            Assert.IsFalse(bs.IsPlacing);
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(building);
        }

        [Test]
        public void ClearAllBuildings_RemovesAllBuildings()
        {
            var go = new GameObject("TestBuildingSystem");
            var bs = go.AddComponent<GridBuildingSystem>();

            bs.ClearAllBuildings();

            Assert.AreEqual(0, bs.PlacedCount);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void GetPlacedBuildings_ReturnsNonNullDictionary()
        {
            var go = new GameObject("TestBuildingSystem");
            var bs = go.AddComponent<GridBuildingSystem>();

            var dict = bs.GetPlacedBuildings();

            Assert.IsNotNull(dict);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void GetOccupiedCells_ReturnsNonNullSet()
        {
            var go = new GameObject("TestBuildingSystem");
            var bs = go.AddComponent<GridBuildingSystem>();

            var set = bs.GetOccupiedCells();

            Assert.IsNotNull(set);
            Object.DestroyImmediate(go);
        }
    }
}
