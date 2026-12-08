using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>외부 에셋 없이 이어붙여도 티가 나지 않는(타일 가능) 절차적 텍스처를 만든다.</summary>
public static class TextureGen
{
    const int Size = 512;
    const string Dir = "Assets/Textures";

    public static Texture2D Get(string name)
    {
        string path = $"{Dir}/{name}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        Directory.CreateDirectory(Dir);
        var pixels = new Color[Size * Size];
        Func<float, float, Color> f = Generator(name);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                pixels[y * Size + x] = f(x / (float)Size, y / (float)Size);

        var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
        tex.SetPixels(pixels);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.mipmapEnabled = true;
        imp.anisoLevel = 8;
        imp.filterMode = FilterMode.Trilinear;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ───────────── 타일 가능한 노이즈 ─────────────
    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0xFFFFFF;
        }
    }

    static float VNoise(float x, float y, int period, int seed)
    {
        float fx = x * period, fy = y * period;
        int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
        float tx = fx - ix, ty = fy - iy;
        tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
        int x0 = ((ix % period) + period) % period, x1 = (x0 + 1) % period;
        int y0 = ((iy % period) + period) % period, y1 = (y0 + 1) % period;
        float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
    }

    static float Fbm(float x, float y, int basePeriod, int octaves, int seed)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        int p = basePeriod;
        for (int i = 0; i < octaves; i++)
        {
            sum += VNoise(x, y, p, seed + i * 17) * amp;
            norm += amp; amp *= 0.5f; p *= 2;
        }
        return sum / norm;
    }

    // 가로/세로 주기가 다른 타일 가능 노이즈 (나무결처럼 한 방향으로 길게 늘린 무늬용)
    static float VNoiseXY(float x, float y, int px, int py, int seed)
    {
        float fx = x * px, fy = y * py;
        int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
        float tx = fx - ix, ty = fy - iy;
        tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
        int x0 = ((ix % px) + px) % px, x1 = (x0 + 1) % px;
        int y0 = ((iy % py) + py) % py, y1 = (y0 + 1) % py;
        float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed), c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
    }

    static float AFbm(float x, float y, int px, int py, int octaves, int seed)
    {
        float sum = 0, amp = 0.5f, norm = 0;
        for (int i = 0; i < octaves; i++)
        {
            sum += VNoiseXY(x, y, px, py, seed + i * 31) * amp;
            norm += amp; amp *= 0.5f; px *= 2; py *= 2;
        }
        return sum / norm;
    }

    static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1);

    // ───────────── 종류별 생성기 ─────────────
    static Func<float, float, Color> Generator(string name)
    {
        switch (name)
        {
            case "concrete":
                return (u, v) =>
                {
                    float n = Fbm(u, v, 4, 5, 1);
                    float stain = Mathf.SmoothStep(0.55f, 0.8f, Fbm(u, v, 3, 3, 9));
                    float speck = Hash((int)(u * Size), (int)(v * Size), 5) > 0.97f ? 0.75f : 1f;
                    float k = (0.38f + n * 0.3f) * (1f - stain * 0.45f) * speck;
                    return new Color(k * 0.95f, k, k * 0.97f);
                };

            case "tile": // 병원 바닥 타일 (4x4): 얼룩, 균열, 깨진 모서리, 타일별 색 차이
                return (u, v) =>
                {
                    float cu = u * 4f, cv = v * 4f;
                    float fu = cu - Mathf.Floor(cu), fv = cv - Mathf.Floor(cv);
                    int tx = (int)cu, ty = (int)cv;
                    float grout = (fu < 0.035f || fu > 0.965f || fv < 0.035f || fv > 0.965f) ? 1f : 0f;
                    float tileTone = 0.62f + 0.38f * Hash(tx, ty, 3);
                    float grime = Fbm(u, v, 4, 5, 21);
                    float stain = Mathf.SmoothStep(0.5f, 0.78f, Fbm(u, v, 2, 4, 31));
                    float yellow = Mathf.SmoothStep(0.55f, 0.8f, Fbm(u, v, 3, 4, 33));
                    // 타일 안쪽의 가는 균열
                    float crackN = Fbm(u, v, 5, 4, 37);
                    float crack = (Mathf.Abs(crackN - 0.5f) < 0.008f && Hash(tx, ty, 9) > 0.55f) ? 1f : 0f;
                    // 일부 타일은 모서리가 어둡게 닳음
                    float edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
                    float worn = Hash(tx, ty, 11) > 0.7f ? Mathf.SmoothStep(0.2f, 0.0f, edge) * 0.5f : 0f;
                    float k = tileTone * (0.55f + grime * 0.4f) * (1f - stain * 0.55f) * (1f - worn);
                    var tile = new Color(0.66f * k, 0.74f * k, 0.68f * k);
                    tile = Color.Lerp(tile, new Color(0.42f, 0.34f, 0.18f) * k, yellow * 0.35f);
                    tile = Color.Lerp(tile, new Color(0.04f, 0.04f, 0.04f), crack * 0.85f);
                    return Color.Lerp(tile, new Color(0.06f, 0.07f, 0.06f), grout);
                };

            case "ceiling": // 천장 패널: 격자 + 누수 얼룩
                return (u, v) =>
                {
                    float cu = u * 2f, cv = v * 2f;
                    float fu = cu - Mathf.Floor(cu), fv = cv - Mathf.Floor(cv);
                    float seam = (fu < 0.02f || fu > 0.98f || fv < 0.02f || fv > 0.98f) ? 0.35f : 1f;
                    float n = Fbm(u, v, 6, 4, 141);
                    float leak = Mathf.SmoothStep(0.55f, 0.82f, Fbm(u, v, 2, 4, 143));
                    float rim = Mathf.SmoothStep(0.5f, 0.55f, Fbm(u, v, 2, 4, 143)) - Mathf.SmoothStep(0.55f, 0.6f, Fbm(u, v, 2, 4, 143));
                    float k = (0.62f + n * 0.3f) * seam;
                    var c = new Color(k, k, k * 0.98f);
                    c = Color.Lerp(c, new Color(0.45f, 0.33f, 0.16f) * k, leak * 0.6f);
                    return Mul(c, 1f - Mathf.Clamp01(rim) * 0.35f);
                };

            case "curtain": // 세로 주름 + 얼룩진 병원 커튼
                return (u, v) =>
                {
                    float pleat = 0.72f + 0.28f * Mathf.Sin(u * Mathf.PI * 2f * 12f);
                    float n = AFbm(u, v, 6, 3, 4, 151);
                    float stain = Mathf.SmoothStep(0.55f, 0.8f, Fbm(u, v, 2, 3, 153));
                    float k = pleat * (0.6f + n * 0.4f);
                    var c = new Color(0.55f * k, 0.72f * k, 0.7f * k);
                    return Color.Lerp(c, new Color(0.3f, 0.2f, 0.1f) * k, stain * 0.4f);
                };

            case "wallpaper": // 바랜 줄무늬 벽지 + 습기 얼룩
                return (u, v) =>
                {
                    float stripe = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f * 8f)) > 0.82f ? 0.85f : 1f;
                    float damp = Mathf.SmoothStep(0.45f, 0.95f, Fbm(u, v, 3, 5, 41));
                    float streak = Mathf.SmoothStep(0.6f, 0.9f, VNoise(u * 6f % 1f, v * 0.5f, 6, 7));
                    float grime = Fbm(u, v, 6, 4, 55);
                    float k = (0.72f + grime * 0.28f) * stripe * (1f - damp * 0.5f) * (1f - streak * 0.18f);
                    return new Color(0.66f * k, 0.74f * k, 0.66f * k);
                };

            case "wood": // 널빤지: 길게 늘인 결 + 옹이 + 판자 사이 틈
                return (u, v) =>
                {
                    int plankIdx = (int)(u * 4f);
                    float pu = u * 4f - Mathf.Floor(u * 4f);
                    float gap = (pu < 0.025f || pu > 0.975f) ? 0.25f : 1f;
                    float tone = 0.78f + 0.22f * Hash(plankIdx, 0, 61);
                    float grain = AFbm(u, v, 8, 3, 4, 62);                // 세로로 긴 결
                    float fine = AFbm(u, v, 32, 2, 2, 63);
                    float ring = 0.5f + 0.5f * Mathf.Sin((grain * 9f + fine * 2f) * Mathf.PI);
                    // 옹이
                    float knot = 0f;
                    float[] kx = { 0.31f, 0.78f }, ky = { 0.42f, 0.8f };
                    for (int i = 0; i < 2; i++)
                    {
                        float dx = (u - kx[i]) * 1.6f, dy = v - ky[i];
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        knot = Mathf.Max(knot, Mathf.SmoothStep(0.06f, 0.0f, d) * (0.6f + 0.4f * Mathf.Sin(d * 220f)));
                    }
                    float k = (0.34f + ring * 0.16f + fine * 0.1f) * tone * gap * (1f - knot * 0.55f);
                    return new Color(k * 1.12f, k * 0.8f, k * 0.52f);
                };

            case "grass":
                return (u, v) =>
                {
                    float n = Fbm(u, v, 6, 6, 71);
                    float blades = Hash((int)(u * Size), (int)(v * Size), 73) > 0.92f ? 1.3f : 1f;
                    float dirt = Mathf.SmoothStep(0.55f, 0.75f, Fbm(u, v, 3, 3, 75));
                    var grass = new Color(0.1f + n * 0.12f, 0.2f + n * 0.2f, 0.08f + n * 0.06f);
                    var soil = new Color(0.22f + n * 0.1f, 0.17f + n * 0.08f, 0.11f + n * 0.05f);
                    return Mul(Color.Lerp(grass, soil, dirt), blades);
                };

            case "asphalt":
                return (u, v) =>
                {
                    float n = Fbm(u, v, 8, 5, 81);
                    float speck = Hash((int)(u * Size), (int)(v * Size), 83) > 0.9f ? 1.5f : 1f;
                    float crack = Mathf.Abs(Fbm(u, v, 3, 4, 85) - 0.5f) < 0.012f ? 0.3f : 1f;
                    float k = (0.14f + n * 0.12f) * speck * crack;
                    return new Color(k, k, k * 1.05f);
                };

            case "rust":
                return (u, v) =>
                {
                    float n = Fbm(u, v, 5, 6, 91);
                    float r = Mathf.SmoothStep(0.4f, 0.75f, Fbm(u, v, 4, 4, 93));
                    var metal = new Color(0.32f, 0.36f, 0.38f);
                    var rust = new Color(0.5f, 0.24f, 0.1f);
                    return Mul(Color.Lerp(metal, rust, r), 0.7f + n * 0.5f);
                };

            case "plank": // 페인트가 벗겨진 세로 울타리 판자: 슬랫마다 다른 색, 틈, 녹물 줄무늬
                return (u, v) =>
                {
                    float pu = u * 8f; float fu = pu - Mathf.Floor(pu);
                    int slat = (int)pu;
                    float gap = (fu < 0.05f || fu > 0.95f) ? 0.08f : 1f;
                    float tone = 0.6f + 0.4f * Hash(slat, 0, 101);
                    float chip = Mathf.SmoothStep(0.5f, 0.68f, AFbm(u, v, 8, 6, 5, 103 + slat));
                    float grain = 0.75f + 0.25f * AFbm(u, v, 16, 3, 3, 105);
                    float streak = Mathf.SmoothStep(0.6f, 0.9f, AFbm(u, v, 8, 2, 3, 107));
                    var paint = Color.Lerp(new Color(0.46f, 0.52f, 0.56f), new Color(0.55f, 0.42f, 0.46f), Hash(slat, 1, 109)); // 바랜 청회색/분홍
                    var wood = new Color(0.27f, 0.2f, 0.15f);
                    var c = Color.Lerp(paint, wood, chip);
                    c = Color.Lerp(c, new Color(0.35f, 0.17f, 0.08f), streak * 0.55f);
                    return Mul(c, tone * gap * grain);
                };

            case "fabric":
                return (u, v) =>
                {
                    float weave = 0.9f + 0.1f * Mathf.Sin(u * Mathf.PI * 2f * 64f) * Mathf.Sin(v * Mathf.PI * 2f * 64f);
                    float n = Fbm(u, v, 4, 4, 111);
                    float k = (0.5f + n * 0.4f) * weave;
                    return new Color(0.72f * k, 0.78f * k, 0.72f * k);
                };

            case "plain": // 칠한 표면: 거의 흰색 + 미세한 얼룩
                return (u, v) =>
                {
                    float n = Fbm(u, v, 6, 5, 121);
                    float k = 0.8f + n * 0.2f;
                    float scuff = Mathf.SmoothStep(0.6f, 0.8f, Fbm(u, v, 3, 3, 123));
                    k *= 1f - scuff * 0.25f;
                    return new Color(k, k, k);
                };

            case "softdot": // 먼지/안개 입자용 부드러운 원
                return (u, v) =>
                {
                    float dx = u - 0.5f, dy = v - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    return new Color(a, a, a);
                };

            default:
                return (u, v) => Color.white;
        }
    }
}
