using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WipeUp
{
    public sealed partial class WindowPrototype
    {
        private enum Surface { Timber, PaintedWood, Plaster, Concrete, Grass, Soil, Bark, Leaves, Metal, Plastic, Rubber, Fabric }

        private const int SurfaceResolution = 128;
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");

        [SerializeField] private Shader litSurfaceShader = null;

        private readonly Dictionary<Surface, (Texture2D albedo, Texture2D normal)> surfaceTextures = new();
        private readonly Dictionary<Material, float> materialTileSizes = new();
        private readonly Dictionary<(Vector3 size, float tileSize), Mesh> surfaceMeshes = new();
        private AmbientMode originalAmbientMode;
        private Color originalAmbientLight;
        private Light originalSun;

        private Material SurfaceMaterial(Surface surface, Color32 tint, float tileSize = 1f)
        {
            Shader shader = litSurfaceShader != null ? litSurfaceShader : Shader.Find("Universal Render Pipeline/Lit");
            Material material = ColoredMaterial(shader, tint);
            material.name = $"{surface} surface";
            (float smoothness, float metallic, float bump) = surface switch
            {
                Surface.Timber => (.34f, 0f, .35f),
                Surface.PaintedWood => (.39f, 0f, .22f),
                Surface.Plaster => (.20f, 0f, .14f),
                Surface.Concrete => (.24f, 0f, .34f),
                Surface.Grass => (.17f, 0f, .24f),
                Surface.Soil => (.18f, 0f, .36f),
                Surface.Bark => (.19f, 0f, .42f),
                Surface.Leaves => (.27f, 0f, .23f),
                Surface.Metal => (.57f, .38f, .20f),
                Surface.Plastic => (.48f, 0f, .10f),
                Surface.Rubber => (.25f, 0f, .20f),
                _ => (.20f, 0f, .35f)
            };

            if (!surfaceTextures.TryGetValue(surface, out var maps))
            {
                maps = MakeSurfaceMaps(surface);
                surfaceTextures.Add(surface, maps);
            }

            material.SetTexture(BaseMapId, maps.albedo);
            material.SetTexture(BumpMapId, maps.normal);
            material.SetFloat(BumpScaleId, bump);
            material.SetFloat(MetallicId, metallic);
            material.SetFloat(SmoothnessId, smoothness);
            material.EnableKeyword("_NORMALMAP");
            materialTileSizes.Add(material, tileSize);
            return material;
        }

        private static (Texture2D albedo, Texture2D normal) MakeSurfaceMaps(Surface surface)
        {
            int resolution = SurfaceResolution;
            Color32[] colors = new Color32[resolution * resolution];
            Color32[] normals = new Color32[colors.Length];
            float[] heights = new float[colors.Length];
            int seed = 31 + (int)surface * 17;
            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float u = (float)x / resolution;
                    float v = (float)y / resolution;
                    float broad = TileNoise(u, v, 4, 4, seed);
                    float detail = TileNoise(u, v, 29, 29, seed + 1);
                    (float color, float height) = SampleSurface(surface, u, v, broad, detail, seed);
                    byte shade = ToByte(color);
                    int index = y * resolution + x;
                    colors[index] = new Color32(shade, shade, shade, 255);
                    heights[index] = height;
                }
            }

            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float dx = heights[y * resolution + (x + 1) % resolution]
                        - heights[y * resolution + (x + resolution - 1) % resolution];
                    float dy = heights[((y + 1) % resolution) * resolution + x]
                        - heights[((y + resolution - 1) % resolution) * resolution + x];
                    Vector3 normal = new Vector3(-dx * 2.2f, -dy * 2.2f, 1).normalized;
                    normals[y * resolution + x] = new Color32(ToByte(normal.x * .5f + .5f),
                        ToByte(normal.y * .5f + .5f), ToByte(normal.z * .5f + .5f), 255);
                }
            }

            return (MakeSurfaceTexture($"{surface} albedo", colors, linear: false),
                MakeSurfaceTexture($"{surface} normals", normals, linear: true));
        }

        private static (float color, float height) SampleSurface(Surface surface, float u, float v, float broad,
            float detail, int seed)
        {
            switch (surface)
            {
                case Surface.Timber:
                case Surface.PaintedWood:
                    float row = v * 5f;
                    int board = (int)row;
                    float across = row - board;
                    float plank = Hash(board, 0, seed);
                    float length = Mathf.Repeat(u + plank * .74f, 1f);
                    float seam = Mathf.Min(Mathf.Min(across, 1f - across), 5f * Mathf.Min(length, 1f - length));
                    float groove = 1f - Mathf.SmoothStep(0, 1, seam / .042f);
                    float flow = TileNoise(u, v, 3, 8, seed + 2);
                    float grain = TileNoise(u, v + (flow - .5f) * .045f, 7, 50, seed + 3);
                    float character = surface == Surface.Timber ? 1f : .55f;
                    return (.98f - character * (.19f * (1 - grain) + .11f * plank + .29f * groove),
                        .55f + .14f * grain - .22f * groove);

                case Surface.Plaster:
                    return (.91f + .06f * broad + .03f * detail, .28f * detail);

                case Surface.Concrete:
                    float aggregate = TileNoise(u, v, 54, 54, seed + 4);
                    float pores = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.59f, .90f, aggregate));
                    return (.77f + .16f * broad + .08f * detail - .13f * pores, .36f * detail - .26f * pores);

                case Surface.Grass:
                    float blades = TileNoise(u, v, 48, 68, seed + 5);
                    return (.68f + .19f * broad + .17f * blades, .42f * blades + .12f * broad);

                case Surface.Soil:
                    return (.68f + .21f * broad + .14f * detail, .55f * detail + .18f * broad);

                case Surface.Bark:
                    float ridges = TileNoise(u + broad * .027f, v, 36, 6, seed + 6);
                    return (.68f + .30f * ridges, .7f * ridges);

                case Surface.Leaves:
                    float clusters = TileNoise(u, v, 13, 15, seed + 7);
                    return (.65f + .21f * clusters + .19f * detail, .55f * clusters + .18f * detail);

                case Surface.Metal:
                    float brush = TileNoise(u, v, 4, 62, seed + 8);
                    return (.88f + .10f * brush, .23f * brush);

                case Surface.Plastic:
                    return (.94f + .04f * broad + .02f * detail, .18f * detail);

                case Surface.Rubber:
                    return (.83f + .12f * detail, .36f * detail);

                default:
                    float weave = .5f + .5f * Mathf.Sin(u * 32f * Mathf.PI * 2f) * Mathf.Sin(v * 32f * Mathf.PI * 2f);
                    return (.83f + .13f * weave + .04f * detail, .44f * weave + .12f * detail);
            }
        }

        private static float TileNoise(float u, float v, int columns, int rows, int seed)
        {
            float x = Mathf.Repeat(u, 1) * columns;
            float y = Mathf.Repeat(v, 1) * rows;
            int left = Mathf.FloorToInt(x) % columns;
            int bottom = Mathf.FloorToInt(y) % rows;
            int right = (left + 1) % columns;
            int top = (bottom + 1) % rows;
            float tx = Mathf.SmoothStep(0, 1, x - Mathf.Floor(x));
            float ty = Mathf.SmoothStep(0, 1, y - Mathf.Floor(y));
            return Mathf.Lerp(Mathf.Lerp(Hash(left, bottom, seed), Hash(right, bottom, seed), tx),
                Mathf.Lerp(Hash(left, top, seed), Hash(right, top, seed), tx), ty);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint value = (uint)x * 1973u + (uint)y * 9277u + (uint)seed * 26699u;
                value ^= value >> 16;
                value *= 0x7FEB352Du;
                value ^= value >> 15;
                value *= 0x846CA68Bu;
                value ^= value >> 16;
                return (value & 0x00FFFFFFu) / 16777215f;
            }
        }

        private static byte ToByte(float value) => (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);

        private static Texture2D MakeSurfaceTexture(string textureName, Color32[] pixels, bool linear)
        {
            Texture2D texture = new Texture2D(SurfaceResolution, SurfaceResolution, TextureFormat.RGBA32, true, linear)
            {
                name = textureName,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            texture.SetPixels32(pixels);
            texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
            return texture;
        }

        private void TileSurfaceMesh(MeshFilter filter, Vector3 size, Material material)
        {
            if (!materialTileSizes.TryGetValue(material, out float tileSize))
                return;

            var key = (size, tileSize);
            if (!surfaceMeshes.TryGetValue(key, out Mesh mesh))
            {
                mesh = Instantiate(filter.sharedMesh);
                mesh.name = "Meter-scaled box UVs";
                Vector3[] vertices = mesh.vertices;
                Vector3[] normals = mesh.normals;
                Vector2[] uv = new Vector2[vertices.Length];
                for (int index = 0; index < vertices.Length; index++)
                {
                    Vector3 p = Vector3.Scale(vertices[index], size);
                    Vector3 n = normals[index];
                    if (Mathf.Abs(n.y) > .5f)
                        uv[index] = new Vector2(p.x, p.z * -n.y) / tileSize;
                    else if (Mathf.Abs(n.x) > .5f)
                        uv[index] = new Vector2(p.z * -n.x, p.y) / tileSize;
                    else
                        uv[index] = new Vector2(p.x * n.z, p.y) / tileSize;
                }

                mesh.uv = uv;
                mesh.RecalculateTangents();
                mesh.UploadMeshData(true);
                surfaceMeshes.Add(key, mesh);
            }

            filter.sharedMesh = mesh;
        }

        private void LightLocation(bool workshop)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = workshop ? new Color(.47f, .48f, .49f) : new Color(.49f, .52f, .56f);

            Light key = new GameObject(workshop ? "Workshop overhead fill" : "Sunlight").AddComponent<Light>();
            key.transform.SetParent(world, false);
            key.transform.localRotation = Quaternion.Euler(workshop ? 58f : 45f, workshop ? 11f : -32f, 0);
            key.type = LightType.Directional;
            key.color = workshop ? new Color(1f, .94f, .86f) : new Color(1f, .95f, .87f);
            key.intensity = workshop ? .66f : 1.18f;
            key.shadows = workshop ? LightShadows.None : LightShadows.Soft;
            if (!workshop)
            {
                UniversalAdditionalLightData lightData = key.GetUniversalAdditionalLightData();
                lightData.usePipelineSettings = true;
            }

            RenderSettings.sun = key;
            if (workshop)
                AddPointLight(world, "Work desk light", new Vector3(-.7f, 2.55f, .5f), new Color(1f, .84f, .63f), 2f, 5f);
        }

        private static void AddPointLight(Transform parent, string label, Vector3 position, Color color, float intensity,
            float range)
        {
            Light light = new GameObject(label).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
        }

        private void ReleaseSurfaceResources()
        {
            foreach (Mesh mesh in surfaceMeshes.Values)
                Destroy(mesh);
            foreach (var maps in surfaceTextures.Values)
            {
                Destroy(maps.albedo);
                Destroy(maps.normal);
            }

            RenderSettings.ambientMode = originalAmbientMode;
            RenderSettings.ambientLight = originalAmbientLight;
            RenderSettings.sun = originalSun;
        }
    }
}
