using UnityEngine;

namespace GridMap.Terrain
{
    public static class NoiseGenerator
    {
        public static float[,] GenerateNoiseMap(
            int mapWidth, int mapHeight,
            float scale, int octaves,
            float persistence, float lacunarity,
            int seed, Vector2 offset)
        {
            float[,] noiseMap = new float[mapWidth, mapHeight];

            System.Random prng = new System.Random(seed);
            Vector2[] octaveOffsets = new Vector2[octaves];

            for (int i = 0; i < octaves; i++)
            {
                float offsetX = prng.Next(-100000, 100000) + offset.x;
                float offsetY = prng.Next(-100000, 100000) + offset.y;
                octaveOffsets[i] = new Vector2(offsetX, offsetY);
            }

            if (scale <= 0) scale = 0.0001f;

            float maxNoiseHeight = float.MinValue;
            float minNoiseHeight = float.MaxValue;

            float halfWidth = mapWidth / 2f;
            float halfHeight = mapHeight / 2f;

            for (int y = 0; y < mapHeight; y++)
            {
                for (int x = 0; x < mapWidth; x++)
                {
                    float amplitude = 1;
                    float frequency = 1;
                    float noiseHeight = 0;

                    for (int i = 0; i < octaves; i++)
                    {
                        float sampleX = (x - halfWidth) / scale * frequency + octaveOffsets[i].x;
                        float sampleY = (y - halfHeight) / scale * frequency + octaveOffsets[i].y;

                        float perlinValue = Mathf.PerlinNoise(sampleX, sampleY);
                        noiseHeight += perlinValue * amplitude;

                        amplitude *= persistence;
                        frequency *= lacunarity;
                    }

                    if (noiseHeight > maxNoiseHeight)
                        maxNoiseHeight = noiseHeight;
                    else if (noiseHeight < minNoiseHeight)
                        minNoiseHeight = noiseHeight;

                    noiseMap[x, y] = noiseHeight;
                }
            }

            // Normalize to 0-1
            for (int y = 0; y < mapHeight; y++)
            {
                for (int x = 0; x < mapWidth; x++)
                {
                    noiseMap[x, y] = Mathf.InverseLerp(minNoiseHeight, maxNoiseHeight, noiseMap[x, y]);
                }
            }

            return noiseMap;
        }

        /// <summary>
        /// Apply a smoothing pass: blend original noise with a box-blurred version
        /// based on smoothness (0 = original, 1 = fully blurred).
        /// </summary>
        public static float[,] ApplySmoothing(float[,] noiseMap, int width, int height, float smoothness)
        {
            if (smoothness <= 0f) return noiseMap;

            float[,] smoothed = new float[width, height];
            int radius = Mathf.Max(1, Mathf.RoundToInt(smoothness * 3f));

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float sum = 0f;
                    int count = 0;
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        for (int dx = -radius; dx <= radius; dx++)
                        {
                            int nx = x + dx;
                            int ny = y + dy;
                            if (nx >= 0 && nx < width && ny >= 0 && ny < height)
                            {
                                sum += noiseMap[nx, ny];
                                count++;
                            }
                        }
                    }
                    float avg = sum / count;
                    smoothed[x, y] = Mathf.Lerp(noiseMap[x, y], avg, smoothness);
                }
            }

            return smoothed;
        }

        /// <summary>
        /// Apply distribution biases: shift water level, mountain level, and flatten terrain.
        /// flatnessBias pulls terrain toward just above seaLevel for gentle shorelines.
        /// </summary>
        public static float[,] ApplyBiases(float[,] noiseMap, int width, int height,
            float waterBias, float mountainBias, float flatnessBias, float seaLevel)
        {
            float flatnessTarget = seaLevel + 0.18f;
            float[,] result = new float[width, height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float h = noiseMap[x, y];

                    // Water bias: lower the terrain globally (more water)
                    h -= waterBias;

                    // Mountain bias: push high terrain higher, low terrain lower
                    if (h > flatnessTarget)
                        h += mountainBias * (h - flatnessTarget) * 2f;
                    else
                        h -= mountainBias * (flatnessTarget - h) * 0.5f;

                    // Flatness bias: pull terrain toward just above sea level
                    h = Mathf.Lerp(h, flatnessTarget, flatnessBias);

                    result[x, y] = Mathf.Clamp01(h);
                }
            }

            return result;
        }
    }
}
