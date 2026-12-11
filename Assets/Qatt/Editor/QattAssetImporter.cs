// QattAssetImporter.cs — import settings for the final art and audio (Asset_Handoff.md).
// Applies automatically to every file dropped under Assets/Qatt/Art/Final and Assets/Qatt/Audio,
// so nobody has to set filter, compression or pivots by hand. Placeholder shapes (Art/Shapes) are not touched.
using UnityEditor;
using UnityEngine;

public class QattAssetImporter : AssetPostprocessor
{
    public const string FinalArtDir = "Assets/Qatt/Art/Final";
    public const string AudioDir = "Assets/Qatt/Audio";

    // 36 px = 1 world unit. With a 640 x 360 pixel art frame this keeps the camera's orthographic size at 5,
    // so every position, collider and camera limit in the builder stays as it is (360 / 36 / 2 = 5).
    // Revised for the delivered art (QATT_Visual_Production): a 320 x 180 frame, so 180 / 18 / 2 = 5.
    public const int PixelsPerUnit = 18;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(FinalArtDir + "/")) return;
        var imp = (TextureImporter)assetImporter;
        if (assetPath.StartsWith(FinalArtDir + "/Cursors/"))
        {
            // Mouse cursors are plain textures (Cursor.SetCursor needs the Cursor import type).
            imp.textureType = TextureImporterType.Cursor;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            return;
        }
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = PixelsPerUnit;
        imp.filterMode = FilterMode.Point;                          // crisp pixels
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;

        var settings = new TextureImporterSettings();
        imp.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)PivotFor(assetPath);
        imp.SetTextureSettings(settings);

        // UI parts are 9-sliced: the border keeps the frame crisp while the middle stretches.
        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        if (assetPath.StartsWith(FinalArtDir + "/UI/"))
        {
            // Borders from the design README (left, bottom, right, top).
            string folder = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(assetPath));
            if (folder == "Next" || folder == "Keep" || folder == "Clear" || file.StartsWith("button_")) imp.spriteBorder = new Vector4(3, 3, 3, 2);
            else if (file == "panel_dark") imp.spriteBorder = new Vector4(7, 7, 7, 7);
            else if (file == "panel_paper") imp.spriteBorder = new Vector4(3, 3, 3, 3);
            else if (file.StartsWith("slot_")) imp.spriteBorder = new Vector4(3, 3, 3, 3);
        }
        if (assetPath.StartsWith(FinalArtDir + "/Highlight/")) imp.spriteBorder = new Vector4(3, 3, 3, 3);
    }

    // Where the sprite's pivot goes (QattSceneBuilder places each final sprite by its pivot):
    //   Layers/*      bottom left  (the layer's left edge and the bottom of the screen)
    //   Shape_*       center       (mural regions replace the placeholder shape in place)
    //   Handle*       center       (water gate handles turn around their center)
    //   UI/*, Items/* center
    //   everything else bottom center (feet of characters, base of props)
    public static SpriteAlignment PivotFor(string path)
    {
        string file = System.IO.Path.GetFileName(path);
        if (path.Contains("/Layers/") || path.Contains("/LayersFaded/")) return SpriteAlignment.BottomLeft;
        string stem = System.IO.Path.GetFileNameWithoutExtension(path);
        if (path.Contains("/Highlight/")) return SpriteAlignment.Center;
        if (file.StartsWith("Shape_") || file.StartsWith("Handle")) return SpriteAlignment.Center;
        // Objects the builder places by their centre: gum drops on the trunk, the fig, mural frames, the wall drawing.
        if (stem == "Gum" || stem == "Fig" || stem == "Frame" || stem == "FadedWall") return SpriteAlignment.Center;
        if (stem == "Wall" && (path.Contains("/Mural/") || path.Contains("/BigMural/"))) return SpriteAlignment.Center;   // mural base picture
        if (path.StartsWith(FinalArtDir + "/UI/") || path.StartsWith(FinalArtDir + "/Items/")) return SpriteAlignment.Center;
        return SpriteAlignment.BottomCenter;
    }

    void OnPreprocessAudio()
    {
        if (!assetPath.StartsWith(AudioDir + "/")) return;
        var imp = (AudioImporter)assetImporter;
        var s = imp.defaultSampleSettings;
        if (assetPath.StartsWith(AudioDir + "/SFX/"))
        {
            imp.forceToMono = true;
            s.loadType = AudioClipLoadType.DecompressOnLoad;   // short, played often: no decode delay
            s.compressionFormat = AudioCompressionFormat.ADPCM;
        }
        else
        {
            // Music and Ambience: long loops, streamed from disk.
            s.loadType = AudioClipLoadType.Streaming;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
        }
        imp.defaultSampleSettings = s;
    }
}
