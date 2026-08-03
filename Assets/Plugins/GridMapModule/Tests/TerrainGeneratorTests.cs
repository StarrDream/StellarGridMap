using NUnit.Framework;
using UnityEngine;
using GridMap.Terrain;
using GridMap.Module.Config;

namespace GridMap.Module.Tests
{
    public class TerrainGeneratorTests
    {
        private TerrainDataSO CreateTestTerrainData()
        {
            var data = ScriptableObject.CreateInstance<TerrainDataSO>();
            data.mapSize = MapSize.Tiny;
            data.seed = 42;
            data.ApplyPreset(TerrainPreset.Valley);
            return data;
        }

        private BiomeRegistrySO CreateTestBiomeRegistry()
        {
            return BiomeRegistrySO.CreateDefault();
        }

        [Test]
        public void Generate_IsGenerated_True()
        {
            var go = new GameObject("TestTerrain");
            var gen = go.AddComponent<TerrainGenerator>();
            var data = CreateTestTerrainData();
            gen.SetTerrainData(data);
            gen.SetBiomeRegistry(CreateTestBiomeRegistry());

            gen.Generate();

            Assert.IsTrue(gen.IsGenerated);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Generate_WidthHeight_MatchConfig()
        {
            var go = new GameObject("TestTerrain");
            var gen = go.AddComponent<TerrainGenerator>();
            var data = CreateTestTerrainData();
            gen.SetTerrainData(data);
            gen.SetBiomeRegistry(CreateTestBiomeRegistry());

            gen.Generate();

            Assert.AreEqual(data.totalWidth, gen.Width);
            Assert.AreEqual(data.totalHeight, gen.Height);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void GetBiomeId_ReturnsValidValue()
        {
            var go = new GameObject("TestTerrain");
            var gen = go.AddComponent<TerrainGenerator>();
            var data = CreateTestTerrainData();
            gen.SetTerrainData(data);
            gen.SetBiomeRegistry(CreateTestBiomeRegistry());

            gen.Generate();

            int biome = gen.GetBiomeId(0, 0);
            Assert.GreaterOrEqual(biome, 0);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void InBounds_OutOfRange_ReturnsFalse()
        {
            var go = new GameObject("TestTerrain");
            var gen = go.AddComponent<TerrainGenerator>();
            var data = CreateTestTerrainData();
            gen.SetTerrainData(data);
            gen.SetBiomeRegistry(CreateTestBiomeRegistry());

            gen.Generate();

            Assert.IsFalse(gen.InBounds(-1, 0));
            Assert.IsFalse(gen.InBounds(0, -1));
            Assert.IsFalse(gen.InBounds(gen.Width, 0));
            Assert.IsFalse(gen.InBounds(0, gen.Height));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void SetTerrainData_OverridesConfig()
        {
            var go = new GameObject("TestTerrain");
            var gen = go.AddComponent<TerrainGenerator>();
            var data1 = CreateTestTerrainData();
            data1.seed = 100;
            gen.SetTerrainData(data1);
            gen.SetBiomeRegistry(CreateTestBiomeRegistry());
            gen.Generate();
            int seed1 = data1.effectiveSeed;

            var data2 = CreateTestTerrainData();
            data2.seed = 200;
            gen.SetTerrainData(data2);
            gen.Generate();
            int seed2 = data2.effectiveSeed;

            Assert.AreNotEqual(seed1, seed2);
            Object.DestroyImmediate(go);
        }
    }
}
