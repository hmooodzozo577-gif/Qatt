using System.IO;
using UnityEditor;
using UnityEngine;

public static class ShapeSpriteGenerator
{
    const string Dir = "Assets/Qatt/Art/Shapes";
    const int N = 128;

    [MenuItem("Qatt/1 Generate Shape Sprites")]
    public static void Generate()
    {
        Directory.CreateDirectory(Dir);
        Make("Square", (x, y) => true);
        Make("Circle", (x, y) => { float dx = x - 0.5f, dy = y - 0.5f; return dx * dx + dy * dy <= 0.25f; });
        Make("Triangle", (x, y) => Mathf.Abs(x - 0.5f) <= 0.5f * (1f - y));   // apex up
        Make("Diamond", (x, y) => Mathf.Abs(x - 0.5f) + Mathf.Abs(y - 0.5f) <= 0.5f);
        AssetDatabase.Refresh();
        foreach (var name in new[] { "Square", "Circle", "Triangle", "Diamond" })
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath($"{Dir}/{name}.png");
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = N;            // 1 sprite = 1x1 world unit at scale 1
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.SaveAndReimport();
        }
    }

    static void Make(string name, System.Func<float, float, bool> inside)
    {
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = (x + 0.5f) / N, v = (y + 0.5f) / N;
                tex.SetPixel(x, y, inside(u, v) ? Color.white : new Color(1f, 1f, 1f, 0f));
            }
        tex.Apply();
        File.WriteAllBytes($"{Dir}/{name}.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }
}
