using NUnit.Framework;
using UnityEngine;
using GridMap.Module.Data;
using GridMap.Terrain;
using System.Collections.Generic;

namespace GridMap.Module.Tests
{
    public class SaveLoadTests
    {
        [Test]
        public void MapDataSO_HasData_FalseWhenEmpty()
        {
            var data = ScriptableObject.CreateInstance<MapDataSO>();
            Assert.IsFalse(data.HasData);
            Object.DestroyImmediate(data);
        }

        [Test]
        public void MapDataSO_HasData_TrueAfterSave()
        {
            var go = new GameObject("TestTerrain");
            var gen = go.AddComponent<TerrainGenerator>();
            var terrainData = ScriptableObject.CreateInstance<TerrainDataSO>();
            terrainData.mapSize = MapSize.Tiny;
            terrainData.seed = 42;
            terrainData.ApplyPreset(TerrainPreset.Valley);
            gen.SetTerrainData(terrainData);
            gen.SetBiomeRegistry(BiomeRegistrySO.CreateDefault());
            gen.Generate();

            var data = ScriptableObject.CreateInstance<MapDataSO>();
            data.SaveFromGenerator(gen);

            Assert.IsTrue(data.HasData);
            Assert.AreEqual(gen.Width, data.width);
            Assert.AreEqual(gen.Height, data.height);
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(data);
            Object.DestroyImmediate(terrainData);
        }

        [Test]
        public void BuildingSaveDataSO_HasData_FalseWhenEmpty()
        {
            var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
            Assert.IsFalse(data.HasData);
            Object.DestroyImmediate(data);
        }

        [Test]
        public void BuildingSaveDataSO_HasData_TrueAfterSave()
        {
            var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
            data.placements.Add(new BuildingPlacementData
            {
                originX = 5,
                originY = 10,
                sizeX = 2,
                sizeY = 2,
                rotated = false,
                buildingName = "House"
            });

            Assert.IsTrue(data.HasData);
            Assert.AreEqual(1, data.placements.Count);
            Assert.AreEqual("House", data.placements[0].buildingName);
            Object.DestroyImmediate(data);
        }

        [Test]
        public void BuildingPlacementData_SerializesToJson()
        {
            var data = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
            data.placements.Add(new BuildingPlacementData
            {
                originX = 1,
                originY = 2,
                sizeX = 3,
                sizeY = 4,
                rotated = true,
                buildingName = "Farm"
            });

            string json = JsonUtility.ToJson(data);
            Assert.IsTrue(json.Contains("Farm"));
            Assert.IsTrue(json.Contains("\"originX\":1"));

            var loaded = ScriptableObject.CreateInstance<BuildingSaveDataSO>();
            JsonUtility.FromJsonOverwrite(json, loaded);
            Assert.AreEqual(1, loaded.placements.Count);
            Assert.AreEqual("Farm", loaded.placements[0].buildingName);
            Assert.AreEqual(3, loaded.placements[0].sizeX);

            Object.DestroyImmediate(data);
            Object.DestroyImmediate(loaded);
        }
    }
}
