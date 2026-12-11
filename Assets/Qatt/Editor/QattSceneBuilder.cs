// QattSceneBuilder.cs — builds every prefab and all four scenes of "Qatt: The Lost Colors of Asir"
// from the layout tables in the build guide (sections 7–12), wires every reference, creates the two
// Timeline cutscenes and sets File > Build Settings.
//
// Menu:      Qatt > Build All Scenes
// Batchmode: "<Unity.exe>" -batchmode -projectPath "<project>" -executeMethod QattSceneBuilder.BuildAll -logFile build.log -quit
//
// Safe to run again: scenes and prefabs are rebuilt and overwritten at the same paths (their GUIDs
// stay the same). Timeline assets and their clips are deleted and recreated (new GUIDs; the scenes that
// use them are rebuilt in the same run). Item assets are updated in place. Shape sprites, animations and the
// Arabic font asset are only created when missing.
// Every problem is logged with the prefix "[Qatt]". In batchmode the editor exits with code 1 on error.
//
// Final assets (Asset_Handoff.md): files dropped under Assets/Qatt/Art/Final and Assets/Qatt/Audio are picked up
// by name on the next run and replace the matching placeholder; anything missing keeps its placeholder or stays
// silent. Colliders, blockers, interact points and puzzle data never come from the art. The builder writes
// Assets/Qatt/ArtKeys.csv with every art key, its placeholder size in pixels, and whether a final file was found.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using RTLTMPro;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class QattSceneBuilder
{
    // ---------- Paths ----------
    const string Root = "Assets/Qatt";
    const string ScenesDir = Root + "/Scenes", PrefabsDir = Root + "/Prefabs", TimelineDir = Root + "/Timeline";
    const string FontsDir = Root + "/Fonts", ItemsDir = Root + "/Data/Items", ShapesDir = Root + "/Art/Shapes", AnimDir = Root + "/Animations";
    public const string FontFilePath = FontsDir + "/NotoNaskhArabic-Regular.ttf";
    public const string FontAssetPath = FontsDir + "/Arabic SDF.asset";
    const string LiberationPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    static readonly string[] TmpEssentialsPackages =
    {
        "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage",        // Unity 6
        "Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage", // Unity 2022.3
    };

    public static readonly string[] ScenePaths =
    {
        ScenesDir + "/MainMenu.unity",
        ScenesDir + "/Level1_Soudah.unity",
        ScenesDir + "/Level2_RijalAlmaa.unity",
        ScenesDir + "/Level3_Majlis.unity",
    };

    static readonly string[] SortingLayerNames = { "Sky", "Far", "Middle", "Main", "Characters", "Foreground" };

    // ---------- Final art and audio (Asset_Handoff.md) ----------
    const string FinalDir = QattAssetImporter.FinalArtDir, AudioRoot = QattAssetImporter.AudioDir;
    const string FinalAnimDir = AnimDir + "/Final", ArtKeysPath = Root + "/ArtKeys.csv";
    // In the delivered backgrounds the ground band starts 18 px above the bottom of a 180 px frame, and characters
    // look right with their feet about 5 px into it (13 px = 0.72 units above the bottom at 18 px per unit). The feet
    // stay at y = -2.5, so the level camera sits 1.78 units above the old center: it then shows the frame exactly,
    // from y = -3.22 to 6.78.
    const float LevelCameraY = 1.78f;
    const float TextScale = 1.15f;
    const float HalfViewWidth = 8.9f;            // half the camera width at orthographic size 5 and 16:9 (8.89), rounded up
    const float IdleFps = 3f, WalkFps = 8f;   // from the delivered timing: idle about 330 ms per frame, walk about 120 ms
    static readonly List<string> artKeys = new List<string>();
    static int finalArtUsed, audioFound, audioWanted;

    // ---------- Colors (section 7.2) ----------
    static readonly Color UiDark = Hex("#2B1D14"), Gold = Hex("#E9C46A"), Paper = Hex("#F4E4C1"), Ink = Hex("#3A2A1D");
    static readonly Color White = Color.white, SlotBrown = Hex("#4A3426"), Wood = Hex("#6B4A2E"), Trim = Hex("#F4F1EA");

    // ---------- Loaded assets and built prefabs ----------
    static readonly List<string> errors = new List<string>();
    static Sprite square, circle, triangle, diamond;
    static TMP_FontAsset font;
    static RuntimeAnimatorController characterController, sparkleController;
    static GameObject bootstrapPrefab, playerPrefab, litterPrefab, hudPrefab;
    static InventorySlot slotPrefab;
    static Button ingredientPrefab;
    static int uiLayer;

    class BuildError : Exception { public BuildError(string m) : base(m) { } }

    // =====================================================================================
    // Entry points
    // =====================================================================================

    [MenuItem("Qatt/Build All Scenes")]
    public static void BuildAllFromMenu()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("[Qatt] Stop Play mode before building the scenes."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Run();
    }

    // Batchmode entry point (-executeMethod QattSceneBuilder.BuildAll).
    public static void BuildAll()
    {
        Run();
        if (Application.isBatchMode && errors.Count > 0) EditorApplication.Exit(1);
    }

    static void Run()
    {
        errors.Clear();
        artKeys.Clear(); finalArtUsed = 0; audioFound = 0; audioWanted = 0;
        Step("Check project settings", CheckProjectSettings);
        Step("Tags, sorting layers and player settings", SetupTagsLayersAndPlayer);
        Step("Shape sprites, items and animations", RunGenerators);
        Step("TextMeshPro essentials and Arabic font", SetupFonts);
        Step("Prefabs", BuildPrefabs);
        Step("Scene MainMenu", BuildMainMenu);
        Step("Scene Level1_Soudah", BuildLevel1);
        Step("Scene Level2_RijalAlmaa", BuildLevel2);
        Step("Scene Level3_Majlis", BuildLevel3);
        Step("Build Settings", SetBuildSettings);
        Step("Art key list", WriteArtKeys);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Qatt] Final art: {finalArtUsed} file(s) used (list in {ArtKeysPath}). Audio: {audioFound} of {audioWanted} clip(s) found in {AudioRoot}; missing clips are silent.");

        if (errors.Count == 0)
            Debug.Log("[Qatt] Build All Scenes finished with no errors. Open Assets/Qatt/Scenes/MainMenu.unity and press Play.");
        else
            Debug.LogError($"[Qatt] Build All Scenes stopped with {errors.Count} error(s):\n- " + string.Join("\n- ", errors));
    }

    // Runs one step. After the first failed step the remaining steps are skipped, because they depend on it.
    static void Step(string name, Action action)
    {
        if (errors.Count > 0) return;
        try
        {
            action();
            if (errors.Count == 0) Debug.Log("[Qatt] OK: " + name);
        }
        catch (Exception e)
        {
            errors.Add($"{name}: {(e is BuildError ? e.Message : e.ToString())}");
        }
    }

    static T Need<T>(T obj, string what) where T : Object
    {
        if (obj == null) throw new BuildError("Missing " + what);
        return obj;
    }

    // =====================================================================================
    // Project setup
    // =====================================================================================

    static void CheckProjectSettings()
    {
#if !ENABLE_LEGACY_INPUT_MANAGER
        throw new BuildError("Edit > Project Settings > Player > Other Settings > Active Input Handling must be \"Both\" " +
                             "(the scripts use the classic Input class). Change it, let the editor restart, then run this again.");
#endif
    }

    static void SetupTagsLayersAndPlayer()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        var tags = tagManager.FindProperty("tags");
        bool hasWalkable = false;
        for (int i = 0; i < tags.arraySize; i++)
            if (tags.GetArrayElementAtIndex(i).stringValue == "Walkable") hasWalkable = true;
        if (!hasWalkable)
        {
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Walkable";
        }

        var layers = tagManager.FindProperty("m_SortingLayers");
        foreach (var name in SortingLayerNames)
        {
            bool exists = false;
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name) exists = true;
            if (exists) continue;
            layers.InsertArrayElementAtIndex(layers.arraySize);
            var e = layers.GetArrayElementAtIndex(layers.arraySize - 1);
            e.FindPropertyRelative("name").stringValue = name;
            e.FindPropertyRelative("uniqueID").intValue = Mathf.Abs(("Qatt" + name).GetHashCode()) | 1;
        }
        tagManager.ApplyModifiedProperties();

        // Sorting layers must be in this order (back to front) after "Default".
        int last = -1;
        foreach (var name in SortingLayerNames)
        {
            int v = SortingLayer.GetLayerValueFromName(name);
            if (v <= last)
                throw new BuildError("Sorting layers are out of order. In Project Settings > Tags and Layers drag them into the order " +
                                     string.Join(", ", SortingLayerNames) + " (after Default) and run this again.");
            last = v;
        }

        PlayerSettings.companyName = "Mohammed Ziyad";
        PlayerSettings.productName = "Qatt - The Lost Colors of Asir";
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;

        uiLayer = LayerMask.NameToLayer("UI");
        if (uiLayer < 0) uiLayer = 5;
    }

    static void RunGenerators()
    {
        foreach (var dir in new[] { ScenesDir, PrefabsDir, TimelineDir, FontsDir, ItemsDir, ShapesDir, AnimDir, FinalDir, AudioRoot }) EnsureFolder(dir);

        if (AssetDatabase.LoadAssetAtPath<Sprite>(ShapesDir + "/Diamond.png") == null) ShapeSpriteGenerator.Generate();
        square = Need(AssetDatabase.LoadAssetAtPath<Sprite>(ShapesDir + "/Square.png"), "sprite Square.png");
        circle = Need(AssetDatabase.LoadAssetAtPath<Sprite>(ShapesDir + "/Circle.png"), "sprite Circle.png");
        triangle = Need(AssetDatabase.LoadAssetAtPath<Sprite>(ShapesDir + "/Triangle.png"), "sprite Triangle.png");
        diamond = Need(AssetDatabase.LoadAssetAtPath<Sprite>(ShapesDir + "/Diamond.png"), "sprite Diamond.png");

        ItemAssetGenerator.Generate();   // updates the 9 items in place (Arabic names)
        foreach (ItemId id in Enum.GetValues(typeof(ItemId)))
            if (id != ItemId.None) Need(AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{id}.asset"), $"item asset {id}.asset");

        if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + "/Sparkle.controller") == null ||
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + "/Character.controller") == null)
            AnimationGenerator.Generate();
        characterController = Need(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + "/Character.controller"), "Character.controller");
        sparkleController = Need(AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + "/Sparkle.controller"), "Sparkle.controller");
    }

    static void SetupFonts()
    {
        var liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationPath);
        if (liberation == null)
        {
            foreach (var p in TmpEssentialsPackages)
                if (File.Exists(Path.GetFullPath(p))) { AssetDatabase.ImportPackage(Path.GetFullPath(p), false); break; }
            AssetDatabase.Refresh();
            liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationPath);
            if (liberation == null)
                throw new BuildError("TextMeshPro Essential Resources are missing. Import them with Window > TextMeshPro > " +
                                     "Import TMP Essential Resources (or wait for the import that just started), then run this again.");
        }

        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (font == null)
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>(FontFilePath);
            if (ttf == null)
                throw new BuildError($"Arabic font file not found at {FontFilePath}. Download NotoNaskhArabic-Regular.ttf " +
                                     "(guide section 16.1), put it there, and run this again.");
            font = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
            Need(font, "Arabic SDF font asset (TMP_FontAsset.CreateFontAsset returned null)");
            font.name = "Arabic SDF";
            AssetDatabase.CreateAsset(font, FontAssetPath);
            font.material.name = "Arabic SDF Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            var atlas = font.atlasTextures[0];
            atlas.name = "Arabic SDF Atlas";
            AssetDatabase.AddObjectToAsset(atlas, font);
        }
        if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
        if (!font.fallbackFontAssetTable.Contains(liberation)) font.fallbackFontAssetTable.Add(liberation);   // Latin letters
        EditorUtility.SetDirty(font);

        // The whole interface uses the Bold weight: the Regular strokes were too thin to read at game size.
        const string boldAsset = FontsDir + "/Arabic Bold SDF.asset", boldFile = FontsDir + "/NotoNaskhArabic-Bold.ttf";
        var bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(boldAsset);
        if (bold == null)
        {
            var ttfBold = AssetDatabase.LoadAssetAtPath<Font>(boldFile);
            if (ttfBold != null)
            {
                bold = TMP_FontAsset.CreateFontAsset(ttfBold, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
                bold.name = "Arabic Bold SDF";
                AssetDatabase.CreateAsset(bold, boldAsset);
                bold.material.name = "Arabic Bold SDF Material";
                AssetDatabase.AddObjectToAsset(bold.material, bold);
                var atlasBold = bold.atlasTextures[0];
                atlasBold.name = "Arabic Bold SDF Atlas";
                AssetDatabase.AddObjectToAsset(atlasBold, bold);
            }
        }
        if (bold != null)
        {
            if (bold.fallbackFontAssetTable == null) bold.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!bold.fallbackFontAssetTable.Contains(liberation)) bold.fallbackFontAssetTable.Add(liberation);
            EditorUtility.SetDirty(bold);
            font = bold;
        }
        AssetDatabase.SaveAssets();
    }

    static void SetBuildSettings()
    {
        EditorBuildSettings.scenes = Array.ConvertAll(ScenePaths, s => new EditorBuildSettingsScene(s, true));
    }

    // =====================================================================================
    // Prefabs (section 7)
    // =====================================================================================

    static void BuildPrefabs()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);   // scratch scene for prefab roots

        slotPrefab = SavePrefab(BuildInventorySlot(), "InventorySlot").GetComponent<InventorySlot>();
        ingredientPrefab = SavePrefab(BuildIngredientButton(), "IngredientButton").GetComponent<Button>();
        bootstrapPrefab = SavePrefab(BuildBootstrap(), "Bootstrap");
        playerPrefab = SavePrefab(BuildPlayer(), "Player");
        litterPrefab = SavePrefab(BuildLitter(), "Litter");
        hudPrefab = SavePrefab(BuildHud(), "HUD");
    }

    static GameObject SavePrefab(GameObject temp, string name)
    {
        string path = $"{PrefabsDir}/{name}.prefab";
        var asset = PrefabUtility.SaveAsPrefabAsset(temp, path, out bool ok);
        Object.DestroyImmediate(temp);
        if (!ok || asset == null) throw new BuildError("Could not save prefab " + path);
        return asset;
    }

    static GameObject BuildBootstrap()
    {
        var root = new GameObject("Bootstrap");
        var gm = root.AddComponent<GameManager>();
        foreach (ItemId id in Enum.GetValues(typeof(ItemId)))
            if (id != ItemId.None) gm.itemDatabase.Add(AssetDatabase.LoadAssetAtPath<ItemData>($"{ItemsDir}/{id}.asset"));

        var audio = root.AddComponent<AudioManager>();
        audio.music = new GameObject("Music").AddComponent<AudioSource>();
        audio.music.transform.SetParent(root.transform, false);
        audio.music.loop = true; audio.music.playOnAwake = false;
        audio.ambience = new GameObject("Ambience").AddComponent<AudioSource>();
        audio.ambience.transform.SetParent(root.transform, false);
        audio.ambience.loop = true; audio.ambience.playOnAwake = false;
        audio.sfx = new GameObject("Sfx").AddComponent<AudioSource>();
        audio.sfx.transform.SetParent(root.transform, false);
        audio.sfx.playOnAwake = false;
        audio.menuMusic = Clip("Music/Menu");
        audio.pickup = Clip("SFX/Pickup"); audio.chime = Clip("SFX/Chime"); audio.wrong = Clip("SFX/Wrong"); audio.click = Clip("SFX/Click");
        audio.colorMade = Clip("SFX/ColorMade"); audio.muralRestored = Clip("SFX/MuralRestored");
        audio.levelComplete = Clip("SFX/LevelComplete"); audio.footstep = Clip("SFX/Footstep");
        audio.jump = Clip("SFX/Jump"); audio.baboon = Clip("SFX/Baboon"); audio.water = Clip("SFX/Water");
        audio.brush = Clip("SFX/Brush"); audio.rockfall = Clip("SFX/Rockfall");
        audio.music.volume = 0.6f; audio.ambience.volume = 0.5f;   // the music sits under the sound effects

        // Loading screen (lab 4 task). Its own canvas, drawn above everything (sort order 100).
        var loader = root.AddComponent<SceneLoader>();
        var canvas = NewCanvas("LoadingCanvas", root.transform, 100);
        var panel = Fill(Rect("LoadingPanel", canvas.transform));
        Img(panel, UiDark);
        Label(panel, "Title", Strings.Loading, 48, Gold, TextAlignmentOptions.Center, Center, new Vector2(0, 90), new Vector2(900, 70), true);

        var bar = Place(Rect("Progress", panel), Center, Vector2.zero, new Vector2(800, 24));
        Img(Fill(Rect("Background", bar)), new Color(1f, 1f, 1f, 0.15f), null, false);
        var fill = Fill(Rect("Fill", Fill(Rect("Fill Area", bar))));
        Img(fill, Gold, null, false);
        var slider = bar.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.direction = Slider.Direction.RightToLeft;   // fills from the right, like Arabic text
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0f;
        slider.interactable = false;
        slider.transition = Selectable.Transition.None;

        loader.loadingPanel = panel.gameObject;
        loader.progressBar = slider;
        loader.tipText = Label(panel, "Tip", "", 26, White, TextAlignmentOptions.Center, Center, new Vector2(0, -90), new Vector2(1000, 90));
        loader.tips = (string[])Strings.LoadingTips.Clone();
        panel.gameObject.SetActive(false);
        return root;
    }

    static GameObject BuildPlayer()
    {
        var root = Character("Player", "Rafeef", new Vector3(0f, -2.5f, 0f), null, RafeefParts(), Vector3.one, out Transform visual);
        var pc = root.AddComponent<PlayerController>();
        pc.speed = 4f;
        pc.visual = visual.Find("Body");   // flip Body, not Visual: the Idle/Walk clips write Visual's whole scale
        pc.animator = root.GetComponent<Animator>();
        var art = visual.Find("Body/FinalArt");
        if (art)
        {
            pc.artRenderer = art.GetComponent<SpriteRenderer>();
            pc.jumpFrames = FinalFrames("Characters/Rafeef/Jump");
            pc.pickupFrames = FinalFrames("Characters/Rafeef/Pickup");
            pc.branchFrames = FinalFrames("Characters/Rafeef/UseBranch");
            pc.handOverFrames = FinalFrames("Characters/Rafeef/HandOver");
            pc.mixFrames = FinalFrames("Characters/Rafeef/Mix");
        }
        return root;
    }

    static GameObject BuildLitter()
    {
        var root = new GameObject("Litter");
        var col = root.AddComponent<BoxCollider2D>();
        col.isTrigger = true; col.size = new Vector2(0.6f, 0.6f); col.offset = new Vector2(0f, 0.15f);
        root.AddComponent<LitterPickup>();
        Shape("Can", square, Hex("#7A8FA3"), new Vector2(0f, 0.1f), new Vector2(0.3f, 0.2f), "Main", 8, root.transform, 12f, true);
        ObjectArt(root.transform, "Shared/Litter");
        return root;
    }

    static GameObject BuildInventorySlot()
    {
        var root = UIRoot("InventorySlot", new Vector2(80, 80));
        var frame = Img(root, SlotBrown);
        var slot = root.gameObject.AddComponent<InventorySlot>();
        slot.frame = frame;
        if (UiSprite("slot_0") && UiSprite("slot_2"))
        {
            frame.sprite = UiSprite("slot_0"); frame.type = Image.Type.Sliced; frame.color = Color.white;
            slot.normalFrame = UiSprite("slot_0"); slot.selectedFrame = UiSprite("slot_2");
            finalArtUsed++;
        }
        slot.button = root.gameObject.AddComponent<Button>();
        slot.button.targetGraphic = frame;
        slot.icon = Img(Place(Rect("Icon", root), Center, new Vector2(0, 8), new Vector2(52, 52)), White, circle, false);
        slot.label = Label(root, "Label", "", 14, White, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0, 2), new Vector2(80, 20));
        return root.gameObject;
    }

    static GameObject BuildIngredientButton()
    {
        var root = UIRoot("IngredientButton", new Vector2(140, 140));
        var bg = Img(root, SlotBrown);
        if (UiSprite("slot_0")) { bg.sprite = UiSprite("slot_0"); bg.type = Image.Type.Sliced; bg.color = Color.white; }
        var b = root.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        Img(Place(Rect("Icon", root), Center, new Vector2(0, 15), new Vector2(80, 80)), White, circle, false);
        Label(root, "Label", "", 20, White, TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0, 6), new Vector2(130, 30));
        return root.gameObject;
    }

    // HUD canvas (section 7.8), mirrored for right-to-left: level panel top-right, color bar top-left.
    static GameObject BuildHud()
    {
        var canvas = NewCanvas("HUD", null, 10);
        var t = canvas.transform;
        var go = canvas.gameObject;
        var dialog = go.AddComponent<DialogUI>();
        var notebook = go.AddComponent<NotebookUI>();
        var mixing = go.AddComponent<MixingUI>();
        var palette = go.AddComponent<PaletteUI>();
        var pause = go.AddComponent<PauseMenu>();
        go.AddComponent<MenuFocus>().frameSprite = FinalSprite("Highlight/square");

        // Level panel (top-right): "المرحلة 1" + title. LevelManager fills both.
        var lp = Place(Rect("LevelPanel", t), TopRight, new Vector2(-20, -18), new Vector2(440, 84));
        Panel(lp, 0.9f, false, false);
        Label(lp, "LevelLabel", Strings.LevelLabel(1), 18, Gold, TextAlignmentOptions.Right, TopRight, new Vector2(-44, -10), new Vector2(340, 28));
        Label(lp, "LevelTitle", "", 26, White, TextAlignmentOptions.Right, TopRight, new Vector2(-44, -38), new Vector2(340, 40), true);

        // Color bar (top-left): label on the right, Red first from the right, count on the left.
        // 420 wide: title (12 + 90) + gap + 5 rings (220) + count (8 + 80) need about 418; at 380 the count overlapped the last ring.
        var cb = Place(Rect("ColorBar", t), TopLeft, new Vector2(20, -18), new Vector2(500, 84));
        Panel(cb, 0.9f, false, false);
        var colorBar = cb.gameObject.AddComponent<ColorBarUI>();
        Label(cb, "Title", Strings.Colors, 20, White, TextAlignmentOptions.Right, new Vector2(1f, 0.5f), new Vector2(-40, 0), new Vector2(110, 44));
        for (int i = 0; i < 5; i++)
        {
            var ring = Place(Rect("Color_" + (PigmentColor)i, cb), new Vector2(1f, 0.5f), new Vector2(-170 - i * 44, 0), new Vector2(40, 40));
            Img(ring, WithAlpha(White, 0.6f), circle, false);
            colorBar.slots[i] = Img(Place(Rect("Fill", ring), Center, Vector2.zero, new Vector2(34, 34)), White, circle, false);
        }
        colorBar.countText = Label(cb, "Count", Strings.ColorCount(0), 22, Gold, TextAlignmentOptions.Center, new Vector2(0f, 0.5f), new Vector2(30, 0), new Vector2(96, 44));

        Btn(t, "PauseButton", Strings.PauseSymbol, TopLeft, new Vector2(20, -112), new Vector2(60, 60), WithAlpha(UiDark, 0.85f), Gold, 28, pause.Toggle);

        // Inventory bar (bottom-center). Notebook and Hint buttons on the left end, slots fill from the right.
        // At the top of the screen: the ground band of the delivered backgrounds is at the bottom, and a bar there hid
        // the items lying on the ground.
        var inv = Place(Rect("InventoryBar", t), TopCenter, new Vector2(0, -18), new Vector2(840, 100));
        Panel(inv, 0.92f);
        var invUI = inv.gameObject.AddComponent<InventoryUI>();
        var slots = Rect("Slots", inv);
        slots.anchorMin = Vector2.zero; slots.anchorMax = Vector2.one; slots.offsetMin = new Vector2(240, 0); slots.offsetMax = Vector2.zero;
        Row(slots, 12, TextAnchor.MiddleRight);
        invUI.slotParent = slots;
        invUI.slotPrefab = slotPrefab;
        Btn(inv, "Notebook", Strings.Notebook, new Vector2(0f, 0.5f), new Vector2(14, 0), new Vector2(110, 70), Gold, Ink, 24, notebook.Open);
        var hint = Btn(inv, "Hint", Strings.Hint, new Vector2(0f, 0.5f), new Vector2(134, 0), new Vector2(90, 70), Gold, Ink, 24, notebook.Open);
        UnityEventTools.AddPersistentListener(hint.onClick, notebook.NextHint);   // Hint = open the notebook + reveal the next hint

        // Palette (bottom-center, replaces the inventory bar while painting).
        var pal = Place(Rect("PalettePanel", t), BottomCenter, new Vector2(0, 20), new Vector2(800, 110));
        Panel(pal, 0.95f);
        var colors = Rect("Colors", pal);
        colors.anchorMin = Vector2.zero; colors.anchorMax = Vector2.one; colors.offsetMin = new Vector2(140, 0); colors.offsetMax = new Vector2(-10, 0);
        Row(colors, 18, TextAnchor.MiddleRight);
        for (int i = 0; i < 5; i++)
        {
            var slot = UIRoot("Slot_" + (PigmentColor)i, new Vector2(96, 96));
            slot.SetParent(colors, false);
            palette.selectionRings[i] = Img(Fill(Rect("Ring", slot)), Gold, circle, false);
            var cbt = Place(Rect("Color", slot), Center, Vector2.zero, new Vector2(80, 80));
            var img = Img(cbt, Pigments.ToColor((PigmentColor)i), circle);
            palette.colorButtons[i] = cbt.gameObject.AddComponent<Button>();
            palette.colorButtons[i].targetGraphic = img;
        }
        Btn(pal, "Back", Strings.Back, new Vector2(0f, 0.5f), new Vector2(14, 0), new Vector2(110, 70), Gold, Ink, 24, palette.Back);
        palette.panel = pal.gameObject;
        palette.hideWhileOpen = inv.gameObject;

        // Mixing bowl panel (center).
        var mix = Place(Rect("MixingPanel", t), Center, Vector2.zero, new Vector2(1000, 520));
        Panel(mix, 1f);
        Label(mix, "Title", Strings.MixingTitle, 36, Gold, TextAlignmentOptions.Center, TopCenter, new Vector2(0, -20), new Vector2(900, 50), true);
        var ingredients = Place(Rect("Ingredients", mix), TopCenter, new Vector2(0, -85), new Vector2(900, 150));
        Row(ingredients, 16, TextAnchor.MiddleCenter);
        mixing.panel = mix.gameObject;
        mixing.ingredientButtonParent = ingredients;
        mixing.ingredientButtonPrefab = ingredientPrefab;
        mixing.sequenceText = Label(mix, "Sequence", Strings.BowlEmptyLabel, 28, White, TextAlignmentOptions.Center, TopCenter, new Vector2(0, -250), new Vector2(900, 50));
        mixing.resultText = Label(mix, "Result", "", 26, Gold, TextAlignmentOptions.Center, TopCenter, new Vector2(0, -310), new Vector2(900, 80), false, true);
        Btn(mix, "Mix", Strings.Mix, new Vector2(1f, 0f), new Vector2(-40, 30), new Vector2(220, 70), Gold, Ink, 28, mixing.Mix);
        Btn(mix, "EmptyBowl", Strings.EmptyBowl, BottomCenter, new Vector2(0, 30), new Vector2(220, 70), Gold, Ink, 28, mixing.ClearBowl, "Clear");
        Btn(mix, "Close", Strings.Close, new Vector2(0f, 0f), new Vector2(40, 30), new Vector2(220, 70), Gold, Ink, 28, mixing.Close);

        // Grandmother's notebook (center, drawn above the mixing panel so it can be read while mixing).
        var nb = Place(Rect("NotebookPanel", t), Center, Vector2.zero, new Vector2(1000, 640));
        Panel(nb, 1f, true);
        Label(nb, "Title", Strings.NotebookTitle, 38, Ink, TextAlignmentOptions.Center, TopCenter, new Vector2(0, -20), new Vector2(900, 54), true);
        notebook.panel = nb.gameObject;
        notebook.recipesText = Label(nb, "Recipes", Strings.NotebookRecipes, 26, Ink, TextAlignmentOptions.TopRight, TopCenter, new Vector2(0, -90), new Vector2(900, 250), false, true);
        notebook.hintText = Label(nb, "Hint", Strings.HintPrompt, 24, Hex("#7A3B12"), TextAlignmentOptions.TopRight, TopCenter, new Vector2(0, -360), new Vector2(900, 150), false, true);
        Btn(nb, "NextHint", Strings.NextHint, new Vector2(1f, 0f), new Vector2(-40, 30), new Vector2(240, 70), Gold, Ink, 28, notebook.NextHint);
        Btn(nb, "Close", Strings.Close, new Vector2(0f, 0f), new Vector2(40, 30), new Vector2(240, 70), Gold, Ink, 28, notebook.Close);

        // Dialog: a full-screen transparent button (any click continues) holding the dialog box.
        var dp = Fill(Rect("DialogPanel", t));
        var catcher = Img(dp, new Color(0f, 0f, 0f, 0f));
        var next = dp.gameObject.AddComponent<Button>();
        next.targetGraphic = catcher;
        next.transition = Selectable.Transition.None;
        UnityEventTools.AddPersistentListener(next.onClick, dialog.Next);
        // The box is sized to its text by DialogUI.Fit (largest width 1000), so it is never bigger than needed.
        // Top of the screen, under the inventory bar: the characters and the objects stay visible while they talk.
        var box = Place(Rect("DialogBox", dp), TopCenter, new Vector2(0, -135), new Vector2(700, 160));
        box.pivot = new Vector2(0.5f, 1f);
        Panel(box, 1f, true);
        dialog.panel = dp.gameObject;
        dialog.box = box;
        dialog.speakerText = Label(box, "Speaker", "", 24, Ink, TextAlignmentOptions.Right, TopRight, new Vector2(-30, -18), new Vector2(400, 44), true);
        dialog.bodyText = Label(box, "Body", "", 28, Ink, TextAlignmentOptions.TopRight, TopRight, new Vector2(-30, -66), new Vector2(640, 80), true);
        dialog.hintText = Label(box, "Continue", Strings.ClickToContinue, 15, Hex("#6A5A4A"), TextAlignmentOptions.Left, new Vector2(0f, 0f), new Vector2(26, 12), new Vector2(330, 30));

        // Level complete (LevelManager wires the button and the message per level).
        var lc = Fill(Rect("LevelCompletePanel", t));
        Img(lc, new Color(0f, 0f, 0f, 0.6f));
        var lcBox = Place(Rect("Box", lc), Center, Vector2.zero, new Vector2(800, 400));
        Panel(lcBox, 1f);
        Label(lcBox, "Title", Strings.LevelComplete, 48, Gold, TextAlignmentOptions.Center, TopCenter, new Vector2(0, -24), new Vector2(760, 64), true);
        Label(lcBox, "Message", "", 24, White, TextAlignmentOptions.Center, Center, new Vector2(0, 10), new Vector2(720, 170), false, true);
        // Two choices: go on to the next level, or stay and explore the finished one.
        Btn(lcBox, "ContinueButton", Strings.NextLevel, BottomCenter, new Vector2(190, 28), new Vector2(340, 70), Gold, Ink, 28, null, "Next");
        Btn(lcBox, "ExploreButton", Strings.KeepExploring, BottomCenter, new Vector2(-190, 28), new Vector2(340, 70), Hex("#C9A77A"), Ink, 28, null, "Keep");

        // Pause (Esc or the II button).
        var pp = Fill(Rect("PausePanel", t));
        Img(pp, new Color(0f, 0f, 0f, 0.6f));
        var settings = BuildSettings(t);   // drawn above the pause panel (created after it would be wrong, so it is moved last below)
        var ppBox = Place(Rect("Box", pp), Center, Vector2.zero, new Vector2(600, 510));
        Panel(ppBox, 1f);
        Label(ppBox, "Title", Strings.Paused, 44, Gold, TextAlignmentOptions.Center, TopCenter, new Vector2(0, -24), new Vector2(560, 60), true);
        Btn(ppBox, "Resume", Strings.Resume, TopCenter, new Vector2(0, -120), new Vector2(360, 70), Gold, Ink, 28, pause.Toggle);
        Btn(ppBox, "Settings", Strings.Settings, TopCenter, new Vector2(0, -210), new Vector2(360, 70), Gold, Ink, 28, settings.Open);
        Btn(ppBox, "MainMenu", Strings.MainMenu, TopCenter, new Vector2(0, -300), new Vector2(360, 70), Gold, Ink, 28, pause.ToMainMenu);
        Btn(ppBox, "Quit", Strings.Quit, TopCenter, new Vector2(0, -390), new Vector2(360, 70), Gold, Ink, 28, pause.Quit);
        pause.panel = pp.gameObject;
        settings.panel.transform.SetAsLastSibling();   // above the pause panel

        foreach (var p in new[] { pal, mix, nb, dp, lc, pp, (RectTransform)settings.panel.transform }) p.gameObject.SetActive(false);
        return go;
    }

    // =====================================================================================
    // Scene: MainMenu (section 8)
    // =====================================================================================

    static void BuildMainMenu()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        NewCamera(Hex("#2B1D14"), 0f, false);
        Instance(bootstrapPrefab, null);
        NewEventSystem();

        var canvas = NewCanvas("Canvas", null, 0);
        var t = canvas.transform;
        var menuFocus = canvas.gameObject.AddComponent<MenuFocus>();
        menuFocus.frameSprite = FinalSprite("Highlight/square"); menuFocus.canvasButtonsAreMenu = true;
        Color[] band = { Hex("#C0392B"), Hex("#F1C40F"), Hex("#27AE60"), Hex("#2C3E9E"), Hex("#1F1F1F") };
        for (int i = 0; i < 24; i++)
        {
            foreach (var top in new[] { true, false })
            {
                var tri = Rect((top ? "TopTriangle_" : "BottomTriangle_") + i, t);
                tri.anchorMin = tri.anchorMax = new Vector2(0f, top ? 1f : 0f);
                tri.pivot = new Vector2(0.5f, 0.5f);
                tri.anchoredPosition = new Vector2(40 + i * 80, top ? -40 : 40);
                tri.sizeDelta = new Vector2(80, 80);
                tri.localRotation = Quaternion.Euler(0f, 0f, 180f);
                Img(tri, band[i % band.Length], triangle, false);
            }
        }

        var logo = UiSprite("logo");
        if (logo)
        {
            // The delivered pixel logo replaces the title text (the Arabic word is drawn in it).
            var lr = Place(Rect("Title", t), Center, new Vector2(0, 275), new Vector2(67 * 4.4f, 47 * 4.4f));
            Img(lr, White, logo, false).preserveAspect = true;
            finalArtUsed++;
        }
        else Label(t, "Title", Strings.GameTitle, 120, Gold, TextAlignmentOptions.Center, Center, new Vector2(0, 260), new Vector2(1200, 160), true);
        Label(t, "Subtitle", Strings.GameSubtitle, 48, White, TextAlignmentOptions.Center, Center, new Vector2(0, 150), new Vector2(1200, 70));

        var menu = new GameObject("MainMenu").AddComponent<MainMenuUI>();
        menu.firstLevel = "Level1_Soudah";
        Btn(t, "NewGame", Strings.NewGame, Center, new Vector2(0, 20), new Vector2(360, 70), Gold, Ink, 32, menu.NewGame);
        menu.continueButton = Btn(t, "Continue", Strings.Continue, Center, new Vector2(0, -70), new Vector2(360, 70), Gold, Ink, 32, menu.Continue);
        var menuSettings = BuildSettings(t);
        Btn(t, "Settings", Strings.Settings, Center, new Vector2(0, -160), new Vector2(360, 70), Gold, Ink, 32, menuSettings.Open);
        Btn(t, "About", Strings.About, Center, new Vector2(0, -250), new Vector2(360, 70), Gold, Ink, 32, menu.ShowAbout);
        Btn(t, "Quit", Strings.Quit, Center, new Vector2(0, -340), new Vector2(360, 70), Gold, Ink, 32, menu.Quit);

        var about = Place(Rect("AboutPanel", t), Center, Vector2.zero, new Vector2(1000, 520));
        Panel(about, 1f, true);
        Label(about, "Text", Strings.AboutText, 28, Ink, TextAlignmentOptions.TopRight, TopCenter, new Vector2(0, -40), new Vector2(900, 340), false, true);
        Btn(about, "Close", Strings.Close, BottomCenter, new Vector2(0, 30), new Vector2(260, 70), Gold, Ink, 28, menu.HideAbout);
        menu.aboutPanel = about.gameObject;
        about.gameObject.SetActive(false);
        menuSettings.panel.transform.SetAsLastSibling();   // above the buttons and the about panel
        menuSettings.panel.SetActive(false);

        Save(scene, ScenePaths[0]);
    }

    // =====================================================================================
    // Shared level scaffolding
    // =====================================================================================

    class Level
    {
        public UnityEngine.SceneManagement.Scene scene;
        public Transform env, world;
        public GameObject hud, player;
        public LevelManager manager;
        public float camMin, camMax;
        public MixingUI mixing;
        public PaletteUI palette;
    }

    static Level NewLevel(string cameraHex, float playerX, float playerMin, float playerMax, float camMin, float camMax,
                          int number, string title, string next, string[] intro, string[] hints, string complete,
                          PigmentColor[] levelColors, string completeButton)
    {
        var L = new Level { scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single) };
        var cam = NewCamera(Hex(cameraHex), Mathf.Clamp(playerX, camMin, camMax), true);
        Instance(bootstrapPrefab, null);
        NewEventSystem();
        L.env = new GameObject("Environment").transform;
        L.world = new GameObject("Interactables").transform;

        L.player = Instance(playerPrefab, null);
        L.player.transform.position = new Vector3(playerX, -2.5f, 0f);
        var pc = L.player.GetComponent<PlayerController>();
        pc.minX = playerMin; pc.maxX = playerMax;
        Record(L.player.transform); Record(pc);

        var follow = cam.GetComponent<CameraFollow>();
        follow.target = L.player.transform; follow.minX = camMin; follow.maxX = camMax;

        L.hud = Instance(hudPrefab, null);
        L.mixing = L.hud.GetComponent<MixingUI>();
        L.palette = L.hud.GetComponent<PaletteUI>();
        L.mixing.recipes = RecipesFor(levelColors);
        Record(L.mixing);

        var lm = new GameObject("LevelManager").AddComponent<LevelManager>();
        lm.levelNumber = number; lm.levelTitle = title; lm.nextScene = next;
        lm.music = Clip($"Music/Level{number}");
        lm.ambience = Clip($"Ambience/Level{number}");
        L.camMin = camMin; L.camMax = camMax;
        lm.introSpeaker = Strings.Rafeef; lm.introLines = (string[])intro.Clone();
        lm.hints = (string[])hints.Clone(); lm.completeMessage = complete;
        lm.levelLabel = Find<TMP_Text>(L.hud, "LevelPanel/LevelLabel");
        lm.levelTitleText = Find<TMP_Text>(L.hud, "LevelPanel/LevelTitle");
        lm.levelCompletePanel = Find<Transform>(L.hud, "LevelCompletePanel").gameObject;
        lm.levelCompleteText = Find<TMP_Text>(L.hud, "LevelCompletePanel/Box/Message");
        var continueButton = Find<Button>(L.hud, "LevelCompletePanel/Box/ContinueButton");
        UnityEventTools.AddPersistentListener(continueButton.onClick, lm.GoNext);
        Record(continueButton);
        var continueLabel = Find<TMP_Text>(L.hud, "LevelCompletePanel/Box/ContinueButton/Label");
        Txt.Set(continueLabel, completeButton);
        Record(continueLabel);
        var exploreButton = Find<Button>(L.hud, "LevelCompletePanel/Box/ExploreButton");
        UnityEventTools.AddPersistentListener(exploreButton.onClick, lm.KeepExploring);
        Record(exploreButton);
        L.manager = lm;
        return L;
    }

    static Recipe[] RecipesFor(PigmentColor[] levelColors)
    {
        var all = new Dictionary<PigmentColor, ItemId[]>
        {
            { PigmentColor.Red,    new[] { ItemId.Ochre,    ItemId.Water, ItemId.Gum } },
            { PigmentColor.Black,  new[] { ItemId.Charcoal, ItemId.Gum,   ItemId.Water } },
            { PigmentColor.Yellow, new[] { ItemId.Turmeric, ItemId.Water, ItemId.Gum } },
            { PigmentColor.Blue,   new[] { ItemId.Indigo,   ItemId.Gum,   ItemId.Water } },
            { PigmentColor.Green,  new[] { ItemId.Alfalfa,  ItemId.Water, ItemId.Gum } },
        };
        return Array.ConvertAll(levelColors, c => new Recipe { result = c, steps = all[c] });
    }

    static void OutdoorBackdrop(Level L, string groundHex, Vector2 sunPos, string sunHex, bool junipers)
    {
        var e = L.env;
        Shape("SkyBand", square, Hex("#CFE0E6"), new Vector2(8, -1), new Vector2(60, 6), "Sky", 0, e);
        AddParallax(Shape("Sun", circle, Hex(sunHex), sunPos, new Vector2(1.6f, 1.6f), "Sky", 1, e), 0.95f);
        float[] mx = { -8, -1, 6, 13, 20, 27 };
        float[] mVary = { 1f, 1.15f, 0.85f, 1.2f, 0.9f, 1.05f };
        for (int i = 0; i < mx.Length; i++)
            AddParallax(Shape("FarMountain_" + i, triangle, Hex("#8FA3A8"), new Vector2(mx[i], 0.5f), new Vector2(9 * mVary[i], 6 * mVary[i]), "Far", 0, e), 0.8f);
        float[] hx = { -6, 2, 10, 18, 26 };
        for (int i = 0; i < hx.Length; i++)
            AddParallax(Shape("Hill_" + i, circle, Hex("#6F8A6A"), new Vector2(hx[i], -2.8f), new Vector2(12, 4), "Middle", 0, e), 0.4f);
        if (junipers)
            for (int i = 0; i < 14; i++)
            {
                float x = -10f + i * 36f / 13f;
                float w = 1.2f + (i % 3) * 0.3f, h = 2.5f + (i % 4) * 0.33f;
                var tree = new GameObject("Juniper_" + i).transform;
                tree.SetParent(e, false);
                Shape("Trunk", square, Hex("#5A3E2B"), new Vector2(x, -2.4f), new Vector2(0.15f, 0.5f), "Middle", 1, tree);
                Shape("Crown", triangle, Hex("#3F5F3C"), new Vector2(x, -2.15f + h / 2f), new Vector2(w, h), "Middle", 2, tree);
                AddParallax(tree.gameObject, 0.4f);
            }
        var ground = Shape("Ground", square, Hex(groundHex), new Vector2(8, -4.5f), new Vector2(40, 4), "Main", 0, e);
        ground.AddComponent<BoxCollider2D>();      // not a trigger: the fig and the rocks land on it
        ground.tag = "Walkable";
        Shape("GroundDark", square, Hex("#A17A51"), new Vector2(8, -5.5f), new Vector2(40, 2), "Main", 1, e);
        for (int i = 0; i < 10; i++)
            Shape("Grass_" + i, triangle, Hex("#4F7A47"), new Vector2(-9f + i * 3.7f, -2.6f), new Vector2(0.4f, 0.5f), "Foreground", 0, e);
    }

    // =====================================================================================
    // Scene: Level1_Soudah (section 9)
    // =====================================================================================

    static void BuildLevel1()
    {
        var L = NewLevel("#7FB3D6", -8f, -9.5f, 28.5f, -1.1f, 19.6f, 1, Strings.L1.Title, "Level2_RijalAlmaa",
                         Strings.L1.Intro, Strings.L1.Hints, Strings.L1.Complete,
                         new[] { PigmentColor.Red, PigmentColor.Black }, Strings.NextLevel);
        OutdoorBackdrop(L, "#B48A5E", new Vector2(6, 3.4f), "#FFF4D6", true);
        AddParallax(Shape("Fog", square, new Color(1f, 1f, 1f, 0.18f), new Vector2(8, 0), new Vector2(44, 10), "Foreground", 1, L.env), 0.2f);
        var w = L.world;

        Litter(-5f, w); Litter(6f, w); Litter(18.3f, w);

        Npc("Hamdan", Strings.Hamdan, -3f, w, HamdanParts(), Vector3.one,
            Strings.L1.HamdanIntro, Strings.L1.HamdanRepeat, Strings.L1.HamdanThanks, ItemId.None, ItemId.Water);

        var branch = Pickup("Branch", ItemId.Branch, Strings.L1.Branch, new Vector2(0f, -2.35f), w);
        Shape("Visual", square, Hex("#7A5230"), Vector2.zero, new Vector2(1.2f, 0.12f), "Main", 6, branch.transform, 10f, true);

        // Acacia tree is scenery; only the gum drops on its trunk are picked up.
        Tree("AcaciaTree", 3f, "#5E7F45", w);
        var gum = Pickup("Gum", ItemId.Gum, Strings.L1.Gum, new Vector2(3f, -1.28f), w);   // on the acacia trunk (1.222 units above its base)
        Shape("Drop1", circle, Hex("#E8C77A"), new Vector2(0.05f, 0.25f), new Vector2(0.18f, 0.18f), "Main", 7, gum.transform, 0f, true);
        Shape("Drop2", circle, Hex("#E8C77A"), new Vector2(-0.05f, -0.15f), new Vector2(0.15f, 0.15f), "Main", 7, gum.transform, 0f, true);

        // Fig tree and baboon (lab 5: Rigidbody2D).
        var figTreeGo = Tree("FigTree", 7f, "#3F6B3A", w);
        var figCol = figTreeGo.AddComponent<BoxCollider2D>();
        figCol.isTrigger = true; figCol.size = new Vector2(2.5f, 3.2f); figCol.offset = new Vector2(0f, 1.0f);
        var figTree = figTreeGo.AddComponent<FigTree>();
        var fig = Shape("Fig", circle, Hex("#6D2E5B"), new Vector2(7.6f, 0.3f), new Vector2(0.35f, 0.35f), "Main", 6, figTreeGo.transform);
        var figBody = fig.AddComponent<Rigidbody2D>();
        figBody.bodyType = RigidbodyType2D.Kinematic;
        fig.AddComponent<CircleCollider2D>().radius = 0.5f;

        var baboonGo = Character("Baboon", "Baboon", new Vector3(10f, -2.5f, 0f), w, BaboonParts(), new Vector3(-1f, 1f, 1f), out Transform baboonVisual);
        var bCol = baboonGo.AddComponent<BoxCollider2D>();
        bCol.isTrigger = true; bCol.size = new Vector2(1.2f, 1f); bCol.offset = new Vector2(0f, 0.5f);
        var blocker = baboonGo.AddComponent<PathBlocker>();
        blocker.stopDistance = 1.3f;
        var look = baboonGo.AddComponent<Inspectable>();
        look.displayName = Strings.Baboon; look.speaker = Strings.Rafeef; look.lines = (string[])Strings.L1.BaboonLook.Clone();
        look.interactPoint = Point(baboonGo.transform, -1.6f);   // in front of the blocker (10 - 1.3 = 8.7), so it can be reached
        var baboon = baboonGo.AddComponent<Baboon>();
        baboon.speed = 3f; baboon.blocker = blocker; baboon.inspectable = look; baboon.animator = baboonGo.GetComponent<Animator>();
        baboon.visual = baboonVisual.Find("Body");   // faces left (towards Rafeef) until it follows the fig
        figTree.fig = figBody; figTree.baboon = baboon;

        var campfire = new GameObject("Campfire").transform;
        campfire.SetParent(w, false);
        for (int i = 0; i < 6; i++)
            Shape("Stone_" + i, circle, Hex("#8A8A8A"), new Vector2(11.4f + i * 0.24f, -2.45f), new Vector2(0.22f, 0.16f), "Main", 5, campfire);
        var charcoal = Pickup("Charcoal", ItemId.Charcoal, Strings.L1.Charcoal, new Vector2(12f, -2.3f), w);
        Shape("Coal1", diamond, Hex("#1F1F1F"), new Vector2(-0.2f, 0f), new Vector2(0.25f, 0.25f), "Main", 6, charcoal.transform, 0f, true);
        Shape("Coal2", diamond, Hex("#2B2B2B"), new Vector2(0.15f, 0.05f), new Vector2(0.3f, 0.3f), "Main", 6, charcoal.transform, 0f, true);

        // Rockfall (lab 5: Rigidbody2D + collision). The player uses the branch from x = 13, in front of the blocker at 15 - 1.8.
        var rockGo = new GameObject("Rockfall");
        rockGo.transform.SetParent(w, false);
        rockGo.transform.position = new Vector3(15f, -1f, 0f);
        var rockCol = rockGo.AddComponent<BoxCollider2D>();
        rockCol.isTrigger = true; rockCol.size = new Vector2(3f, 3f);
        var rockfall = rockGo.AddComponent<RockfallPuzzle>();
        rockfall.requiredItem = ItemId.Branch; rockfall.push = new Vector2(4f, 3f);
        rockfall.interactPoint = Point(rockGo.transform, -2f);
        var rockBlocker = new GameObject("PathBlocker").AddComponent<PathBlocker>();
        rockBlocker.transform.SetParent(rockGo.transform, false);
        rockBlocker.stopDistance = 1.8f;
        rockfall.blocker = rockBlocker;
        // The four delivered rocks, placed as in the delivered pile (rockfall_pile_50x36): sizes 22x20, 18x17, 20x18, 16x15 px.
        // Each placeholder circle sits so that its bottom is where the rock's bottom row goes.
        float[] rs = { 22f / 18f, 18f / 18f, 20f / 18f, 16f / 18f };
        float[] rbx = { 14.222f, 14.889f, 15.833f, 15.0f };
        float[] rby = { -2.5f, -1.444f, -2.5f, -2.5f };
        int[] rorder = { 7, 6, 8, 5 };
        Vector2[] rp = new Vector2[4];
        for (int i = 0; i < 4; i++) rp[i] = new Vector2(rbx[i], rby[i] + rs[i] / 2f);
        rockfall.rocks = new Rigidbody2D[4];
        for (int i = 0; i < 4; i++)
        {
            var rock = Shape("Rock_" + i, circle, Hex("#8A8A8A"), rp[i], new Vector2(rs[i], rs[i]), "Main", rorder[i], rockGo.transform);
            rockfall.rocks[i] = rock.AddComponent<Rigidbody2D>();
            rockfall.rocks[i].bodyType = RigidbodyType2D.Kinematic;
            rock.AddComponent<CircleCollider2D>().radius = 0.5f;
        }

        Sign("Sign", 12.6f, Strings.L1.Sign, w);   // after the baboon, at the coal, just before the rocks
        ExitSign(27.6f, w);

        var ochre = Pickup("Ochre", ItemId.Ochre, Strings.L1.Ochre, new Vector2(19f, -2.45f), w, new Vector2(1.6f, 0.8f));
        Shape("Patch", circle, Hex("#A8432F"), Vector2.zero, new Vector2(1.6f, 0.4f), "Main", 4, ochre.transform, 0f, true);

        Bowl(21.5f, L);
        var hutRoot = new GameObject("Hut").transform;
        hutRoot.SetParent(L.env, false);
        Shape("HutBody", square, Hex("#8D6B4F"), new Vector2(24f, 0.1f), new Vector2(5.2f, 5.2f), "Main", 2, hutRoot);
        for (int i = 0; i < 11; i++)
            Shape("Roof_" + i, triangle, Trim, new Vector2(21.75f + i * 0.45f, 2.9f), new Vector2(0.45f, 0.45f), "Main", 2, hutRoot);
        Mural("Mural", new Vector2(24f, 0.2f), new Vector2(4f, 3f), "#6B4A2E", 2.4f, L, new[]
        {
            new MuralRow(triangle, 180f, new Vector2(0.6f, 0.6f), 0.9f, Steps(-1.4f, 0.7f, 5), "R B R B R"),
            new MuralRow(diamond, 0f, new Vector2(0.7f, 0.7f), -0.1f, Steps(-1f, 1f, 3), "B R B"),
            new MuralRow(square, 0f, new Vector2(0.35f, 0.6f), -1.1f, Steps(-1.2f, 0.8f, 4), "R B R B"),
        }, new[] { 0.45f, -0.65f }, 3.6f);

        // Intro cutscene (section 12): title card 0–3 s, then Rafeef walks in 3–6 s.
        var cutCanvas = NewCanvas("CutsceneCanvas", null, 20).transform;
        var card = Fill(Rect("IntroCard", cutCanvas));
        Img(card, Color.black);
        Label(card, "Title", Strings.L1.IntroCardTitle, 56, Gold, TextAlignmentOptions.Center, Center, new Vector2(0, 50), new Vector2(1400, 80), true);
        Label(card, "Chapter", Strings.L1.IntroCardChapter, 38, White, TextAlignmentOptions.Center, Center, new Vector2(0, -40), new Vector2(1400, 60));
        card.gameObject.SetActive(false);

        var tl = NewTimeline("Intro");
        var cardTrack = tl.CreateTrack<ActivationTrack>(null, "IntroCard");
        var cardClip = cardTrack.CreateDefaultClip();
        cardClip.start = 0; cardClip.duration = 3;
        cardTrack.postPlaybackState = ActivationTrack.PostPlaybackState.Inactive;

        var walkIn = new AnimationClip { name = "IntroWalkIn" };   // moves the Visual child, not the root, so no root-motion offsets apply
        walkIn.SetCurve("Visual", typeof(Transform), "m_LocalPosition.x", new AnimationCurve(new Keyframe(0f, -4f), new Keyframe(3f, 0f)));
        walkIn.SetCurve("Visual", typeof(Transform), "m_LocalPosition.y", Bounce(3f, 0.4f, 0.08f));
        SaveClip(walkIn);
        var walkTrack = tl.CreateTrack<AnimationTrack>(null, "RafeefWalkIn");
        var walkClip = walkTrack.CreateClip(walkIn);
        walkClip.start = 3; walkClip.duration = 3;
        EditorUtility.SetDirty(tl);

        var director = NewDirector("IntroCutscene", tl);
        director.SetGenericBinding(cardTrack, card.gameObject);
        director.SetGenericBinding(walkTrack, L.player.GetComponent<Animator>());
        L.manager.introCutscene = director;

        SceneArt(L, "Level1_Soudah");
        Save(L.scene, ScenePaths[1]);
    }

    // =====================================================================================
    // Scene: Level2_RijalAlmaa (section 10)
    // =====================================================================================

    static void BuildLevel2()
    {
        // The guide gives no start x for levels 2 and 3; they use level 1's start (x = -8).
        var L = NewLevel("#8EC1DD", -8f, -9.5f, 28.5f, -1.1f, 19.6f, 2, Strings.L2.Title, "Level3_Majlis",
                         Strings.L2.Intro, Strings.L2.Hints, Strings.L2.Complete,
                         new[] { PigmentColor.Yellow, PigmentColor.Blue }, Strings.NextLevel);
        OutdoorBackdrop(L, "#B9875A", new Vector2(12, 2.5f), "#FFE8B0", false);
        var w = L.world;

        House("H1", -6f, 3f, 7f, "#8D6B4F", L.env, false);
        House("H2", -3.2f, 2.4f, 5f, "#5F4533", L.env, false);
        House("H3", 1f, 3f, 8f, "#8D6B4F", L.env, false);
        House("H4", 3.6f, 2f, 5.5f, "#5F4533", L.env, false);
        House("H5_SaeedShop", 6f, 2.6f, 4.5f, "#8D6B4F", L.env, true);
        House("H6", 20f, 2.6f, 6f, "#5F4533", L.env, false);
        Shape("WaterChannel", square, Hex("#5AA3C8"), new Vector2(9.75f, -2.35f), new Vector2(6.5f, 0.25f), "Main", 3, L.env);
        Shape("GardenSoil", square, Hex("#6B4A2E"), new Vector2(15.5f, -2.3f), new Vector2(3f, 0.5f), "Main", 3, L.env);

        Litter(-7f, w); Litter(13f, w); Litter(18f, w);

        var turmeric = Pickup("Turmeric", ItemId.Turmeric, Strings.L2.Turmeric, new Vector2(-3.2f, -0.6f), w);
        Shape("Jar", circle, Hex("#C77D3A"), Vector2.zero, new Vector2(0.5f, 0.5f), "Main", 8, turmeric.transform, 0f, true);
        Shape("Lid", square, Wood, new Vector2(0f, 0.27f), new Vector2(0.3f, 0.1f), "Main", 9, turmeric.transform, 0f, true);

        var faded = Inspect("FadedWall", Strings.L2.FadedWall, new Vector2(1.5f, -1.2f), new Vector2(1.6f, 2f), w);
        for (int i = 0; i < 4; i++)
            Shape("FadedTriangle_" + i, triangle, Pigments.Faded, new Vector2(0.2f + i * 0.6f, -0.2f), new Vector2(0.45f, 0.45f), "Main", 6, faded.transform, 180f);

        Npc("UncleSaeed", Strings.Saeed, 6f, w, SaeedParts(), Vector3.one,
            Strings.L2.SaeedIntro, Strings.L2.SaeedRepeat, Strings.L2.SaeedThanks, ItemId.Key, ItemId.Indigo);

        Sign("ChannelSign", 7.5f, Strings.L2.Sign, w);
        ExitSign(27.6f, w);

        var puzzle = new GameObject("WaterChannelPuzzle").AddComponent<WaterChannelPuzzle>();
        puzzle.transform.SetParent(w, false);
        float[] gx = { 8.5f, 10f, 11.5f };
        bool[] startOpen = { false, true, false };
        puzzle.gates = new WaterGate[3];
        for (int i = 0; i < 3; i++)
        {
            var g = new GameObject("Gate" + (i + 1));
            g.transform.SetParent(w, false);
            g.transform.position = new Vector3(gx[i], -1.9f, 0f);
            var gc = g.AddComponent<BoxCollider2D>();
            gc.isTrigger = true; gc.size = new Vector2(1f, 1.6f);
            Shape("Post", square, Wood, Vector2.zero, new Vector2(0.25f, 1.2f), "Main", 6, g.transform, 0f, true);
            var handle = Shape("Handle", square, Wood, new Vector2(0f, 0.5f), new Vector2(0.9f, 0.15f), "Main", 7, g.transform, 0f, true);
            var gate = g.AddComponent<WaterGate>();
            gate.open = startOpen[i]; gate.handle = handle.transform; gate.puzzle = puzzle;
            handle.transform.localRotation = Quaternion.Euler(0f, 0f, gate.open ? 90f : 0f);
            puzzle.gates[i] = gate;
        }
        puzzle.solution = new[] { true, false, true };
        puzzle.solvedMessage = Strings.GardenWatered;

        // When the gates are right, water flows along the channel on top of the wall (animated tiles); the garden soil
        // turns wet; the alfalfa and the key appear at the foot of the stairs. (Fallback without art: a blue strip.)
        var gardenWater = new GameObject("ChannelFlow");
        gardenWater.transform.SetParent(w, false);
        var flowFrames = FinalFrames("Effects/GateFlow");
        if (flowFrames.Length > 0)
        {
            for (int i = 0; i < 10; i++)
            {
                var tile = new GameObject("Flow_" + i);
                tile.transform.SetParent(gardenWater.transform, false);
                tile.transform.position = new Vector3(6.2f + i * (12f / 18f), -0.2f, 0f);
                var fsr = tile.AddComponent<SpriteRenderer>();
                fsr.sprite = flowFrames[0]; fsr.sortingLayerName = "Main"; fsr.sortingOrder = 12;
                var loop = tile.AddComponent<SpriteLoop>();
                loop.frames = flowFrames; loop.fps = 8f;
            }
        }
        else Shape("Water", square, Hex("#5AA3C8"), new Vector2(9.75f, -0.2f), new Vector2(6.5f, 0.2f), "Main", 12, gardenWater.transform);
        var alfalfa = Pickup("AlfalfaPlants", ItemId.Alfalfa, Strings.L2.Alfalfa, new Vector2(15.2f, -2f), w);
        for (int i = 0; i < 3; i++)
            Shape("Leaf_" + i, triangle, Hex("#4C9A4C"), new Vector2(-0.25f + i * 0.25f, 0f), new Vector2(0.2f, 0.4f), "Main", 6, alfalfa.transform, 0f, true);
        var key = Pickup("KeyPickup", ItemId.Key, Strings.L2.Key, new Vector2(17.0f, -2.2f), w);   // the foot of the stairs
        Shape("Key", diamond, Hex("#C9A227"), Vector2.zero, new Vector2(0.3f, 0.3f), "Main", 6, key.transform, 0f, true);
        puzzle.enableOnSolved = new[] { gardenWater, alfalfa.gameObject, key.gameObject };
        puzzle.disableOnSolved = new GameObject[0];
        foreach (var go in puzzle.enableOnSolved) go.SetActive(false);

        Bowl(21.5f, L);
        Mural("Mural", new Vector2(24f, 0.3f), new Vector2(4.4f, 3.2f), "#5F4533", 2.6f, L, new[]
        {
            new MuralRow(triangle, 180f, new Vector2(0.6f, 0.6f), 1.0f, Steps(-1.75f, 0.7f, 6), "R Y R Y R Y"),
            new MuralRow(diamond, 0f, new Vector2(0.65f, 0.65f), 0f, Steps(-1.6f, 0.8f, 5), "B Y U Y B"),
            new MuralRow(square, 0f, new Vector2(0.4f, 0.7f), -1.1f, Steps(-1.5f, 0.5f, 7), "Y R B U B R Y"),
        }, new[] { 0.55f, -0.55f }, 4f);

        SceneArt(L, "Level2_RijalAlmaa");
        Save(L.scene, ScenePaths[2]);
    }

    // =====================================================================================
    // Scene: Level3_Majlis (section 11)
    // =====================================================================================

    static void BuildLevel3()
    {
        var L = NewLevel("#3A2A1D", -8f, -9.5f, 11.5f, -1.1f, 3.1f, 3, Strings.L3.Title, "MainMenu",
                         Strings.L3.Intro, Strings.L3.Hints, Strings.L3.Complete,
                         new[] { PigmentColor.Green }, Strings.MainMenu);
        var e = L.env;
        var w = L.world;
        Shape("BackWall", square, Hex("#EFE7D8"), new Vector2(1, 1), new Vector2(24, 8), "Far", 0, e);
        Color[] band = { Hex("#C0392B"), Hex("#F1C40F"), Hex("#27AE60") };
        for (int i = 0; i * 0.6f <= 22f; i++)
            Shape("WallBand_" + i, triangle, band[i % 3], new Vector2(-10f + i * 0.6f, 4.3f), new Vector2(0.5f, 0.5f), "Far", 1, e, 180f);
        var floor = Shape("Floor", square, Hex("#8B5E3C"), new Vector2(1, -4.5f), new Vector2(24, 4), "Main", 0, e);
        floor.AddComponent<BoxCollider2D>();
        floor.tag = "Walkable";
        Shape("Rug", square, Hex("#A8432F"), new Vector2(-2, -2.45f), new Vector2(8, 0.1f), "Main", 1, e);
        float[] cushionX = { -8.5f, -6.8f, 3.8f, 10.5f };
        for (int i = 0; i < 4; i++)
            Shape("Cushion_" + i, square, Hex(i % 2 == 0 ? "#C0392B" : "#2C3E9E"), new Vector2(cushionX[i], -2.1f), new Vector2(1.6f, 0.6f), "Main", 2, e);
        Shape("WindowFrame", square, Trim, new Vector2(-6, 1), new Vector2(1.4f, 2f), "Far", 2, e);
        Shape("WindowGlass", square, Hex("#F2A65A"), new Vector2(-6, 1), new Vector2(1.1f, 1.7f), "Far", 3, e);

        // She hands over alfalfa on the first talk ("only green is missing: alfalfa, water, gum"). Picking up the
        // alfalfa in level 2 is optional, so without this a player who skipped it could never make green.
        // If the player already has it, AddItem changes nothing.
        var grandmother = Npc("GrandmotherFatimah", Strings.Grandmother, -4f, w, GrandmotherParts(), new Vector3(1f, 0.8f, 1f),
            Strings.L3.GrandmotherIntro, Strings.L3.GrandmotherRepeat, new string[0], ItemId.None, ItemId.Alfalfa);

        var dallah = Inspect("Dallah", Strings.L3.Dallah, new Vector2(-1f, -2f), new Vector2(0.8f, 1f), w);
        Shape("Pot", circle, Hex("#C9A227"), new Vector2(-1f, -2.15f), new Vector2(0.5f, 0.5f), "Main", 3, dallah.transform);
        Shape("Lid", triangle, Hex("#C9A227"), new Vector2(-1f, -1.75f), new Vector2(0.3f, 0.35f), "Main", 3, dallah.transform);

        Bowl(2f, L);
        ExitSign(10.9f, w, true);
        Mural("BigMural", new Vector2(7f, 0.6f), new Vector2(5f, 3.6f), "#6B4A2E", 2.9f, L, new[]
        {
            new MuralRow(triangle, 180f, new Vector2(0.6f, 0.6f), 1.4f, Steps(-2.1f, 0.7f, 7), "R G Y U R G Y"),
            new MuralRow(diamond, 0f, new Vector2(0.6f, 0.6f), 0.4f, Steps(-2.1f, 0.7f, 7), "G R B U B R G"),
            new MuralRow(square, 0f, new Vector2(0.4f, 0.8f), -0.75f, Steps(-2.2f, 0.55f, 9), "Y U R G R U Y B Y"),
        }, new[] { 0.95f, -0.15f }, 4.6f);

        // Ending cutscene (section 12): sparkles 0–6 s, end card fades in 2–4 s, grandmother hops at 1 s and 2 s.
        var sparkles = new GameObject("Sparkles").transform;
        sparkles.SetParent(e, false);
        Vector2[] sp = { new Vector2(4.8f, 2.2f), new Vector2(9.2f, 2f), new Vector2(5f, -1f), new Vector2(9f, -0.8f) };
        for (int i = 0; i < sp.Length; i++)
        {
            var s = Shape("Sparkle_" + i, diamond, White, sp[i], new Vector2(0.25f, 0.25f), "Foreground", 2, sparkles);
            s.AddComponent<Animator>().runtimeAnimatorController = sparkleController;
        }
        sparkles.gameObject.SetActive(false);

        var cutCanvas = NewCanvas("CutsceneCanvas", null, 20).transform;
        var endCard = Place(Rect("EndCard", cutCanvas), TopCenter, new Vector2(0, -120), new Vector2(1000, 160));
        Panel(endCard, 0.9f, false, false);
        Label(endCard, "Text", Strings.L3.EndCard, 56, Gold, TextAlignmentOptions.Center, Center, Vector2.zero, new Vector2(960, 120), true);
        var group = endCard.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
        var endAnimator = endCard.gameObject.AddComponent<Animator>();

        var tl = NewTimeline("Ending");
        var sparkleTrack = tl.CreateTrack<ActivationTrack>(null, "Sparkles");
        var sparkleClip = sparkleTrack.CreateDefaultClip();
        sparkleClip.start = 0; sparkleClip.duration = 6;
        sparkleTrack.postPlaybackState = ActivationTrack.PostPlaybackState.Active;

        var fade = new AnimationClip { name = "EndCardFade" };
        fade.SetCurve("", typeof(CanvasGroup), "m_Alpha",
            new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(2f, 0f), new Keyframe(4f, 1f), new Keyframe(6f, 1f)));
        SaveClip(fade);
        var cardTrack = tl.CreateTrack<AnimationTrack>(null, "EndCard");
        var fadeClip = cardTrack.CreateClip(fade);
        fadeClip.start = 0; fadeClip.duration = 6;

        var hop = new AnimationClip { name = "GrandmotherHop" };
        hop.SetCurve("Visual", typeof(Transform), "m_LocalPosition.y", new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.9f, 0f), new Keyframe(1f, 0.15f), new Keyframe(1.1f, 0f),
            new Keyframe(1.9f, 0f), new Keyframe(2f, 0.15f), new Keyframe(2.1f, 0f), new Keyframe(6f, 0f)));
        SaveClip(hop);
        var hopTrack = tl.CreateTrack<AnimationTrack>(null, "Grandmother");
        var hopClip = hopTrack.CreateClip(hop);
        hopClip.start = 0; hopClip.duration = 6;
        EditorUtility.SetDirty(tl);

        var director = NewDirector("EndingCutscene", tl);
        director.SetGenericBinding(sparkleTrack, sparkles.gameObject);
        director.SetGenericBinding(cardTrack, endAnimator);
        director.SetGenericBinding(hopTrack, grandmother.GetComponent<Animator>());
        L.manager.endingCutscene = director;
        L.manager.endingCard = group;   // Timeline resets the animated alpha when it stops; LevelManager sets it back to 1
        L.manager.endingMusic = Clip("Music/Ending");

        SceneArt(L, "Level3_Majlis");
        Save(L.scene, ScenePaths[3]);
    }

    // =====================================================================================
    // World object helpers
    // =====================================================================================

    static GameObject Shape(string name, Sprite sprite, Color color, Vector2 pos, Vector2 scale, string layer, int order,
                            Transform parent, float rotZ = 0f, bool local = false)
    {
        var go = new GameObject(name);
        if (parent) go.transform.SetParent(parent, false);
        if (local) go.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
        else go.transform.position = new Vector3(pos.x, pos.y, 0f);
        go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; sr.color = color; sr.sortingLayerName = layer; sr.sortingOrder = order;
        return go;
    }

    static void AddParallax(GameObject go, float factor) => go.AddComponent<Parallax>().factor = factor;

    static Transform Point(Transform parent, float localX)
    {
        var p = new GameObject("InteractPoint").transform;
        p.SetParent(parent, false);
        p.localPosition = new Vector3(localX, 0f, 0f);
        return p;
    }

    static GameObject Tree(string name, float x, string crownHex, Transform parent)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(x, -1f, 0f);
        Shape("Trunk", square, Wood, new Vector2(x, -1.5f), new Vector2(0.25f, 2f), "Main", 3, root.transform);
        Shape("Crown", circle, Hex(crownHex), new Vector2(x, 0f), new Vector2(2.5f, 1.2f), "Main", 4, root.transform);
        return root;
    }

    static PickupItem Pickup(string name, ItemId item, string message, Vector2 pos, Transform parent, Vector2? box = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        if (box.HasValue) { var b = go.AddComponent<BoxCollider2D>(); b.isTrigger = true; b.size = box.Value; }
        else { var c = go.AddComponent<CircleCollider2D>(); c.isTrigger = true; c.radius = 0.5f; }
        var p = go.AddComponent<PickupItem>();
        p.item = item; p.message = message; p.displayName = Strings.ItemName(item);
        return p;
    }

    static Inspectable Inspect(string name, string[] lines, Vector2 pos, Vector2 size, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true; c.size = size;
        var i = go.AddComponent<Inspectable>();
        i.speaker = Strings.Rafeef; i.lines = (string[])lines.Clone();
        return i;
    }

    static void Sign(string name, float x, string[] lines, Transform parent)
    {
        var s = Inspect(name, lines, new Vector2(x, -1.7f), new Vector2(1f, 1.6f), parent);
        Shape("Post", square, Wood, new Vector2(x, -2.1f), new Vector2(0.12f, 0.8f), "Main", 5, s.transform);
        Shape("Board", square, Hex("#8B5E3C"), new Vector2(x, -1.45f), new Vector2(0.9f, 0.55f), "Main", 6, s.transform);
    }

    // The signpost at the end of a level: it works only after the mural is restored (LevelExit).
    static void ExitSign(float x, Transform parent, bool door = false)
    {
        var go = new GameObject("LevelExit");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, -1.2f, 0f);
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true; c.size = new Vector2(1.8f, 2.6f);
        go.AddComponent<LevelExit>();
        if (door)
        {
            // Majlis: a tall wooden door with a golden arrow above it.
            Shape("Door", square, Hex("#6B4A2E"), new Vector2(x, -1.2f), new Vector2(1.5f, 2.6f), "Main", 7, go.transform);
            Shape("DoorInner", square, Hex("#8B5E3C"), new Vector2(x, -1.2f), new Vector2(1.2f, 2.3f), "Main", 8, go.transform);
        }
        else
        {
            // A tall post with a wide board: easy to see from the far end of the screen.
            Shape("Post", square, Wood, new Vector2(x, -1.6f), new Vector2(0.2f, 1.8f), "Main", 7, go.transform);
            Shape("Board", square, Hex("#8B5E3C"), new Vector2(x, -0.8f), new Vector2(1.7f, 0.95f), "Main", 8, go.transform);
        }
        Shape("Arrow", triangle, Hex("#F1C40F"), new Vector2(x, door ? 0.45f : -0.8f), new Vector2(0.7f, 0.7f), "Main", 9, go.transform, -90f);
    }

    static void Litter(float x, Transform parent)
    {
        var l = Instance(litterPrefab, parent);
        l.name = "Litter_" + x;
        l.transform.position = new Vector3(x, -2.5f, 0f);
        Record(l); Record(l.transform);
    }

    static void Bowl(float x, Level L)
    {
        var go = new GameObject("MixingBowl");
        go.transform.SetParent(L.world, false);
        go.transform.position = new Vector3(x, -2f, 0f);
        var c = go.AddComponent<BoxCollider2D>();
        c.isTrigger = true; c.size = new Vector2(1.4f, 1f);
        go.AddComponent<MixingBowl>().ui = L.mixing;
        Shape("Rock", square, Hex("#7D7D7D"), new Vector2(0f, -0.3f), new Vector2(1.4f, 0.4f), "Main", 5, go.transform, 0f, true);
        Shape("Bowl", circle, Hex("#B08A5A"), new Vector2(0f, 0.05f), new Vector2(1f, 0.45f), "Main", 6, go.transform, 0f, true);
        Shape("Rim", circle, Hex("#C9A77A"), new Vector2(0f, 0.2f), new Vector2(1f, 0.18f), "Main", 7, go.transform, 0f, true);
    }

    static void House(string name, float x, float w, float h, string bodyHex, Transform parent, bool awning)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        const float baseY = -2.5f;
        Shape("Body", square, Hex(bodyHex), new Vector2(x, baseY + h / 2f), new Vector2(w, h), "Main", 2, root);
        int n = Mathf.Max(1, Mathf.FloorToInt(w / 0.45f));
        for (int i = 0; i < n; i++)
            Shape("Crenel_" + i, triangle, Trim, new Vector2(x - (n - 1) * 0.225f + i * 0.45f, baseY + h + 0.2f), new Vector2(0.45f, 0.45f), "Main", 3, root);
        for (float fy = 2f; fy < h; fy += 2f)
            Shape("Band_" + fy, square, Trim, new Vector2(x, baseY + fy), new Vector2(w, 0.1f), "Main", 3, root);
        int floors = Mathf.FloorToInt(h / 2f);
        for (int f = 1; f < floors + 1 && baseY + f * 2f + 1.1f < baseY + h - 0.3f; f++)
            foreach (float side in new[] { -1f, 1f })
            {
                var wp = new Vector2(x + side * w / 4f, baseY + f * 2f + 1.1f);
                Shape("WindowFrame", square, Trim, wp, new Vector2(0.55f, 0.8f), "Main", 4, root);
                Shape("WindowGlass", square, Hex("#2C6E8F"), wp, new Vector2(0.35f, 0.6f), "Main", 5, root);
            }
        Shape("Door", square, Hex("#4A2F1F"), new Vector2(x, baseY + 0.65f), new Vector2(0.7f, 1.3f), "Main", 4, root);
        if (awning)
            for (int i = 0; i < 6; i++)
                Shape("Awning_" + i, square, i % 2 == 0 ? Hex("#C0392B") : Trim,
                      new Vector2(x - w / 2f + w / 12f + i * w / 6f, baseY + 1.75f), new Vector2(w / 6f, 0.4f), "Main", 5, root);
    }

    struct MuralRow
    {
        public Sprite sprite; public float rot; public Vector2 scale; public float y; public float[] xs; public string colors;
        public MuralRow(Sprite sprite, float rot, Vector2 scale, float y, float[] xs, string colors)
        { this.sprite = sprite; this.rot = rot; this.scale = scale; this.y = y; this.xs = xs; this.colors = colors; }
    }

    static float[] Steps(float from, float step, int count)
    {
        var r = new float[count];
        for (int i = 0; i < count; i++) r[i] = from + i * step;
        return r;
    }

    // Color codes used in the mural tables: R red, B black, Y yellow, U blue, G green.
    static PigmentColor Code(string c)
    {
        switch (c)
        {
            case "R": return PigmentColor.Red;
            case "B": return PigmentColor.Black;
            case "Y": return PigmentColor.Yellow;
            case "U": return PigmentColor.Blue;
            case "G": return PigmentColor.Green;
            default: throw new BuildError("Unknown mural color code " + c);
        }
    }

    static MuralPuzzle Mural(string name, Vector2 center, Vector2 wallSize, string frameHex, float focusSize, Level L,
                             MuralRow[] rows, float[] separators, float separatorWidth)
    {
        var root = new GameObject(name);
        root.transform.SetParent(L.world, false);
        root.transform.position = new Vector3(center.x, center.y, 0f);
        var puzzle = root.AddComponent<MuralPuzzle>();

        Shape("Frame", square, Hex(frameHex), Vector2.zero, wallSize + new Vector2(0.3f, 0.3f), "Main", 3, root.transform, 0f, true);
        var wall = Shape("Wall", square, Hex("#EFE7D8"), Vector2.zero, wallSize, "Main", 4, root.transform, 0f, true);
        var wc = wall.AddComponent<BoxCollider2D>();
        wc.isTrigger = true;
        var muralWall = wall.AddComponent<MuralWall>();
        muralWall.puzzle = puzzle;
        muralWall.interactPoint = Point(root.transform, -(wallSize.x / 2f + 0.9f));   // left of the wall, so Rafeef does not cover the shapes while painting
        var focus = new GameObject("FocusPoint").transform;
        focus.SetParent(root.transform, false);

        var shapes = new List<MuralShape>();
        for (int r = 0; r < rows.Length; r++)
        {
            var row = rows[r];
            var codes = row.colors.Split(' ');
            if (codes.Length != row.xs.Length) throw new BuildError($"{name}: row at y {row.y} has {row.xs.Length} positions but {codes.Length} colors");
            for (int i = 0; i < codes.Length; i++)
            {
                var s = Shape($"Shape_{r}_{i}", row.sprite, Pigments.Faded, new Vector2(row.xs[i], row.y), row.scale, "Main", 5, root.transform, row.rot, true);
                s.AddComponent<BoxCollider2D>().isTrigger = true;
                var ms = s.AddComponent<MuralShape>();
                ms.target = Code(codes[i]);
                shapes.Add(ms);
            }
        }
        foreach (var y in separators)
            Shape("Separator", square, Hex("#1F1F1F"), new Vector2(0f, y), new Vector2(separatorWidth, 0.1f), "Main", 6, root.transform, 0f, true);

        puzzle.shapes = shapes.ToArray();
        puzzle.focusPoint = focus;
        puzzle.focusSize = focusSize;
        puzzle.palette = L.palette;
        puzzle.cursorSprite = FinalSprite("Highlight/square");
        UnityEventTools.AddPersistentListener(puzzle.onCompleted, L.manager.CompleteLevel);
        return puzzle;
    }

    // =====================================================================================
    // Final art and audio (Asset_Handoff.md). Every lookup is by file name; a missing file keeps the placeholder.
    // =====================================================================================

    // Assets/Qatt/Audio/<rel>.wav or .ogg, or null (silent).
    static AudioClip Clip(string rel)
    {
        audioWanted++;
        // One music track for the whole game: any Music/<Name> that is missing falls back to Music/Main, and because
        // every scene then plays the same clip, AudioManager never restarts it between scenes.
        var names = rel.StartsWith("Music/") ? new[] { rel, "Music/Main" } : new[] { rel };
        foreach (var name in names)
            foreach (var ext in new[] { ".wav", ".ogg", ".mp3" })
            {
                var c = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioRoot}/{name}{ext}");
                if (c) { audioFound++; return c; }
            }
        return null;
    }

    // Material of the shader that wipes the vivid scenery in from the right (Assets/Qatt/Shaders/SpriteWipe.shader).
    static Material WipeMaterial()
    {
        const string path = "Assets/Qatt/Shaders/SpriteWipe.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m) return m;
        var shader = Shader.Find("Qatt/SpriteWipe");
        if (!shader) return null;          // the layers then just fade in
        m = new Material(shader);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Sprite FinalSprite(string key) => AssetDatabase.LoadAssetAtPath<Sprite>($"{FinalDir}/{key}.png");

    // The .png files directly inside Art/Final/<folder>, in name order (00.png, 01.png ...).
    static Sprite[] FinalFrames(string folder)
    {
        string dir = $"{FinalDir}/{folder}";
        if (!AssetDatabase.IsValidFolder(dir)) return new Sprite[0];
        return AssetDatabase.FindAssets("t:Sprite", new[] { dir })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetDirectoryName(p).Replace('\\', '/') == dir && p.EndsWith(".png"))
            .OrderBy(p => p, StringComparer.Ordinal)
            .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p))
            .Where(s => s != null).ToArray();
    }

    // World-space box around the given placeholder sprites (works on inactive objects too).
    static Bounds PlaceholderBounds(IList<SpriteRenderer> renderers)
    {
        var b = new Bounds();
        bool any = false;
        foreach (var r in renderers)
        {
            if (!r.sprite) continue;
            var sb = r.sprite.bounds;
            foreach (var corner in new[] { new Vector3(sb.min.x, sb.min.y), new Vector3(sb.min.x, sb.max.y), new Vector3(sb.max.x, sb.min.y), new Vector3(sb.max.x, sb.max.y) })
            {
                var w = r.transform.TransformPoint(corner);
                if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
            }
        }
        return b;
    }

    static void AddKey(string key, string kind, Vector2 units, string layer, Object final)
    {
        string row = string.Join(",", key, kind,
            Mathf.CeilToInt(units.x * QattAssetImporter.PixelsPerUnit).ToString(CultureInfo.InvariantCulture),
            Mathf.CeilToInt(units.y * QattAssetImporter.PixelsPerUnit).ToString(CultureInfo.InvariantCulture),
            layer, final ? "yes" : "no");
        if (!artKeys.Exists(k => k.StartsWith(key + ","))) artKeys.Add(row);
    }

    // Parts that move or change on their own keep their own renderer: falling fig and rocks, mural regions,
    // animated children (sparkles, characters) and the water gate handles (their angle shows open or closed).
    static bool OwnedElsewhere(Transform x, Transform root)
    {
        for (var c = x; c && c != root; c = c.parent)
        {
            if (c.GetComponent<Rigidbody2D>() || c.GetComponent<MuralShape>() || c.GetComponent<Animator>()) return true;
            var gate = c.parent ? c.parent.GetComponent<WaterGate>() : null;
            if (gate && gate.handle == c) return true;
        }
        return false;
    }

    // Replaces the placeholder shapes of one object with one sprite. A bottom-center pivot goes to the bottom center
    // of the placeholder, a center pivot (Handle*) to its center; colliders and scripts on the object stay as they are.
    // The sprite follows the object's own rotation (a gate handle turns with its transform).
    static void ObjectArt(Transform t, string key)
    {
        var hide = t.GetComponentsInChildren<SpriteRenderer>(true)
            .Where(r => r.name != "FinalArt" && !OwnedElsewhere(r.transform, t)).ToList();
        var sprite = FinalSprite(key);
        if (hide.Count == 0 && !sprite) return;
        var b = PlaceholderBounds(hide);
        string layer = hide.Count > 0 ? hide[0].sortingLayerName : "Main";
        AddKey(key, "object", b.size, layer, sprite);
        if (!sprite) return;

        foreach (var h in hide) h.enabled = false;
        var art = new GameObject("FinalArt").transform;
        art.SetParent(t, false);
        bool centered = sprite.pivot.y > sprite.rect.height * 0.25f;
        art.position = hide.Count == 0 ? t.position : new Vector3(b.center.x, centered ? b.center.y : b.min.y, t.position.z);
        art.localRotation = Quaternion.identity;
        var ls = t.lossyScale;
        art.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f);   // the sprite is drawn at its own pixel size
        var sr = art.gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerName = layer;
        sr.sortingOrder = hide.Count > 0 ? hide.Max(h => h.sortingOrder) : 0;
        finalArtUsed++;
    }

    // Mural regions keep their renderer, collider and tint (faded, then the pigment color), so the art must be
    // white or light grey on transparent. The sprite replaces the shape in place (center pivot).
    static void MuralRegionArt(Transform t, string key)
    {
        var sr = t.GetComponent<SpriteRenderer>();
        var size = Vector2.Scale(sr.sprite ? (Vector2)sr.sprite.bounds.size : Vector2.one, new Vector2(Mathf.Abs(t.lossyScale.x), Mathf.Abs(t.lossyScale.y)));
        var sprite = FinalSprite(key);
        AddKey(key, "mural-region", size, sr.sortingLayerName, sprite);
        if (!sprite) return;
        sr.sprite = sprite;
        t.localScale = Vector3.one;
        t.localRotation = Quaternion.identity;
        if (MuralOffsets.Px.TryGetValue(key, out var off))
            t.localPosition = new Vector3(off.x / QattAssetImporter.PixelsPerUnit, off.y / QattAssetImporter.PixelsPerUnit, t.localPosition.z);
        var box = t.GetComponent<BoxCollider2D>();
        if (box) { box.size = sprite.bounds.size; box.offset = sprite.bounds.center; }
        finalArtUsed++;
    }

    // Character art faces right. A still image replaces the parts; Idle/ and Walk/ frame folders replace the
    // generic Idle and Walk motion through an override controller (same states, same "Speed" parameter).
    static void CharacterArt(GameObject root, Transform body, string key)
    {
        var parts = body.GetComponentsInChildren<SpriteRenderer>(true).ToList();
        var still = FinalSprite($"Characters/{key}");
        var idle = FinalFrames($"Characters/{key}/Idle");
        var walk = FinalFrames($"Characters/{key}/Walk");
        var first = still ? still : idle.Length > 0 ? idle[0] : walk.Length > 0 ? walk[0] : null;
        AddKey($"Characters/{key}", "character", PlaceholderBounds(parts).size, "Characters", first);
        if (!first) return;

        foreach (var p in parts) p.enabled = false;
        body.localScale = new Vector3(Mathf.Sign(body.localScale.x), 1f, 1f);   // keeps the facing; the art carries its own pose
        var sr = new GameObject("FinalArt").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(body, false);
        sr.sprite = first;
        sr.sortingLayerName = "Characters";
        sr.sortingOrder = 5;
        finalArtUsed++;
        if (idle.Length == 0 && walk.Length == 0) return;

        EnsureFolder(FinalAnimDir);
        var oc = new AnimatorOverrideController(characterController) { name = key };
        oc["Idle"] = FrameClip(key + "_Idle", idle.Length > 0 ? idle : new[] { first }, IdleFps);
        oc["Walk"] = FrameClip(key + "_Walk", walk.Length > 0 ? walk : new[] { first }, WalkFps);
        string path = $"{FinalAnimDir}/{key}.overrideController";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(oc, path);
        root.GetComponent<Animator>().runtimeAnimatorController = oc;
    }

    // A looping sprite-swap clip on Visual/Body/FinalArt.
    static AnimationClip FrameClip(string name, Sprite[] frames, float fps)
    {
        var clip = new AnimationClip { name = name, frameRate = fps };
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("Visual/Body/FinalArt", typeof(SpriteRenderer), "m_Sprite"), keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        string path = $"{FinalAnimDir}/{name}.anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    // The forest hut is the mural's wall: the background layer must not hide it.
    static bool IsInHut(Transform t, Transform env) { var hut = env.Find("Hut"); return hut && t.IsChildOf(hut); }

    // Parallax of a full background layer image. The Majlis is a room, so nothing in it scrolls at another speed.
    static float LayerFactor(string scene, string layer)
    {
        if (scene == "Level3_Majlis") return 0f;
        switch (layer) { case "Sky": return 0.95f; case "Far": return 0.8f; case "Middle": return 0.4f; default: return 0f; }
    }

    // Runs last in each level: objects and mural regions first, then whole background layers.
    static void SceneArt(Level L, string scene)
    {
        var found = new List<(Transform t, string rel, int depth)>();
        void Collect(Transform parent, string prefix, int depth)
        {
            foreach (Transform c in parent)
            {
                if (PrefabUtility.IsPartOfPrefabInstance(c) || c.GetComponent<Animator>()) continue;   // characters, litter, sparkles
                found.Add((c, prefix + c.name, depth));
                Collect(c, prefix + c.name + "/", depth + 1);
            }
        }
        Collect(L.env, "", 0);
        Collect(L.world, "", 0);

        foreach (var (t, rel, depth) in found)
        {
            string key = $"{scene}/{rel}";
            if (t.name == "Separator" && t.parent && FinalSprite($"{scene}/{t.parent.name}/Wall")) t.GetComponent<SpriteRenderer>().enabled = false;   // the base picture already has the bars
            else if (t.GetComponent<MuralShape>()) MuralRegionArt(t, key);
            else if (depth == 0 || t.GetComponent<Rigidbody2D>() || FinalSprite(key)) ObjectArt(t, key);
        }

        var vivid = new List<SpriteRenderer>();
        // Layers/<SortingLayer>.png covers everything in Environment on that sorting layer: one image, as tall as
        // the screen (10 units), its left edge at the left of the first camera view.
        foreach (var layer in SortingLayerNames)
        {
            if (layer == "Characters") continue;
            var hide = L.env.GetComponentsInChildren<SpriteRenderer>(false)
                .Where(r => r.enabled && r.sortingLayerName == layer && r.name != "FinalArt" && !IsInHut(r.transform, L.env)).ToList();
            if (hide.Count == 0) continue;
            string key = $"{scene}/Layers/{layer}";
            float f = LayerFactor(scene, layer);
            float width = (L.camMax - L.camMin) * (1f - f) + 2f * HalfViewWidth;
            var sprite = FinalSprite(key);
            AddKey(key, $"layer (parallax {f.ToString(CultureInfo.InvariantCulture)})", new Vector2(width, 10f), layer, sprite);
            if (!sprite) continue;
            foreach (var h in hide) h.enabled = false;
            var go = new GameObject("FinalLayer_" + layer);
            go.transform.SetParent(L.env, false);
            go.transform.position = new Vector3(L.camMin - HalfViewWidth + (scene == "Level3_Majlis" ? -0.8f : 0f), LevelCameraY - 5f, 0f);
            int order = hide.Min(h => h.sortingOrder);
            // The level starts washed out (LayersFaded/<Layer>.png); the vivid copy sits on top, invisible, and fades
            // in when the mural is restored (LevelColorRestore). Without a faded file the vivid layer is simply shown.
            var faded = FinalSprite($"{scene}/LayersFaded/{layer}");
            AddKey($"{scene}/LayersFaded/{layer}", "layer-faded", new Vector2(width, 10f), layer, faded);
            if (faded)
            {
                var fgo = new GameObject("Faded"); fgo.transform.SetParent(go.transform, false);
                var fsr = fgo.AddComponent<SpriteRenderer>();
                fsr.sprite = faded; fsr.sortingLayerName = layer; fsr.sortingOrder = order;
                var vgo = new GameObject("Vivid"); vgo.transform.SetParent(go.transform, false);
                var vsr = vgo.AddComponent<SpriteRenderer>();
                vsr.sprite = sprite; vsr.sortingLayerName = layer; vsr.sortingOrder = order + 1;
                vsr.color = new Color(1f, 1f, 1f, 0f);
                vivid.Add(vsr);
            }
            else
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite; sr.sortingLayerName = layer; sr.sortingOrder = order;
                if (layer == "Foreground") sr.color = new Color(1f, 1f, 1f, 0.45f);   // mist / haze wisps drawn over everything
            }
            if (f > 0f) AddParallax(go, f);
            finalArtUsed++;
        }
        if (vivid.Count > 0)
        {
            var restore = L.env.gameObject.AddComponent<LevelColorRestore>();
            restore.vivid = vivid.ToArray();
            restore.wipeMaterial = WipeMaterial();
            L.manager.restore = restore;
        }

        // The exit signpost glows when the level is done; the garden soil turns wet when the water arrives.
        var exit = L.world.GetComponentInChildren<LevelExit>(true);
        if (exit)
        {
            var exitArt = exit.transform.Find("FinalArt");
            if (exitArt)
            {
                exit.art = exitArt.GetComponent<SpriteRenderer>();
                if (scene != "Level3_Majlis") exit.glowFrames = FinalFrames("Effects/ExitGlow");
            }
        }
        var waterPuzzle = L.world.GetComponentInChildren<WaterChannelPuzzle>(true);
        if (waterPuzzle)
        {
            var soilArt = L.env.Find("GardenSoil/FinalArt");
            var wet = FinalSprite("Effects/GardenSoilWet");
            if (soilArt && wet) { waterPuzzle.soil = soilArt.GetComponent<SpriteRenderer>(); waterPuzzle.wetSoil = wet; }
        }
    }

    // Assets/Qatt/ArtKeys.csv: every key the builder looks for, the placeholder's size in pixels at 36 px per unit
    // (for layers: the size the image must have), and whether a final file was found.
    static void WriteArtKeys()
    {
        foreach (ItemId id in Enum.GetValues(typeof(ItemId)))
            if (id != ItemId.None) AddKey($"Items/{id}", "item-icon", new Vector2(26f, 26f) / QattAssetImporter.PixelsPerUnit, "UI", FinalSprite($"Items/{id}"));
        var rows = new List<string> { "key,kind,width_px,height_px,sorting_layer,final_found" };
        rows.AddRange(artKeys.OrderBy(k => k, StringComparer.Ordinal));
        File.WriteAllLines(ArtKeysPath, rows);
        AssetDatabase.ImportAsset(ArtKeysPath);
    }

    // ---------- Characters (sections 7.4–7.6) ----------

    struct Part
    {
        public string name, hex; public Sprite sprite; public Vector2 pos, scale; public int order; public float rot, alpha;
    }

    static Part P(string name, Sprite sprite, string hex, float x, float y, float sx, float sy, int order, float rot = 0f, float alpha = 1f)
        => new Part { name = name, sprite = sprite, hex = hex, pos = new Vector2(x, y), scale = new Vector2(sx, sy), order = order, rot = rot, alpha = alpha };

    // Root (Animator) > Visual (animated by Idle/Walk) > Body (pose scale, flipped to face left/right) > parts.
    // The sitting grandmother is scaled on Body, not on Visual, because the Idle clip writes Visual's scale.
    // Body scale x = -1 faces left. Final character art is drawn facing right (Asset_Handoff.md).
    static GameObject Character(string name, string artKey, Vector3 pos, Transform parent, Part[] parts, Vector3 bodyScale, out Transform visual)
    {
        var root = new GameObject(name);
        if (parent) root.transform.SetParent(parent, false);
        root.transform.position = pos;
        visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);
        var body = new GameObject("Body").transform;
        body.SetParent(visual, false);
        body.localScale = bodyScale;
        foreach (var p in parts)
            Shape(p.name, p.sprite, Hex(p.hex, p.alpha), p.pos, p.scale, "Characters", p.order, body, p.rot, true);
        root.AddComponent<Animator>().runtimeAnimatorController = characterController;
        CharacterArt(root, body, artKey);
        return root;
    }

    static NPC Npc(string name, string speaker, float x, Transform parent, Part[] parts, Vector3 bodyScale,
                   string[] intro, string[] repeat, string[] thanks, ItemId wanted, ItemId reward)
    {
        // NPCs face left, towards Rafeef, who always comes from the left (interact point at -1.2).
        var go = Character(name, name, new Vector3(x, -2.5f, 0f), parent, parts, new Vector3(-Mathf.Abs(bodyScale.x), bodyScale.y, bodyScale.z), out _);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true; col.size = new Vector2(1f, 2.2f); col.offset = new Vector2(0f, 1.1f);
        var npc = go.AddComponent<NPC>();
        npc.displayName = speaker;
        npc.introLines = (string[])intro.Clone(); npc.repeatLines = (string[])repeat.Clone(); npc.thanksLines = (string[])thanks.Clone();
        npc.wantedItem = wanted; npc.rewardItem = reward;
        npc.interactPoint = Point(go.transform, -1.2f);   // the player stands to the left
        return npc;
    }

    static Part[] RafeefParts() => new[]
    {
        P("Shadow", circle, "#000000", 0f, 0.02f, 0.9f, 0.15f, 0, 0f, 0.2f),
        P("Dress", square, "#1D3557", 0f, 0.75f, 0.8f, 1.5f, 1),
        P("Belt", square, "#E9C46A", 0f, 1.05f, 0.8f, 0.08f, 2),
        P("Scarf", circle, "#2B2B2B", 0f, 1.85f, 0.75f, 0.8f, 3),
        P("Face", circle, "#D8A77A", 0.05f, 1.82f, 0.5f, 0.5f, 4),
        P("Bag", square, "#8B5A2B", 0.35f, 1.0f, 0.3f, 0.4f, 5),
        P("Brush", square, "#6B4A2E", -0.45f, 1.15f, 0.06f, 0.6f, 5, 35f),
        P("BrushTip", circle, "#C0392B", -0.62f, 1.4f, 0.12f, 0.12f, 6),
    };

    static Part[] HamdanParts() => new[]
    {
        P("Shadow", circle, "#000000", 0f, 0.02f, 0.9f, 0.15f, 0, 0f, 0.2f),
        P("Body", square, "#7A6A4F", 0f, 0.75f, 0.8f, 1.5f, 1),
        P("ScarfWhite", circle, "#F2EFE8", 0f, 1.9f, 0.8f, 0.82f, 2),
        P("ScarfRed", circle, "#C0392B", 0f, 1.95f, 0.72f, 0.7f, 3),
        P("Face", circle, "#D8A77A", 0.05f, 1.82f, 0.5f, 0.5f, 4),
        P("Stick", square, "#6B4A2E", 0.5f, 0.85f, 0.06f, 1.6f, 5),
    };

    static Part[] SaeedParts() => new[]
    {
        P("Shadow", circle, "#000000", 0f, 0.02f, 0.9f, 0.15f, 0, 0f, 0.2f),
        P("Thobe", square, "#F2EFE8", 0f, 0.8f, 0.9f, 1.6f, 1),
        P("Shemagh", circle, "#C0392B", 0f, 1.92f, 0.8f, 0.85f, 2),
        P("ShemaghWhite", square, "#F2EFE8", 0f, 2.12f, 0.75f, 0.12f, 3),
        P("Beard", circle, "#555555", 0.05f, 1.65f, 0.42f, 0.36f, 3),
        P("Face", circle, "#D8A77A", 0.05f, 1.82f, 0.5f, 0.5f, 4),
    };

    static Part[] GrandmotherParts() => new[]
    {
        P("Shadow", circle, "#000000", 0f, 0.02f, 0.9f, 0.15f, 0, 0f, 0.2f),
        P("Abaya", square, "#222222", 0f, 0.75f, 0.8f, 1.5f, 1),
        P("HemRed", square, "#C0392B", 0f, 0.12f, 0.8f, 0.06f, 2),
        P("HemYellow", square, "#F1C40F", 0f, 0.2f, 0.8f, 0.06f, 2),
        P("HemGreen", square, "#27AE60", 0f, 0.28f, 0.8f, 0.06f, 2),
        P("Scarf", circle, "#222222", 0f, 1.85f, 0.75f, 0.8f, 3),
        P("Face", circle, "#D8A77A", 0.05f, 1.82f, 0.5f, 0.5f, 4),
        P("Cane", square, "#6B4A2E", -0.5f, 0.6f, 0.06f, 1.2f, 5, -10f),
    };

    // Drawn facing right; its Body is flipped (scale x -1) so it faces Rafeef until it follows the fig.
    static Part[] BaboonParts() => new[]
    {
        P("Body", circle, "#8D8473", 0f, 0.45f, 1f, 0.8f, 1),
        P("Tail", square, "#8D8473", -0.55f, 0.7f, 0.1f, 0.6f, 0, 30f),
        P("Head", circle, "#8D8473", 0.45f, 0.85f, 0.55f, 0.55f, 2),
        P("Muzzle", circle, "#D79B8F", 0.65f, 0.8f, 0.3f, 0.2f, 3),
    };

    // =====================================================================================
    // Scene, prefab and timeline helpers
    // =====================================================================================

    static Camera NewCamera(Color background, float x, bool levelCamera)
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(x, levelCamera ? LevelCameraY : 0f, -10f);
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = background;
        go.AddComponent<AudioListener>();
        if (levelCamera)
        {
            go.AddComponent<CameraFollow>();
            var click = go.AddComponent<ClickController>();
            click.cam = cam;
            click.pointerCursor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{FinalDir}/Cursors/pointer.png");
            click.handCursor = AssetDatabase.LoadAssetAtPath<Texture2D>($"{FinalDir}/Cursors/hand.png");

            // Keyboard interaction: outline + bubble (icon and Enter key) above the nearest object, Enter uses it.
            var prompt = go.AddComponent<InteractionPrompt>();
            string[] kinds = { "pickup", "talk", "give", "inspect", "use", "mix", "paint", "open_close", "go" };
            for (int i = 0; i < kinds.Length; i++)
            {
                prompt.normal[i] = FinalSprite("Prompts/" + kinds[i]);
                prompt.pressed[i] = FinalSprite("Prompts/" + kinds[i] + "_pressed");
            }
            prompt.outline = FinalSprite("Highlight/square");
        }
        return cam;
    }

    static void NewEventSystem() => new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

    static GameObject Instance(GameObject prefab, Transform parent)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(Need(prefab, "prefab"));
        if (parent) go.transform.SetParent(parent, false);
        return go;
    }

    // Field changes on a prefab instance must be recorded, or they are lost when the scene is saved.
    static void Record(Object o)
    {
        EditorUtility.SetDirty(o);
        if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }

    static T Find<T>(GameObject root, string path) where T : Component
    {
        var t = root.transform.Find(path);
        if (t == null) throw new BuildError($"{root.name}: child '{path}' not found");
        if (typeof(T) == typeof(Transform)) return t as T;
        return Need(t.GetComponent<T>(), $"{typeof(T).Name} on {root.name}/{path}");
    }

    static void Save(UnityEngine.SceneManagement.Scene scene, string path)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene, path)) throw new BuildError("Could not save scene " + path);
    }

    static TimelineAsset NewTimeline(string name)
    {
        string path = $"{TimelineDir}/{name}.playable";
        AssetDatabase.DeleteAsset(path);
        var tl = ScriptableObject.CreateInstance<TimelineAsset>();
        AssetDatabase.CreateAsset(tl, path);
        return tl;
    }

    // Saves a clip whose curves are already set, replacing an older one at the same path.
    static void SaveClip(AnimationClip clip)
    {
        string path = $"{TimelineDir}/{clip.name}.anim";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
    }

    // 0, height, 0, height ... every half period: the little bob of a walk.
    static AnimationCurve Bounce(float length, float period, float height)
    {
        var keys = new List<Keyframe>();
        float half = period / 2f;
        for (int k = 0; k * half <= length + 0.001f; k++)
            keys.Add(new Keyframe(k * half, k % 2 == 1 ? height : 0f));
        return new AnimationCurve(keys.ToArray());
    }

    static PlayableDirector NewDirector(string name, TimelineAsset tl)
    {
        var d = new GameObject(name).AddComponent<PlayableDirector>();
        d.playableAsset = tl;
        d.playOnAwake = false;
        d.extrapolationMode = DirectorWrapMode.None;
        return d;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // =====================================================================================
    // UI helpers
    // =====================================================================================

    static readonly Vector2 Center = new Vector2(0.5f, 0.5f), TopCenter = new Vector2(0.5f, 1f), BottomCenter = new Vector2(0.5f, 0f);
    static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopRight = new Vector2(1f, 1f);

    static Canvas NewCanvas(string name, Transform parent, int sortOrder)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = uiLayer;
        if (parent) go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static RectTransform UIRoot(string name, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = uiLayer;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = uiLayer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    // Anchor and pivot at the same corner/edge, so "pos" is the offset from that corner/edge.
    static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Fill(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Image Img(RectTransform rt, Color color, Sprite sprite = null, bool raycast = true)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite; img.color = color; img.raycastTarget = raycast;
        return img;
    }

    // Delivered UI parts (Assets/Qatt/Art/Final/UI): 9-sliced panels, buttons and slots. Missing files keep flat colors.
    static Sprite UiSprite(string name) => FinalSprite("UI/" + name);

    // A volume slider (gold fill, square handle) that fills from the right like the Arabic text.
    static Slider MakeSlider(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var rt = Place(Rect(name, parent), Center, pos, size);
        Img(Fill(Rect("Background", rt)), new Color(1f, 1f, 1f, 0.22f), null, false);
        var fillArea = Fill(Rect("Fill Area", rt));
        var fill = Fill(Rect("Fill", fillArea));
        Img(fill, Gold, null, false);
        var slideArea = Fill(Rect("Handle Slide Area", rt));
        slideArea.offsetMin = new Vector2(14, 0); slideArea.offsetMax = new Vector2(-14, 0);
        var handle = Place(Rect("Handle", slideArea), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28, size.y + 18));
        Img(handle, Hex("#F6E7B4"));
        var s = rt.gameObject.AddComponent<Slider>();
        s.fillRect = fill; s.handleRect = handle; s.targetGraphic = handle.GetComponent<Image>();
        s.direction = Slider.Direction.RightToLeft;
        s.minValue = 0f; s.maxValue = 1f; s.value = 1f;
        return s;
    }

    // Settings panel (music and effects volume). `parent` is a canvas or the main menu canvas.
    static SettingsUI BuildSettings(Transform parent)
    {
        var dim = Fill(Rect("SettingsPanel", parent));
        Img(dim, new Color(0f, 0f, 0f, 0.7f));
        var box = Place(Rect("Box", dim), Center, Vector2.zero, new Vector2(860, 480));
        Panel(box, 1f);
        Label(box, "Title", Strings.Settings, 46, Gold, TextAlignmentOptions.Center, TopCenter, new Vector2(0, -26), new Vector2(700, 64), true);
        Label(box, "MusicLabel", Strings.MusicVolume, 34, White, TextAlignmentOptions.Right, TopRight, new Vector2(-60, -140), new Vector2(240, 50), true);
        Label(box, "EffectsLabel", Strings.EffectsVolume, 34, White, TextAlignmentOptions.Right, TopRight, new Vector2(-60, -230), new Vector2(240, 50), true);
        var ui = dim.gameObject.AddComponent<SettingsUI>();
        ui.panel = dim.gameObject;
        ui.musicSlider = MakeSlider(box, "MusicSlider", new Vector2(-110, 80), new Vector2(430, 26));
        ui.effectsSlider = MakeSlider(box, "EffectsSlider", new Vector2(-110, -10), new Vector2(430, 26));
        Btn(box, "Close", Strings.Close, BottomCenter, new Vector2(0, 36), new Vector2(300, 74), Gold, Ink, 28, ui.Close);
        return ui;
    }

    static Image Panel(RectTransform rt, float alpha = 1f, bool paper = false, bool raycast = true)
    {
        var s = UiSprite(paper ? "panel_paper" : "panel_dark");
        if (!s) return Img(rt, WithAlpha(paper ? Paper : UiDark, alpha), null, raycast);
        var img = Img(rt, new Color(1f, 1f, 1f, alpha), s, raycast);
        img.type = Image.Type.Sliced;
        finalArtUsed++;
        return img;
    }

    // Horizontal row that starts on the right (right-to-left), children keep their own size.
    static void Row(RectTransform rt, float spacing, TextAnchor align)
    {
        var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.padding = new RectOffset(14, 14, 10, 10);
        h.childAlignment = align;
        h.reverseArrangement = true;
        h.childControlWidth = false; h.childControlHeight = false;
        h.childForceExpandWidth = false; h.childForceExpandHeight = false;
    }

    // Every text is an RTLTextMeshPro (Arabic shaping + right-to-left) using the Arabic SDF font.
    static TMP_Text Label(Transform parent, string name, string text, float size, Color color, TextAlignmentOptions align,
                          Vector2 anchor, Vector2 pos, Vector2 box, bool bold = false, bool autoSize = false)
    {
        var rt = Place(Rect(name, parent), anchor, pos, box);
        var t = rt.gameObject.AddComponent<RTLTextMeshPro>();
        t.font = font;
        size *= TextScale;          // the Bold font is used everywhere and every size is 15 % larger than the first version
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.Farsi = false;            // Arabic letter forms (Farsi = true would turn ي into Persian ی)
        t.PreserveNumbers = true;   // keep Western digits 0-9 (section 16.3)
        if (bold) t.fontStyle = FontStyles.Bold;
        if (autoSize) { t.enableAutoSizing = true; t.fontSizeMin = 22; t.fontSizeMax = size; }
        Txt.Set(t, text);
        return t;
    }

    static Button Btn(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, Vector2 size,
                      Color background, Color textColor, float fontSize, UnityAction onClick, string plate = null)
    {
        var rt = Place(Rect(name, parent), anchor, pos, size);
        var img = Img(rt, background);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        // plate = a folder of 5 states (00 normal, 01 hover, 02 pressed, 03 disabled): Next, Keep or Clear.
        Func<int, Sprite> state = i => plate != null ? UiSprite($"{plate}/{i:00}") : UiSprite("button_" + i);
        var skin = state(0);
        if (skin)
        {
            // Delivered button art: normal, hover, pressed and disabled frames swap on the same image.
            img.sprite = skin; img.type = Image.Type.Sliced; img.color = Color.white;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { highlightedSprite = state(1), pressedSprite = state(2), selectedSprite = state(4) ? state(4) : state(1), disabledSprite = state(3) };
            textColor = Hex("#F6E7B4");
            finalArtUsed++;
        }
        if (onClick != null) UnityEventTools.AddPersistentListener(b.onClick, onClick);
        var label = Label(rt, "Label", text, fontSize, textColor, TextAlignmentOptions.Center, Center, Vector2.zero, size, true);
        Fill(label.rectTransform);
        return b;
    }

    static Color Hex(string hex, float alpha = 1f)
    {
        if (!ColorUtility.TryParseHtmlString(hex, out var c)) throw new BuildError("Bad color " + hex);
        c.a = alpha;
        return c;
    }

    static Color WithAlpha(Color c, float a) { c.a = a; return c; }
}

