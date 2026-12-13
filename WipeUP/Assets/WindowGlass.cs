using UnityEngine;

namespace WipeUp
{
    internal enum CleaningTool { Foam, Squeegee, Polish, Cloth }

    internal sealed class WindowGlass
    {
        private const int Width = 256;
        private const int Height = 192;
        private static readonly Vector2 TexelSpan = new Vector2(1f / (Width - 1), 1f / (Height - 1));
        private const int CompletePercent = 95;
        private static readonly int SparkleEnabledId = Shader.PropertyToID("_SparkleEnabled");
        private static readonly int SparkleOffsetId = Shader.PropertyToID("_SparkleOffset");
        private readonly Color32[] clean = new Color32[Width * Height];
        private readonly Color32[] dirty = new Color32[Width * Height];
        private readonly Color32[] pixels = new Color32[Width * Height];
        private readonly byte[] dirt = new byte[Width * Height];
        private readonly Finish[] finishes = new Finish[Width * Height];
        private readonly Coating[] coatings = new Coating[Width * Height];

        private enum Finish : byte { Dirty, Clean, Buffed }

        [System.Flags]
        private enum Coating : byte { None = 0, Foam = 1, Polish = 2 }

        private Texture2D glass;
        private int buffedPixels;
        private int totalDirt;
        private int remainingDirt;

        public Material Material { get; }
        public int Number { get; }
        public int BuffedPercent => 100 * buffedPixels / finishes.Length;
        public bool IsComplete => BuffedPercent >= CompletePercent;
        public bool IsClean => Percent >= CompletePercent;
        public int Percent => 100 * (totalDirt - remainingDirt) / totalDirt;

        public WindowGlass(Shader shader, int number)
        {
            Number = number;
            Material = new Material(shader);
            Material.SetFloat(SparkleOffsetId, number * .31f);
            CreateDirt(number);
            ResetGlass();
        }

        public void Release()
        {
            Object.Destroy(glass);
            Object.Destroy(Material);
        }

        private void CreateDirt(int seed)
        {
            glass = new Texture2D(Width, Height, TextureFormat.RGBA32, mipChain: true)
            {
                name = "Window dirt texture",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            Material.mainTexture = glass;

            Color32 darkBlue = new Color32(70, 123, 139, 255);
            Color32 skyBlue = new Color32(175, 215, 218, 255);
            Color32 grime = new Color32(130, 110, 83, 255);
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int index = y * Width + x;
                    float u = (float)x / Width;
                    float v = (float)y / Height;
                    float reflection = Mathf.SmoothStep(0, 1, v);
                    float diagonal = u - v * .65f;
                    if (diagonal > .075f && diagonal < .14f)
                        reflection = Mathf.Min(1, reflection + .21f);

                    clean[index] = Color32.Lerp(darkBlue, skyBlue, reflection);
                    float broad = Mathf.PerlinNoise(u * 7 + 10 + seed * 13, v * 5 + 17);
                    float streaks = Mathf.PerlinNoise(u * 42 + 21 + seed * 7, v * 2.5f + 6);
                    float specks = Mathf.PerlinNoise(u * 112 + 25 + seed * 11, v * 91 + 31);
                    float opacity = Mathf.Clamp01(.1f + broad * .6f + streaks * .2f + Mathf.Pow(specks, 5) * 1.4f);
                    dirt[index] = (byte)Mathf.RoundToInt(opacity * 255);
                    dirty[index] = Color32.Lerp(clean[index], grime, opacity);
                    dirty[index].a = 0;
                    totalDirt += dirt[index];
                }
            }
        }

        public bool ApplyStroke(Vector2 fromUv, Vector2 toUv, CleaningTool tool, Vector2 radiusMeters, float angle, Vector2 paneSize)
        {
            Vector2 dimensions = new Vector2(Width - 1, Height - 1);
            Vector2 from = Vector2.Scale(fromUv, dimensions);
            Vector2 to = Vector2.Scale(toUv, dimensions);
            // Convert texture steps to physical distance before measuring the rotated brush.
            Vector2 metersPerTexel = Vector2.Scale(paneSize, TexelSpan);
            float radians = angle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            Vector2 axisX = Vector2.Scale(new Vector2(cos, sin), metersPerTexel) / radiusMeters.x;
            Vector2 axisY = Vector2.Scale(new Vector2(-sin, cos), metersPerTexel) / radiusMeters.y;
            Vector2 delta = to - from;
            Vector2 stroke = new Vector2(Vector2.Dot(delta, axisX), Vector2.Dot(delta, axisY));
            float lengthSquared = stroke.sqrMagnitude;
            float extentX = new Vector2(cos * radiusMeters.x, sin * radiusMeters.y).magnitude / metersPerTexel.x;
            float extentY = new Vector2(sin * radiusMeters.x, cos * radiusMeters.y).magnitude / metersPerTexel.y;
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.x, to.x) - extentX));
            int maxX = Mathf.Min(Width - 1, Mathf.CeilToInt(Mathf.Max(from.x, to.x) + extentX));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(from.y, to.y) - extentY));
            int maxY = Mathf.Min(Height - 1, Mathf.CeilToInt(Mathf.Max(from.y, to.y) + extentY));
            bool changed = false;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 pixel = new Vector2(x, y) - from;
                    Vector2 offset = new Vector2(Vector2.Dot(pixel, axisX), Vector2.Dot(pixel, axisY));
                    float t = lengthSquared > 0 ? Mathf.Clamp01(Vector2.Dot(offset, stroke) / lengthSquared) : 0;
                    if ((offset - stroke * t).sqrMagnitude > 1)
                        continue;

                    int index = y * Width + x;
                    if (!ApplyTool(index, tool))
                        continue;

                    pixels[index] = GetSurfaceColor(index, x, y);
                    changed = true;
                }
            }

            if (changed)
                UploadGlass();
            return changed;
        }

        private bool ApplyTool(int index, CleaningTool tool)
        {
            Finish finish = finishes[index];
            Coating coating = coatings[index];
            bool hasFoam = (coating & Coating.Foam) != 0;

            switch (tool)
            {
                case CleaningTool.Foam when !hasFoam:
                    coatings[index] = coating | Coating.Foam;
                    return true;
                case CleaningTool.Squeegee when hasFoam:
                    coatings[index] = coating & ~Coating.Foam;
                    if (finish == Finish.Dirty)
                    {
                        finishes[index] = Finish.Clean;
                        remainingDirt -= dirt[index];
                    }

                    return true;
                case CleaningTool.Polish when finish != Finish.Dirty && coating == Coating.None:
                    coatings[index] = Coating.Polish;
                    return true;
                case CleaningTool.Cloth when coating == Coating.Polish:
                    coatings[index] = Coating.None;
                    if (finish != Finish.Buffed)
                    {
                        finishes[index] = Finish.Buffed;
                        buffedPixels++;
                    }

                    return true;
                default:
                    return false;
            }
        }

        private Color32 GetSurfaceColor(int index, int x, int y)
        {
            Finish finish = finishes[index];
            Coating coating = coatings[index];
            Color32 color = finish == Finish.Dirty ? dirty[index] : clean[index];

            if ((coating & Coating.Polish) != 0)
            {
                float mist = Mathf.PerlinNoise(x * .21f, y * .21f + Number);
                color = Color32.Lerp(color, new Color32(211, 177, 240, 255), .48f + mist * .4f);
            }

            if ((coating & Coating.Foam) != 0)
            {
                float bubbles = Mathf.PerlinNoise(x * .32f + Number * 5, y * .32f);
                color = Color32.Lerp(color, new Color32(241, 251, 246, 255), .58f + bubbles * .4f);
            }

            color.a = finish == Finish.Buffed && coating == Coating.None ? (byte)255 : (byte)0;
            return color;
        }

        public void ResetGlass()
        {
            System.Array.Clear(finishes, 0, finishes.Length);
            System.Array.Clear(coatings, 0, coatings.Length);
            System.Array.Copy(dirty, pixels, pixels.Length);
            remainingDirt = totalDirt;
            buffedPixels = 0;
            UploadGlass();
        }

        private void UploadGlass()
        {
            glass.SetPixels32(pixels);
            glass.Apply(updateMipmaps: true);
            Material.SetFloat(SparkleEnabledId, IsComplete ? 1f : 0f);
        }
    }
}
