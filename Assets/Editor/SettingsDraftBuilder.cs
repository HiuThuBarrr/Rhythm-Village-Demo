using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Linq;

public static class SettingsDraftBuilder
{
    private const string RootName = "Settings_UI_Draft";
    private const string BackdropPath = "Assets/Art/UI/SettingsVillageBackdrop.png";
    private const string MapIllustrationPath = "Assets/Art/UI/VillageMapIllustration.png";
    private const string CollectionIconSheetPath = "Assets/Resources/Icons/CollectionIcons.png";
    private const string CollectionPortraitPath = "Assets/Art/UI/CollectionTravelerPortrait.png";
    private const string FontPath = "Assets/Art/UI/Fonts/Segoe UI Bold SDF.asset";
    private const string CanvasVillagePath = "Assets/Prefabs/UI/Canvas_Village.prefab";
    private const string PanelSettingsPath = "Assets/Prefabs/UI/Panel_Settings.prefab";
    private const string FontsFolder = "Assets/Art/UI/Fonts";
    private const string MyriadSourcePath = FontsFolder + "/MyriadPro-Regular.otf";
    private const string RospelSourcePath = FontsFolder + "/Rospel-BF6ac661bc50800.otf";
    private const string SegoeBoldSourcePath = FontsFolder + "/segoeuib.ttf";
    private const string SegoeSymbolsSourcePath = FontsFolder + "/seguisym.ttf";
    private const string MyriadAssetPath = FontsFolder + "/MyriadPro SDF.asset";
    private const string RospelAssetPath = FontsFolder + "/Rospel SDF.asset";
    private const string SegoeBoldAssetPath = FontsFolder + "/Segoe UI Bold SDF.asset";
    private const string SegoeSymbolsAssetPath = FontsFolder + "/Segoe UI Symbols SDF.asset";

    private static readonly Color Navy = Hex("#20384B");
    private static readonly Color NavyDeep = Hex("#142B3B");
    private static readonly Color Gold = Hex("#F0D18E");
    private static readonly Color Brown = Hex("#94643B");
    private static readonly Color Cream = Hex("#F1E2C8");
    private static readonly Color WhiteWarm = Hex("#FFF5E3");

    private static readonly string[] CollectionSpriteNames =
    {
        "collectible_metronome", "collectible_lute", "collectible_mushroom", "collectible_clover",
        "collectible_drum", "collectible_music_key", "collectible_record", "collectible_harmony_badge",
        "collectible_travel_hat", "collectible_disguise_hat", "collectible_tone_fish", "collectible_bell"
    };

    [MenuItem("Tools/Rhythm Village/Build Collection Panel In Canvas Village")]
    private static void BuildCollectionPanelInCanvasVillage()
    {
        AssetDatabase.Refresh();
        PrepareCollectionIcons();
        PrepareCollectionPortrait();

        TMP_FontAsset headingFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        TMP_FontAsset bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontsFolder + "/MyriadPro SDF.asset");
        if (bodyFont == null) bodyFont = headingFont;
        GameObject canvasRoot = PrefabUtility.LoadPrefabContents(CanvasVillagePath);
        try
        {
            Transform menuRoot = canvasRoot.transform.Find("MenuRoot");
            Transform panel = menuRoot != null ? menuRoot.Find("Panel_Collection") : null;
            Transform grid = panel != null ? panel.Find("Grid_Items") : null;
            Transform details = panel != null ? panel.Find("DetailBox") : null;
            CollectionTabController controller = panel != null ? panel.GetComponent<CollectionTabController>() : null;
            if (panel == null || grid == null || details == null || controller == null)
                throw new System.InvalidOperationException("Canvas_Village is missing MenuRoot/Panel_Collection, Grid_Items, DetailBox, or CollectionTabController.");

            RectTransform panelRect = (RectTransform)panel;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = Vector2.zero;

            Button filterAll = panel.Find("Btn_FilterAll")?.GetComponent<Button>();
            Button filterInstrument = panel.Find("Btn_FilterInstrument")?.GetComponent<Button>();
            Button filterAccessory = panel.Find("Btn_FilterAccessory")?.GetComponent<Button>();
            Button filterRelic = panel.Find("Btn_FilterRelic")?.GetComponent<Button>();
            Image detailIcon = details.Find("Img_DetailIcon")?.GetComponent<Image>();
            TextMeshProUGUI detailCategory = details.Find("Txt_DetailCategory")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI detailName = details.Find("Txt_DetailName")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI detailDesc = details.Find("Txt_DetailDesc")?.GetComponent<TextMeshProUGUI>();
            TextMeshProUGUI detailSource = details.Find("Txt_DetailSource")?.GetComponent<TextMeshProUGUI>();
            Button equip = details.Find("Btn_Equip")?.GetComponent<Button>();
            TextMeshProUGUI equipText = equip != null ? equip.transform.Find("Txt_BtnEquip")?.GetComponent<TextMeshProUGUI>() : null;
            Transform newBadge = details.Find("Badge_DetailNew");
            if (filterAll == null || filterInstrument == null || filterAccessory == null || filterRelic == null || detailIcon == null || detailCategory == null || detailName == null || detailDesc == null || detailSource == null || equip == null || equipText == null || newBadge == null)
                throw new System.InvalidOperationException("Panel_Collection is missing one or more original filter/detail controls.");

            // Keep the original filter controls, item grid, item slots, details fields, and controller.
            // Keep the original top navigation and its selected-tab underline under TopBar.
            if (panel.Find("Collection_Selected_Underline") == null)
                CreateImage("Collection_Selected_Underline", panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-115f, -82f), new Vector2(136f, 3f), Gold);
            Transform mapPanel = menuRoot.Find("Panel_Map");
            if (mapPanel != null && mapPanel.Find("Map_Selected_Underline") == null)
                CreateImage("Map_Selected_Underline", mapPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(115f, -82f), new Vector2(92f, 3f), Gold);

            Image sidebar = panel.Find("Sidebar_Backdrop")?.GetComponent<Image>();
            if (sidebar == null)
                sidebar = CreateImage("Sidebar_Backdrop", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(66f, -270f), new Vector2(225f, 656f), new Color32(24, 45, 61, 235));
            else
            {
                PlaceTopLeft((RectTransform)sidebar.transform, 66f, 270f, new Vector2(225f, 656f), new Vector2(0f, 1f));
                sidebar.color = new Color32(24, 45, 61, 235);
            }
            sidebar.raycastTarget = false;
            sidebar.transform.SetAsFirstSibling();

            SetCollectionFilter(filterAll, "[]   TẤT CẢ", new Vector2(14f, -34f), headingFont, true);
            SetCollectionFilter(filterInstrument, "♫   NHẠC CỤ", new Vector2(14f, -132f), headingFont, false);
            SetCollectionFilter(filterAccessory, "+   PHỤ KIỆN", new Vector2(14f, -230f), headingFont, false);
            SetCollectionFilter(filterRelic, "*   KỲ VẬT", new Vector2(14f, -328f), headingFont, false);

            Image sidebarDivider = CreateImageIfMissing("Sidebar_Divider", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(88f, -724f), new Vector2(190f, 1.2f), new Color32(240, 209, 142, 95));
            sidebarDivider.raycastTarget = false;
            Image portrait = panel.Find("Portrait_Traveler")?.GetComponent<Image>();
            if (portrait == null)
                portrait = CreateImage("Portrait_Traveler", panel, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(178f, 90f), new Vector2(148f, 150f), Color.white);
            else PlaceBottomCenter((RectTransform)portrait.transform, 178f, 90f, new Vector2(148f, 150f));
            portrait.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CollectionPortraitPath);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            CreateTextIfMissing("Txt_TravelerLabel", "LỮ HÀNH", panel, headingFont, 18f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(178f, 26f), new Vector2(190f, 30f), new Vector2(0f, 0f), new Vector2(0f, 0f));

            CreateTextIfMissing("Txt_CollectionPageTitle", "BỘ SƯU TẬP", panel, headingFont, 48f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(66f, -144f), new Vector2(700f, 70f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            CreateTextIfMissing("Txt_CollectionPageSubtitle", "Những giai điệu bạn mang theo.", panel, bodyFont, 25f, new Color32(215, 229, 231, 255), FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(66f, -212f), new Vector2(800f, 42f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            CreateTextIfMissing("Txt_CollectionCount", "12 KỶ VẬT", panel, headingFont, 24f, Gold, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(775f, -212f), new Vector2(260f, 42f), new Vector2(0f, 1f), new Vector2(0f, 1f), 1f);

            RectTransform gridRect = (RectTransform)grid;
            PlaceTopLeft(gridRect, 322f, 270f, new Vector2(904f, 642f), new Vector2(0f, 1f));
            Image gridImage = grid.GetComponent<Image>();
            if (gridImage != null)
            {
                gridImage.color = Color.clear;
                gridImage.raycastTarget = false;
            }
            GridLayoutGroup layout = grid.GetComponent<GridLayoutGroup>();
            if (layout == null) layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.cellSize = new Vector2(208f, 198f);
            layout.spacing = new Vector2(24f, 24f);
            layout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            layout.startAxis = GridLayoutGroup.Axis.Horizontal;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;

            CollectionSlotUI[] existingSlots = grid.GetComponentsInChildren<CollectionSlotUI>(true).OrderBy(slot => slot.name).ToArray();
            if (existingSlots.Length == 0)
                throw new System.InvalidOperationException("Grid_Items has no original CollectionSlotUI template.");
            for (int i = existingSlots.Length; i < 12; i++)
            {
                GameObject clone = Object.Instantiate(existingSlots[0].gameObject, grid, false);
                clone.name = "Slot_" + (i + 1).ToString("00");
                existingSlots = grid.GetComponentsInChildren<CollectionSlotUI>(true).OrderBy(slot => slot.name).ToArray();
            }
            existingSlots = grid.GetComponentsInChildren<CollectionSlotUI>(true).OrderBy(slot => slot.name).Take(12).ToArray();
            for (int i = 0; i < existingSlots.Length; i++)
                StyleCollectionSlot(existingSlots[i], i, headingFont);

            Transform detailsTransform = details;
            PlaceTopLeft((RectTransform)detailsTransform, 1282f, 270f, new Vector2(576f, 656f), new Vector2(0f, 1f));
            Image detailsBg = details.GetComponent<Image>();
            if (detailsBg == null) detailsBg = details.gameObject.AddComponent<Image>();
            Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            if (rounded != null)
            {
                detailsBg.sprite = rounded;
                detailsBg.type = Image.Type.Sliced;
            }
            detailsBg.color = new Color32(241, 226, 200, 235);
            detailsBg.raycastTarget = false;

            SetTextRect(detailCategory, new Vector2(32f, -24f), new Vector2(430f, 40f), headingFont, 22f, Brown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft((RectTransform)newBadge, 460f, 28f, new Vector2(84f, 34f), new Vector2(0f, 1f));
            Image detailNewBadgeImage = newBadge.GetComponent<Image>();
            if (detailNewBadgeImage == null) detailNewBadgeImage = newBadge.gameObject.AddComponent<Image>();
            detailNewBadgeImage.color = Gold;
            if (rounded != null) { detailNewBadgeImage.sprite = rounded; detailNewBadgeImage.type = Image.Type.Sliced; }
            TextMeshProUGUI detailNewBadgeText = newBadge.GetComponentInChildren<TextMeshProUGUI>(true);
            if (detailNewBadgeText == null)
                detailNewBadgeText = CreateText("Label", "MỚI", newBadge, headingFont, 17f, Navy, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(84f, 34f), Vector2.zero, Vector2.one);
            SetTextRect(detailNewBadgeText, Vector2.zero, new Vector2(84f, 34f), headingFont, 17f, Navy, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            PlaceTopLeft((RectTransform)detailIcon.transform, 288f, 76f, new Vector2(320f, 290f), new Vector2(0f, 1f));
            detailIcon.preserveAspect = true;
            detailIcon.raycastTarget = false;
            Image detailDivider = details.Find("Detail_Divider")?.GetComponent<Image>();
            if (detailDivider == null)
                detailDivider = CreateImage("Detail_Divider", details, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -350f), new Vector2(-64f, 1.4f), new Color32(57, 53, 44, 190));
            detailDivider.raycastTarget = false;
            SetTextRect(detailName, new Vector2(32f, -372f), new Vector2(510f, 62f), headingFont, 34f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            SetTextRect(detailDesc, new Vector2(32f, -437f), new Vector2(510f, 82f), bodyFont, 22f, Navy, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            SetTextRect(detailSource, new Vector2(32f, -526f), new Vector2(510f, 42f), bodyFont, 19f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft((RectTransform)equip.transform, 32f, 588f, new Vector2(512f, 54f), new Vector2(0f, 1f));
            Image equipImage = equip.GetComponent<Image>();
            if (equipImage != null)
            {
                equipImage.color = Gold;
                if (rounded != null) { equipImage.sprite = rounded; equipImage.type = Image.Type.Sliced; }
            }
            equip.navigation = new Navigation { mode = Navigation.Mode.None };
            SetTextRect(equipText, Vector2.zero, new Vector2(512f, 54f), headingFont, 24f, Navy, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

            Image footerDivider = CreateImageIfMissing("Collection_Footer_Divider", panel, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 112f), new Vector2(0f, 1.5f), new Color32(24, 31, 34, 210));
            footerDivider.raycastTarget = false;
            CreateImageIfMissing("Collection_ESC_Key", panel, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(66f, 32f), new Vector2(64f, 38f), new Color32(31, 55, 71, 225));
            CreateTextIfMissing("Collection_ESC_Label", "ESC", panel, headingFont, 17f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(66f, 32f), new Vector2(64f, 38f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            CreateTextIfMissing("Collection_Back_Label", "Quay lại", panel, headingFont, 21f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(144f, 32f), new Vector2(220f, 38f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            CreateImageIfMissing("Collection_Enter_Key", panel, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-424f, 32f), new Vector2(64f, 38f), new Color32(31, 55, 71, 225));
            CreateTextIfMissing("Collection_Enter_Label", "ENTER", panel, bodyFont, 15f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(-424f, 32f), new Vector2(64f, 38f), new Vector2(1f, 0f), new Vector2(1f, 0f));
            CreateTextIfMissing("Collection_Equip_Hint", "Chọn / trang bị", panel, headingFont, 21f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.MidlineRight, new Vector2(-66f, 32f), new Vector2(320f, 38f), new Vector2(1f, 0f), new Vector2(1f, 0f));

            SerializedObject serialized = new SerializedObject(controller);
            serialized.FindProperty("btnFilterAll").objectReferenceValue = filterAll;
            serialized.FindProperty("btnFilterInstrument").objectReferenceValue = filterInstrument;
            serialized.FindProperty("btnFilterAccessory").objectReferenceValue = filterAccessory;
            serialized.FindProperty("btnFilterRelic").objectReferenceValue = filterRelic;
            SerializedProperty slotsProperty = serialized.FindProperty("slots");
            slotsProperty.arraySize = existingSlots.Length;
            for (int i = 0; i < existingSlots.Length; i++) slotsProperty.GetArrayElementAtIndex(i).objectReferenceValue = existingSlots[i];
            serialized.FindProperty("txtDetailCategory").objectReferenceValue = detailCategory;
            serialized.FindProperty("badgeDetailNew").objectReferenceValue = newBadge.gameObject;
            serialized.FindProperty("imgDetailIcon").objectReferenceValue = detailIcon;
            serialized.FindProperty("txtDetailName").objectReferenceValue = detailName;
            serialized.FindProperty("txtDetailDesc").objectReferenceValue = detailDesc;
            serialized.FindProperty("txtDetailSource").objectReferenceValue = detailSource;
            serialized.FindProperty("btnEquip").objectReferenceValue = equip;
            serialized.FindProperty("txtBtnEquip").objectReferenceValue = equipText;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(canvasRoot, CanvasVillagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(canvasRoot);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name == "UI_Village_Draft")
        {
            GameObject sceneCanvas = GameObject.Find("Canvas_Village");
            if (sceneCanvas != null && PrefabUtility.IsPartOfPrefabInstance(sceneCanvas))
                PrefabUtility.RevertPrefabInstance(sceneCanvas, InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log("Canvas_Village / MenuRoot / Panel_Collection was rebuilt; all CollectionTabController references are assigned.");
    }

    private static void PrepareCollectionIcons()
    {
        AssetDatabase.ImportAsset(CollectionIconSheetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(CollectionIconSheetPath) as TextureImporter;
        if (importer == null) throw new System.InvalidOperationException("Could not import collection icon sheet: " + CollectionIconSheetPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Compressed;
        Texture2D source = AssetDatabase.LoadAssetAtPath<Texture2D>(CollectionIconSheetPath);
        if (source == null) throw new System.InvalidOperationException("Could not read collection icon sheet pixels.");
        int cellWidth = source.width / 4;
        int cellHeight = source.height / 3;
        SpriteMetaData[] slices = new SpriteMetaData[CollectionSpriteNames.Length];
        for (int index = 0; index < slices.Length; index++)
        {
            int row = index / 4;
            int column = index % 4;
            slices[index] = new SpriteMetaData
            {
                name = CollectionSpriteNames[index],
                rect = new Rect(column * cellWidth, (2 - row) * cellHeight, cellWidth, cellHeight),
                alignment = (int)SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            };
        }
#pragma warning disable 0618
        importer.spritesheet = slices;
#pragma warning restore 0618
        importer.SaveAndReimport();
    }

    private static void PrepareCollectionPortrait()
    {
        AssetDatabase.ImportAsset(CollectionPortraitPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(CollectionPortraitPath) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
    }

    private static void SetCollectionFilter(Button button, string labelText, Vector2 position, TMP_FontAsset font, bool selected)
    {
        PlaceTopLeft((RectTransform)button.transform, position.x, -position.y, new Vector2(196f, 72f), new Vector2(0f, 1f));
        Image image = button.GetComponent<Image>();
        if (image == null) image = button.gameObject.AddComponent<Image>();
        image.color = selected ? new Color32(28, 48, 64, 245) : new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = true;
        Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (rounded != null) { image.sprite = rounded; image.type = Image.Type.Sliced; }
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.16f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.24f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            label.text = labelText;
            label.font = font;
            label.fontSharedMaterial = font.material;
            label.fontSize = 20f;
            label.color = selected ? Gold : WhiteWarm;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform textRect = label.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(4f, 0f);
            textRect.offsetMax = new Vector2(-4f, 0f);
        }
        Outline outline = button.GetComponent<Outline>();
        if (outline == null && selected) outline = button.gameObject.AddComponent<Outline>();
        if (outline != null)
        {
            outline.enabled = selected;
            outline.effectColor = Gold;
            outline.effectDistance = new Vector2(1.4f, -1.4f);
            outline.useGraphicAlpha = false;
        }
    }

    private static void StyleCollectionSlot(CollectionSlotUI slot, int index, TMP_FontAsset font)
    {
        GameObject go = slot.gameObject;
        go.name = "Slot_" + (index + 1).ToString("00");
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        Image card = go.GetComponent<Image>();
        if (card == null) card = go.AddComponent<Image>();
        Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (rounded != null) { card.sprite = rounded; card.type = Image.Type.Sliced; }
        card.color = new Color32(28, 47, 62, 220);
        card.raycastTarget = true;
        Button button = go.GetComponent<Button>();
        if (button == null) button = go.AddComponent<Button>();
        button.targetGraphic = card;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.12f);
        colors.pressedColor = new Color(1f, 1f, 1f, 0.2f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        Outline outline = go.GetComponent<Outline>();
        if (outline == null && index == 0) outline = go.AddComponent<Outline>();
        if (outline != null)
        {
            outline.enabled = index == 0;
            outline.effectColor = Gold;
            outline.effectDistance = new Vector2(1.3f, -1.3f);
            outline.useGraphicAlpha = false;
        }

        Transform icon = go.transform.Find("Img_Icon");
        if (icon != null)
        {
            PlaceTopLeft((RectTransform)icon, 104f, 18f, new Vector2(156f, 125f), new Vector2(0f, 1f));
            Image iconImage = icon.GetComponent<Image>();
            if (iconImage != null) { iconImage.preserveAspect = true; iconImage.raycastTarget = false; }
        }
        Transform name = go.transform.Find("Txt_Name");
        if (name != null)
        {
            PlaceBottomCenter((RectTransform)name, 104f, 4f, new Vector2(198f, 45f));
            TextMeshProUGUI label = name.GetComponent<TextMeshProUGUI>();
            if (label != null)
            {
                label.font = font;
                label.fontSharedMaterial = font.material;
                label.fontSize = 19f;
                label.fontStyle = FontStyles.Bold;
                label.color = WhiteWarm;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.Normal;
                label.raycastTarget = false;
            }
        }
        Transform newBadge = go.transform.Find("Badge_New");
        if (newBadge != null) PlaceTopLeft((RectTransform)newBadge, 158f, 12f, new Vector2(62f, 34f), new Vector2(0f, 1f));
        Transform equippedBadge = go.transform.Find("Badge_Equipped");
        if (equippedBadge != null) PlaceTopLeft((RectTransform)equippedBadge, 156f, 14f, new Vector2(32f, 32f), new Vector2(0f, 1f));
        Transform locked = go.transform.Find("LockedOverlay");
        if (locked != null)
        {
            RectTransform lockRect = (RectTransform)locked;
            lockRect.anchorMin = Vector2.zero;
            lockRect.anchorMax = Vector2.one;
            lockRect.offsetMin = Vector2.zero;
            lockRect.offsetMax = Vector2.zero;
            Image overlay = locked.GetComponent<Image>();
            if (overlay != null) overlay.color = new Color(0.08f, 0.12f, 0.16f, 0.58f);
        }
        SerializedObject serialized = new SerializedObject(slot);
        serialized.FindProperty("btnSlot").objectReferenceValue = button;
        serialized.FindProperty("imgIcon").objectReferenceValue = icon != null ? icon.GetComponent<Image>() : null;
        serialized.FindProperty("txtName").objectReferenceValue = name != null ? name.GetComponent<TextMeshProUGUI>() : null;
        serialized.FindProperty("badgeNew").objectReferenceValue = newBadge != null ? newBadge.gameObject : null;
        serialized.FindProperty("badgeEquipped").objectReferenceValue = equippedBadge != null ? equippedBadge.gameObject : null;
        serialized.FindProperty("lockedOverlay").objectReferenceValue = locked != null ? locked.gameObject : null;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetTextRect(TextMeshProUGUI text, Vector2 position, Vector2 size, TMP_FontAsset font, float fontSize, Color color, FontStyles style, TextAlignmentOptions alignment, Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        Vector2 min = anchorMin ?? new Vector2(0f, 1f);
        Vector2 max = anchorMax ?? min;
        RectTransform rect = text.rectTransform;
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = min == Vector2.one ? Vector2.one : (min == new Vector2(0.5f, 0.5f) ? min : min);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        text.font = font;
        text.fontSharedMaterial = font.material;
        text.fontSize = fontSize;
        text.color = color;
        text.fontStyle = style;
        text.alignment = alignment;
        text.textWrappingMode = alignment == TextAlignmentOptions.TopLeft ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.raycastTarget = false;
    }

    private static void CreateTextIfMissing(string name, string value, Transform parent, TMP_FontAsset font, float size, Color color, FontStyles style, TextAlignmentOptions alignment, Vector2 position, Vector2 dimensions, Vector2 min, Vector2 max, float spacing = 0f)
    {
        if (parent.Find(name) != null) return;
        CreateText(name, value, parent, font, size, color, style, alignment, position, dimensions, min, max, spacing);
    }

    private static Image CreateImageIfMissing(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color color)
    {
        Transform existing = parent.Find(name);
        if (existing == null) return CreateImage(name, parent, anchorMin, anchorMax, pivot, position, size, color);
        RectTransform rect = (RectTransform)existing;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = existing.GetComponent<Image>();
        if (image == null) image = existing.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static void PlaceBottomCenter(RectTransform rect, float x, float bottom, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(x, bottom);
        rect.sizeDelta = size;
    }

    [MenuItem("Tools/Rhythm Village/Build Map Panel In Canvas Village")]
    private static void BuildMapPanelInCanvasVillage()
    {
        AssetDatabase.Refresh();
        PrepareMapIllustration();
        TMP_FontAsset headingFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        TMP_FontAsset bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontsFolder + "/MyriadPro SDF.asset");
        if (bodyFont == null) bodyFont = headingFont;

        GameObject canvasRoot = PrefabUtility.LoadPrefabContents(CanvasVillagePath);
        try
        {
            Transform menuRoot = canvasRoot.transform.Find("MenuRoot");
            Transform mapPanel = menuRoot != null ? menuRoot.Find("Panel_Map") : null;
            if (mapPanel == null)
                throw new System.InvalidOperationException("Canvas_Village is missing MenuRoot/Panel_Map.");

            MapTabController controller = mapPanel.GetComponent<MapTabController>();
            Transform mapBackground = FindDeepChild(mapPanel, "MapBackground");
            Transform currentLocation = FindDeepChild(mapPanel, "Txt_CurrentLocation");
            Transform objectiveTitle = FindDeepChild(mapPanel, "Txt_NextObjectiveTitle");
            Transform objectiveDesc = FindDeepChild(mapPanel, "Txt_NextObjectiveDesc");
            Transform progress = FindDeepChild(mapPanel, "Txt_ChallengeProgress");
            if (controller == null || mapBackground == null || currentLocation == null || objectiveTitle == null || objectiveDesc == null || progress == null)
                throw new System.InvalidOperationException("Panel_Map is missing its original controller, map art, or text fields.");

            RectTransform panelRect = (RectTransform)mapPanel;
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            panelRect.sizeDelta = Vector2.zero;

            mapBackground.SetParent(mapPanel, false);
            currentLocation.SetParent(mapPanel, false);
            objectiveTitle.SetParent(mapPanel, false);
            objectiveDesc.SetParent(mapPanel, false);
            progress.SetParent(mapPanel, false);

            foreach (Transform child in mapPanel.Cast<Transform>().ToArray())
            {
                if (child == mapBackground || child == currentLocation || child == objectiveTitle || child == objectiveDesc || child == progress)
                    continue;
                Object.DestroyImmediate(child.gameObject);
            }

            Image frame = CreateImage("Map_Frame", mapPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(66f, -282f), new Vector2(1240f, 660f), NavyDeep);
            frame.raycastTarget = false;
            Image mapImage = mapBackground.GetComponent<Image>();
            mapBackground.SetParent(frame.transform, false);
            RectTransform mapRect = (RectTransform)mapBackground;
            mapRect.anchorMin = Vector2.zero;
            mapRect.anchorMax = Vector2.one;
            mapRect.pivot = new Vector2(0.5f, 0.5f);
            mapRect.anchoredPosition = Vector2.zero;
            mapRect.sizeDelta = new Vector2(-28f, -28f);
            mapImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MapIllustrationPath);
            mapImage.color = Color.white;
            mapImage.preserveAspect = true;
            mapImage.raycastTarget = false;
            mapBackground.SetAsLastSibling();

            CreateText("Txt_MapPageTitle", "BẢN ĐỒ NGÔI LÀNG", mapPanel, headingFont, 48f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(66f, -144f), new Vector2(900f, 70f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            CreateText("Txt_MapPageSubtitle", "Theo dấu những giai điệu còn ngủ.", mapPanel, bodyFont, 25f, new Color32(215, 229, 231, 255), FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(66f, -212f), new Vector2(800f, 42f), new Vector2(0f, 1f), new Vector2(0f, 1f));

            Image infoPanel = CreateImage("Map_Info_Panel", mapPanel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1330f, -282f), new Vector2(524f, 660f), Cream);
            infoPanel.raycastTarget = false;
            Transform info = infoPanel.transform;
            CreateText("Txt_ObjectiveSection", "MỤC TIÊU TIẾP THEO", info, headingFont, 25f, Brown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(34f, -32f), new Vector2(450f, 42f), new Vector2(0f, 1f), new Vector2(0f, 1f), 1f);
            ReparentAndPlace(objectiveTitle, info, new Vector2(34f, -102f), new Vector2(456f, 74f), headingFont, 36f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            ReparentAndPlace(objectiveDesc, info, new Vector2(34f, -182f), new Vector2(452f, 104f), bodyFont, 23f, Navy, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            Image divider = CreateImage("Info_Divider", info, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -290f), new Vector2(-68f, 1.5f), new Color32(57, 53, 44, 190));
            divider.raycastTarget = false;
            CreateText("Txt_ProgressSection", "TIẾN TRÌNH", info, headingFont, 24f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(34f, -322f), new Vector2(450f, 40f), new Vector2(0f, 1f), new Vector2(0f, 1f), 1f);
            ReparentAndPlace(progress, info, new Vector2(34f, -372f), new Vector2(450f, 62f), headingFont, 34f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);

            Image progressTrack = CreateImage("Progress_Track", info, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(34f, -430f), new Vector2(456f, 5f), Navy);
            progressTrack.raycastTarget = false;
            Image progressAccent = CreateImage("Progress_Accent", progressTrack.transform, Vector2.zero, new Vector2(0.34f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero, Gold);
            progressAccent.raycastTarget = false;

            CreateText("Txt_CompletedLegend", "Đã hoàn thành", info, headingFont, 22f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(34f, -478f), new Vector2(450f, 42f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            CreateText("Txt_AvailableLegend", "●   Có thể khám phá", info, headingFont, 22f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(34f, -534f), new Vector2(450f, 42f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            CreateText("Txt_LockedLegend", "Chưa mở khóa", info, headingFont, 22f, new Color32(91, 101, 101, 255), FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(34f, -590f), new Vector2(450f, 42f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            ReparentAndPlace(currentLocation, info, new Vector2(34f, -636f), new Vector2(456f, 38f), headingFont, 19f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);

            Image footerDivider = CreateImage("Map_Footer_Divider", mapPanel, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 112f), new Vector2(0f, 1.5f), new Color32(24, 31, 34, 210));
            footerDivider.raycastTarget = false;
            CreateImage("Map_ESC_Key", mapPanel, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(66f, 32f), new Vector2(64f, 38f), new Color32(31, 55, 71, 225));
            CreateText("Map_ESC_Label", "ESC", mapPanel, headingFont, 17f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(66f, 32f), new Vector2(64f, 38f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            CreateText("Map_Back_Label", "Quay lại", mapPanel, headingFont, 21f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(144f, 32f), new Vector2(220f, 38f), new Vector2(0f, 0f), new Vector2(0f, 0f));
            CreateImage("Map_M_Key", mapPanel, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-347f, 32f), new Vector2(64f, 38f), new Color32(31, 55, 71, 225));
            CreateText("Map_M_Label", "M", mapPanel, headingFont, 19f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(-347f, 32f), new Vector2(64f, 38f), new Vector2(1f, 0f), new Vector2(1f, 0f));
            CreateText("Map_Close_Label", "Đóng bản đồ", mapPanel, headingFont, 21f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.MidlineRight, new Vector2(-66f, 32f), new Vector2(260f, 38f), new Vector2(1f, 0f), new Vector2(1f, 0f));

            MapLocationPin[] pins = mapBackground.GetComponentsInChildren<MapLocationPin>(true);
            foreach (MapLocationPin pin in pins)
            {
                RectTransform pinRect = (RectTransform)pin.transform;
                pinRect.anchorMin = new Vector2(0.5f, 0.5f);
                pinRect.anchorMax = new Vector2(0.5f, 0.5f);
                pinRect.sizeDelta = new Vector2(92f, 92f);
                if (pin.locationId == "loc_gate") pinRect.anchoredPosition = new Vector2(30f, -230f);
                else if (pin.locationId == "loc_windmill") pinRect.anchoredPosition = new Vector2(365f, -5f);
            }

            SerializedObject serialized = new SerializedObject(controller);
            SerializedProperty pinsProperty = serialized.FindProperty("mapPins");
            pinsProperty.arraySize = pins.Length;
            for (int i = 0; i < pins.Length; i++) pinsProperty.GetArrayElementAtIndex(i).objectReferenceValue = pins[i];
            serialized.FindProperty("txtNextObjectiveTitle").objectReferenceValue = objectiveTitle.GetComponent<TextMeshProUGUI>();
            serialized.FindProperty("txtNextObjectiveDesc").objectReferenceValue = objectiveDesc.GetComponent<TextMeshProUGUI>();
            serialized.FindProperty("txtChallengeProgress").objectReferenceValue = progress.GetComponent<TextMeshProUGUI>();
            serialized.FindProperty("txtCurrentLocation").objectReferenceValue = currentLocation.GetComponent<TextMeshProUGUI>();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            frame.transform.SetSiblingIndex(1);
            infoPanel.transform.SetAsLastSibling();
            PrefabUtility.SaveAsPrefabAsset(canvasRoot, CanvasVillagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(canvasRoot);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Canvas_Village / MenuRoot / Panel_Map was rebuilt while preserving MapTabController and MapLocationPin data.");
    }

    private static void ReparentAndPlace(Transform target, Transform parent, Vector2 topLeftPosition, Vector2 size, TMP_FontAsset font, float fontSize, Color color, FontStyles style, TextAlignmentOptions alignment)
    {
        target.SetParent(parent, false);
        RectTransform rect = (RectTransform)target;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = topLeftPosition;
        rect.sizeDelta = size;
        TextMeshProUGUI text = target.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSharedMaterial = font.material;
        text.fontSize = fontSize;
        text.color = color;
        text.fontStyle = style;
        text.alignment = alignment;
        text.textWrappingMode = alignment == TextAlignmentOptions.TopLeft ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        EditorUtility.SetDirty(text);
    }

    private static Transform FindDeepChild(Transform root, string childName)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(transform => transform.name == childName);
    }

    private static void PrepareMapIllustration()
    {
        AssetDatabase.ImportAsset(MapIllustrationPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(MapIllustrationPath) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = false;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.SaveAndReimport();
    }

    [MenuItem("Tools/Rhythm Village/Apply Uploaded UI Fonts")]
    private static void ApplyUploadedFonts()
    {
        AssetDatabase.Refresh();
        string vietnameseCharacters = "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯưẠạẢảẤấẦầẨẩẪẫẬậẮắẰằẲẳẴẵẶặẸẹẺẻẼẽẾếỀềỂểỄễỆệỈỉỊịỌọỎỏỐốỒồỔổỖỗỘộỚớỜờỞởỠỡỢợỤụỦủỨứỪừỬửỮữỰựỲỳỴỵỶỷỸỹ";
        string bodyCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,:;'-+−%&()" + vietnameseCharacters;
        TMP_FontAsset myriad = EnsureFontAsset(MyriadSourcePath, MyriadAssetPath, bodyCharacters);
        TMP_FontAsset rospel = EnsureFontAsset(RospelSourcePath, RospelAssetPath, "0123456789%");
        TMP_FontAsset segoeBold = EnsureFontAsset(SegoeBoldSourcePath, SegoeBoldAssetPath, bodyCharacters);
        TMP_FontAsset segoeSymbols = EnsureFontAsset(SegoeSymbolsSourcePath, SegoeSymbolsAssetPath, "♪♫☼");

        ApplyFontsToPanelSettings(myriad, rospel, segoeBold, segoeSymbols);
        ApplyFontToCanvasVillageNav(segoeBold);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Scene scene = SceneManager.GetActiveScene();
        if (scene.name == "UI_Village_Draft")
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("Uploaded fonts applied: Segoe UI Bold for headings, Myriad Pro for text, Rospel for numeric values, Segoe UI Symbols for icons.");
    }

    private static TMP_FontAsset EnsureFontAsset(string sourcePath, string assetPath, string characters)
    {
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (fontAsset == null)
        {
            Font source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null)
                throw new System.InvalidOperationException("Font source could not be imported: " + sourcePath);

            fontAsset = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (fontAsset == null)
                throw new System.InvalidOperationException("TextMesh Pro could not create a font asset from: " + sourcePath);

            fontAsset.name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            AssetDatabase.CreateAsset(fontAsset, assetPath);
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

            SerializedObject serialized = new SerializedObject(fontAsset);
            serialized.FindProperty("m_SourceFontFileGUID").stringValue = AssetDatabase.AssetPathToGUID(sourcePath);
            SerializedProperty editorRef = serialized.FindProperty("m_SourceFontFile_EditorRef");
            if (editorRef != null) editorRef.objectReferenceValue = source;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        if (!string.IsNullOrEmpty(characters) && !fontAsset.TryAddCharacters(new string(characters.Distinct().ToArray()), out string missingCharacters))
            Debug.LogWarning("Font " + fontAsset.name + " is missing glyphs: " + missingCharacters, fontAsset);
        EditorUtility.SetDirty(fontAsset);
        return fontAsset;
    }

    private static void ApplyFontsToPanelSettings(TMP_FontAsset body, TMP_FontAsset numeric, TMP_FontAsset headings, TMP_FontAsset symbols)
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PanelSettingsPath);
        try
        {
            foreach (TextMeshProUGUI text in prefabRoot.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                string name = text.gameObject.name;
                TMP_FontAsset chosen = headings;
                if (name == "Icon") chosen = symbols;
                else if (name.EndsWith("_Percent")) chosen = numeric;
                else if (name == "ESC_Label" || name == "Done_Label" || name == "Offset_Value") chosen = body;

                text.font = chosen;
                text.fontSharedMaterial = chosen.material;
                text.fontStyle = name == "Page_Title" || name == "Card_Title" || name == "Volume_Section" || name == "Offset_Title" || name == "ReduceMotion_Title" || name == "ESC_Label" || name == "Done_Label" || name == "Label" || name == "Minus" || name == "Plus" || name == "Toggle_Label" ? FontStyles.Bold : FontStyles.Normal;
                EditorUtility.SetDirty(text);
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PanelSettingsPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    private static void ApplyFontToCanvasVillageNav(TMP_FontAsset font)
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(CanvasVillagePath);
        try
        {
            Transform topBar = prefabRoot.transform.Find("MenuRoot/TopBar");
            if (topBar != null)
            {
                foreach (TextMeshProUGUI text in topBar.GetComponentsInChildren<TextMeshProUGUI>(true))
                {
                    text.font = font;
                    text.fontSharedMaterial = font.material;
                    text.fontStyle = FontStyles.Bold;
                    EditorUtility.SetDirty(text);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, CanvasVillagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    [MenuItem("Tools/Rhythm Village/Integrate Settings Into Canvas Village")]
    private static void IntegrateIntoCanvasVillage()
    {
        PrepareBackdrop();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        GameObject settingsRoot = PrefabUtility.LoadPrefabContents(PanelSettingsPath);
        try
        {
            SettingsTabController controller = settingsRoot.GetComponent<SettingsTabController>();
            if (controller == null)
                controller = settingsRoot.AddComponent<SettingsTabController>();

            for (int i = settingsRoot.transform.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(settingsRoot.transform.GetChild(i).gameObject);

            BuildPageTitle(settingsRoot.transform, font);
            BuildSidebar(settingsRoot.transform, font);
            BuildAudioCard(settingsRoot.transform, font, controller);
            BuildFooter(settingsRoot.transform, font, controller);
            PrefabUtility.SaveAsPrefabAsset(settingsRoot, PanelSettingsPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(settingsRoot);
        }

        GameObject canvasRoot = PrefabUtility.LoadPrefabContents(CanvasVillagePath);
        try
        {
            Transform menuRoot = canvasRoot.transform.Find("MenuRoot");
            if (menuRoot == null)
                throw new System.InvalidOperationException("Canvas_Village is missing MenuRoot.");

            Transform settingsPanel = menuRoot.Find("Panel_Settings");
            if (settingsPanel == null)
                throw new System.InvalidOperationException("MenuRoot is missing Panel_Settings.");
            RectTransform settingsRect = settingsPanel as RectTransform;
            settingsRect.anchorMin = Vector2.zero;
            settingsRect.anchorMax = Vector2.one;
            settingsRect.pivot = new Vector2(0.5f, 0.5f);
            settingsRect.anchoredPosition = Vector2.zero;
            settingsRect.sizeDelta = Vector2.zero;
            settingsPanel.gameObject.SetActive(true);
            menuRoot.Find("Panel_Collection")?.gameObject.SetActive(false);
            menuRoot.Find("Panel_Map")?.gameObject.SetActive(false);

            for (int i = menuRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = menuRoot.GetChild(i);
                if (child.name == "Village_Backdrop" || child.name == "Backdrop_Tint")
                    Object.DestroyImmediate(child.gameObject);
            }

            Sprite backdropSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackdropPath);
            Image backdrop = CreateImage("Village_Backdrop", menuRoot, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
            backdrop.sprite = backdropSprite;
            backdrop.preserveAspect = false;
            backdrop.raycastTarget = false;

            Image tint = CreateImage("Backdrop_Tint", menuRoot, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.13f, 0.19f, 0.38f));
            tint.raycastTarget = false;
            backdrop.transform.SetAsFirstSibling();
            tint.transform.SetSiblingIndex(1);

            StyleExistingTopBar(menuRoot, AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath));
            AssignCanvasVillageReferences(canvasRoot.transform, menuRoot, settingsPanel);
            PrefabUtility.SaveAsPrefabAsset(canvasRoot, CanvasVillagePath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(canvasRoot);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Scene scene = SceneManager.GetActiveScene();
        if (scene.name == "UI_Village_Draft")
        {
            GameObject draft = GameObject.Find(RootName);
            if (draft != null)
                Object.DestroyImmediate(draft);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        Debug.Log("Settings UI integrated into Canvas_Village / MenuRoot / Panel_Settings.");
    }

    private static void BuildPageTitle(Transform parent, TMP_FontAsset font)
    {
        CreateText("Page_Title", "CÀI ĐẶT", parent, font, 50f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(66f, -150f), new Vector2(480f, 72f), new Vector2(0f, 1f), new Vector2(0f, 1f));
    }

    private static void StyleExistingTopBar(Transform menuRoot, TMP_FontAsset font)
    {
        Transform topBar = menuRoot.Find("TopBar");
        if (topBar == null) return;

        RectTransform barRect = topBar as RectTransform;
        barRect.anchorMin = new Vector2(0f, 1f);
        barRect.anchorMax = new Vector2(1f, 1f);
        barRect.pivot = new Vector2(0.5f, 1f);
        barRect.anchoredPosition = Vector2.zero;
        barRect.sizeDelta = new Vector2(0f, 120f);

        Image barImage = topBar.GetComponent<Image>();
        if (barImage == null) barImage = topBar.gameObject.AddComponent<Image>();
        barImage.color = new Color32(18, 38, 54, 205);
        barImage.raycastTarget = false;

        string[] names = { "Btn_TabExplore", "Btn_TabCollection", "Btn_TabMap", "Btn_TabSettings" };
        string[] labels = { "KHÁM PHÁ", "BỘ SƯU TẬP", "BẢN ĐỒ", "CÀI ĐẶT" };
        float[] centers = { -345f, -115f, 115f, 345f };
        for (int i = 0; i < names.Length; i++)
        {
            Transform buttonTransform = topBar.Find(names[i]);
            if (buttonTransform == null) continue;

            RectTransform buttonRect = buttonTransform as RectTransform;
            buttonRect.anchorMin = new Vector2(0.5f, 1f);
            buttonRect.anchorMax = new Vector2(0.5f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 1f);
            buttonRect.anchoredPosition = new Vector2(centers[i], -22f);
            buttonRect.sizeDelta = new Vector2(220f, 76f);

            Image buttonImage = buttonTransform.GetComponent<Image>();
            if (buttonImage != null) buttonImage.color = new Color(0f, 0f, 0f, 0f);
            Button button = buttonTransform.GetComponent<Button>();
            if (button != null)
            {
                ColorBlock colors = button.colors;
                colors.normalColor = Color.clear;
                colors.highlightedColor = new Color(1f, 1f, 1f, 0.12f);
                colors.pressedColor = new Color(1f, 1f, 1f, 0.2f);
                colors.selectedColor = Color.clear;
                button.colors = colors;
            }

            TextMeshProUGUI label = buttonTransform.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.text = labels[i];
                if (font != null) label.font = font;
                label.color = i == 3 ? Gold : WhiteWarm;
                label.fontSize = 22f;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                RectTransform labelRect = label.rectTransform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = Vector2.zero;
                labelRect.offsetMax = Vector2.zero;
            }
        }

        if (topBar.Find("Settings_Selected_Underline") == null)
            CreateImage("Settings_Selected_Underline", topBar, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(345f, -82f), new Vector2(92f, 3f), Gold);
    }

    private static void AssignCanvasVillageReferences(Transform canvasRoot, Transform menuRoot, Transform settingsPanel)
    {
        VillageUIController villageController = canvasRoot.GetComponent<VillageUIController>();
        if (villageController == null)
            throw new System.InvalidOperationException("Canvas_Village is missing VillageUIController.");

        Transform topBar = menuRoot.Find("TopBar");
        Transform collectionPanel = menuRoot.Find("Panel_Collection");
        Transform mapPanel = menuRoot.Find("Panel_Map");
        Transform hud = canvasRoot.Find("UI_HUD_Quest");
        if (topBar == null || collectionPanel == null || mapPanel == null || hud == null)
            throw new System.InvalidOperationException("Canvas_Village is missing one or more original menu/HUD objects.");

        SerializedObject serialized = new SerializedObject(villageController);
        serialized.FindProperty("txtHudQuestTitle").objectReferenceValue = hud.Find("Txt_QuestTitle")?.GetComponent<TextMeshProUGUI>();
        serialized.FindProperty("txtHudQuestDesc").objectReferenceValue = hud.Find("Txt_QuestDesc")?.GetComponent<TextMeshProUGUI>();
        serialized.FindProperty("menuRoot").objectReferenceValue = menuRoot.gameObject;
        serialized.FindProperty("btnTabExplore").objectReferenceValue = topBar.Find("Btn_TabExplore")?.GetComponent<Button>();
        serialized.FindProperty("btnTabCollection").objectReferenceValue = topBar.Find("Btn_TabCollection")?.GetComponent<Button>();
        serialized.FindProperty("btnTabMap").objectReferenceValue = topBar.Find("Btn_TabMap")?.GetComponent<Button>();
        serialized.FindProperty("btnTabSettings").objectReferenceValue = topBar.Find("Btn_TabSettings")?.GetComponent<Button>();
        serialized.FindProperty("panelCollection").objectReferenceValue = collectionPanel.gameObject;
        serialized.FindProperty("panelMap").objectReferenceValue = mapPanel.gameObject;
        serialized.FindProperty("panelSettings").objectReferenceValue = settingsPanel.gameObject;
        serialized.FindProperty("collectionController").objectReferenceValue = collectionPanel.GetComponentInChildren<CollectionTabController>(true);
        serialized.FindProperty("mapController").objectReferenceValue = mapPanel.GetComponentInChildren<MapTabController>(true);
        serialized.FindProperty("settingsController").objectReferenceValue = settingsPanel.GetComponentInChildren<SettingsTabController>(true);
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Tools/Rhythm Village/Build Settings Draft UI")]
    private static void Build()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.name != "UI_Village_Draft")
        {
            EditorUtility.DisplayDialog("Settings Draft", "Mở scene UI_Village_Draft rồi chạy lệnh này.", "Đóng");
            return;
        }

        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
        {
            Undo.DestroyObjectImmediate(existing);
        }

        PrepareBackdrop();
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        GameObject root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(root, "Build Settings Draft UI");
        root.layer = 5;

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 32767;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        Image backdrop = CreateImage("Village_Backdrop", root.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
        Sprite backdropSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BackdropPath);
        if (backdropSprite != null) backdrop.sprite = backdropSprite;
        backdrop.preserveAspect = false;

        Image tint = CreateImage("Backdrop_Tint", root.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.07f, 0.13f, 0.19f, 0.38f));
        tint.raycastTarget = true;

        BuildTopNavigation(root.transform, font);
        CreateText("Page_Title", "CÀI ĐẶT", root.transform, font, 50f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(66f, -150f), new Vector2(480f, 72f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        BuildSidebar(root.transform, font);
        BuildAudioCard(root.transform, font);
        BuildFooter(root.transform, font);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = root;
        Debug.Log("Settings draft UI was added to UI_Village_Draft.", root);
    }

    private static void PrepareBackdrop()
    {
        AssetDatabase.ImportAsset(BackdropPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(BackdropPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
    }

    private static void BuildTopNavigation(Transform parent, TMP_FontAsset font)
    {
        Image bar = CreateImage("Top_Navigation", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 120f), new Color32(18, 38, 54, 205));

        string[] labels = { "KHÁM PHÁ", "BỘ SƯU TẬP", "BẢN ĐỒ", "CÀI ĐẶT" };
        float[] centers = { -345f, -115f, 115f, 345f };
        for (int i = 0; i < labels.Length; i++)
        {
            Color color = i == 3 ? Gold : WhiteWarm;
            CreateText("Nav_" + i, labels[i], bar.transform, font, 22f, color, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(centers[i], -22f), new Vector2(220f, 44f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        }

        CreateImage("Selected_Underline", bar.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(345f, -82f), new Vector2(92f, 3f), Gold);
        CreateImage("Nav_Divider", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -119f), new Vector2(0f, 1f), new Color32(10, 27, 40, 190));
    }

    private static void BuildSidebar(Transform parent, TMP_FontAsset font)
    {
        Image sidebar = CreateImage("Settings_Category_Panel", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(66f, -263f), new Vector2(320f, 660f), new Color32(20, 48, 66, 224));

        string[] icons = { "♪", "", "☼" };
        string[] labels = { "ÂM THANH", "ĐIỀU KHIỂN", "HIỂN THỊ" };
        for (int i = 0; i < labels.Length; i++)
        {
            bool selected = i == 0;
            float y = 28f + i * 98f;
            Image image;
            Button button = CreateButton("Category_" + i, sidebar.transform, new Vector2(24f, -y), new Vector2(272f, 74f), selected ? new Color32(22, 52, 72, 255) : new Color32(22, 52, 72, 0), out image);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            if (selected)
            {
                Outline outline = image.gameObject.AddComponent<Outline>();
                outline.effectColor = Gold;
                outline.effectDistance = new Vector2(2f, -2f);
                outline.useGraphicAlpha = false;
            }

            Color labelColor = selected ? Gold : WhiteWarm;
            if (i == 1) CreateKeyboardIcon(button.transform, labelColor);
            else CreateText("Icon", icons[i], button.transform, font, 28f, labelColor, FontStyles.Normal, TextAlignmentOptions.Center, new Vector2(18f, -14f), new Vector2(42f, 46f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            CreateText("Label", labels[i], button.transform, font, 24f, labelColor, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(68f, -14f), new Vector2(190f, 46f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        }
    }

    private static void CreateKeyboardIcon(Transform parent, Color color)
    {
        GameObject body = CreateRectObject("Keyboard_Icon", parent);
        RectTransform bodyRect = (RectTransform)body.transform;
        bodyRect.anchorMin = new Vector2(0f, 1f);
        bodyRect.anchorMax = new Vector2(0f, 1f);
        bodyRect.pivot = new Vector2(0f, 1f);
        bodyRect.anchoredPosition = new Vector2(22f, -27f);
        bodyRect.sizeDelta = new Vector2(36f, 21f);

        CreateImage("Keyboard_Border_Top", body.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(36f, 2f), color);
        CreateImage("Keyboard_Border_Bottom", body.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -19f), new Vector2(36f, 2f), color);
        CreateImage("Keyboard_Border_Left", body.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(2f, 21f), color);
        CreateImage("Keyboard_Border_Right", body.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, 0f), new Vector2(2f, 21f), color);

        for (int row = 0; row < 2; row++)
        {
            for (int column = 0; column < 5; column++)
            {
                CreateImage("Keyboard_Key", body.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(4f + column * 6f, -4f - row * 6f), new Vector2(3.5f, 2.5f), color);
            }
        }

        CreateImage("Keyboard_Spacebar", body.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(11f, -16f), new Vector2(14f, 2f), color);
    }

    private static void BuildAudioCard(Transform parent, TMP_FontAsset font, SettingsTabController controllerHost = null)
    {
        Image card = CreateImage("Settings_Audio_Card", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(419f, -263f), new Vector2(1440f, 660f), Cream);
        CreateText("Card_Title", "Âm thanh & trải nghiệm", card.transform, font, 38f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(40f, -20f), new Vector2(820f, 55f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        CreateText("Volume_Section", "ÂM LƯỢNG", card.transform, font, 20f, Brown, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(40f, -82f), new Vector2(400f, 32f), new Vector2(0f, 1f), new Vector2(0f, 1f), 1.4f);

        Slider sliderMaster = BuildVolumeRow(card.transform, font, "Tổng", 136f, 0.8f, "Slider_Master", out TextMeshProUGUI masterPercent);
        Slider sliderMusic = BuildVolumeRow(card.transform, font, "Nhạc", 228f, 0.8f, "Slider_Music", out TextMeshProUGUI musicPercent);
        Slider sliderSfx = BuildVolumeRow(card.transform, font, "Hiệu ứng", 320f, 0.6f, "Slider_Sfx", out TextMeshProUGUI sfxPercent);

        CreateImage("Audio_Divider", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -405f), new Vector2(1360f, 1.5f), new Color32(57, 53, 44, 190));
        CreateText("Offset_Title", "Độ lệch âm thanh", card.transform, font, 28f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(40f, -425f), new Vector2(680f, 40f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        CreateText("Offset_Description", "Dùng khi âm thanh và thao tác chưa khớp.", card.transform, font, 20f, Navy, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, new Vector2(40f, -465f), new Vector2(740f, 34f), new Vector2(0f, 1f), new Vector2(0f, 1f));

        Image offsetBar = CreateImage("Offset_Control", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1058f, -423f), new Vector2(312f, 64f), new Color32(77, 88, 89, 255));
        Button minusButton = CreateButton("Btn_OffsetMinus", offsetBar.transform, Vector2.zero, new Vector2(68f, 64f), Color.clear, out Image minusImage);
        minusButton.navigation = new Navigation { mode = Navigation.Mode.None };
        minusImage.color = new Color(0f, 0f, 0f, 0f);
        CreateText("Minus", "−", minusButton.transform, font, 25f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(68f, 64f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        TextMeshProUGUI offsetValue = CreateText("Offset_Value", "0 ms", offsetBar.transform, font, 24f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.Center, new Vector2(68f, 0f), new Vector2(176f, 64f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
        Button plusButton = CreateButton("Btn_OffsetPlus", offsetBar.transform, new Vector2(244f, 0f), new Vector2(68f, 64f), Color.clear, out Image plusImage);
        plusButton.navigation = new Navigation { mode = Navigation.Mode.None };
        plusImage.color = new Color(0f, 0f, 0f, 0f);
        CreateText("Plus", "+", plusButton.transform, font, 25f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(68f, 64f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        CreateText("ReduceMotion_Title", "Giảm rung & chớp sáng", card.transform, font, 28f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(40f, -540f), new Vector2(740f, 44f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        Image toggleImage;
        Button toggleButton = CreateButton("Btn_ToggleShake", card.transform, new Vector2(1240f, -527f), new Vector2(120f, 56f), new Color32(77, 88, 89, 255), out toggleImage);
        toggleButton.navigation = new Navigation { mode = Navigation.Mode.None };
        Outline toggleOutline = toggleImage.gameObject.AddComponent<Outline>();
        toggleOutline.effectColor = Gold;
        toggleOutline.effectDistance = new Vector2(1.5f, -1.5f);
        toggleOutline.useGraphicAlpha = false;
        TextMeshProUGUI toggleLabel = CreateText("Toggle_Label", "TẮT", toggleButton.transform, font, 22f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(120f, 56f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        CreateImage("Audio_Divider_Bottom", card.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -596f), new Vector2(1360f, 1.5f), new Color32(57, 53, 44, 190));

        SettingsTabController controller = controllerHost != null ? controllerHost : card.gameObject.AddComponent<SettingsTabController>();
        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("sliderMaster").objectReferenceValue = sliderMaster;
        serialized.FindProperty("txtMasterPercent").objectReferenceValue = masterPercent;
        serialized.FindProperty("sliderMusic").objectReferenceValue = sliderMusic;
        serialized.FindProperty("txtMusicPercent").objectReferenceValue = musicPercent;
        serialized.FindProperty("sliderSfx").objectReferenceValue = sliderSfx;
        serialized.FindProperty("txtSfxPercent").objectReferenceValue = sfxPercent;
        serialized.FindProperty("btnOffsetMinus").objectReferenceValue = minusButton;
        serialized.FindProperty("btnOffsetPlus").objectReferenceValue = plusButton;
        serialized.FindProperty("txtOffsetValue").objectReferenceValue = offsetValue;
        serialized.FindProperty("btnToggleShake").objectReferenceValue = toggleButton;
        serialized.FindProperty("txtToggleShake").objectReferenceValue = toggleLabel;
        serialized.FindProperty("btnDone").objectReferenceValue = null;
        serialized.FindProperty("customCloseTarget").objectReferenceValue = controllerHost == null ? parent.gameObject : null;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Slider BuildVolumeRow(Transform parent, TMP_FontAsset font, string label, float top, float initial, string sliderName, out TextMeshProUGUI percent)
    {
        CreateText(label + "_Label", label, parent, font, 30f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(40f, -top), new Vector2(300f, 44f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        Slider slider = CreateSlider(sliderName, parent, new Vector2(430f, -top - 22f), new Vector2(802f, 32f), initial);
        TextMeshProUGUI valueLabel = CreateText(label + "_Percent", Mathf.RoundToInt(initial * 100f) + "%", parent, font, 28f, Navy, FontStyles.Bold, TextAlignmentOptions.MidlineRight, new Vector2(1265f, -top), new Vector2(110f, 44f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        percent = valueLabel;
        slider.onValueChanged.AddListener(value => valueLabel.text = Mathf.RoundToInt(value * 100f) + "%");
        return slider;
    }

    private static Slider CreateSlider(string name, Transform parent, Vector2 anchoredPosition, Vector2 size, float initialValue)
    {
        GameObject root = CreateRectObject(name, parent);
        RectTransform rootRect = (RectTransform)root.transform;
        PlaceTopLeft(rootRect, anchoredPosition.x, -anchoredPosition.y - size.y * 0.5f, size, new Vector2(0f, 1f));

        Image background = CreateImage("Track", root.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 5f), Navy);
        Image fillAreaImage = CreateImage("Fill_Area", root.transform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 8f), Color.clear);
        fillAreaImage.raycastTarget = false;

        GameObject fillObject = CreateRectObject("Fill", fillAreaImage.transform);
        RectTransform fillRect = (RectTransform)fillObject.transform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        Image fill = fillObject.AddComponent<Image>();
        fill.color = Brown;
        fill.raycastTarget = false;

        GameObject handleArea = CreateRectObject("Handle_Area", root.transform);
        RectTransform handleAreaRect = (RectTransform)handleArea.transform;
        handleAreaRect.anchorMin = new Vector2(0f, 0.5f);
        handleAreaRect.anchorMax = new Vector2(1f, 0.5f);
        handleAreaRect.pivot = new Vector2(0.5f, 0.5f);
        handleAreaRect.anchoredPosition = Vector2.zero;
        handleAreaRect.sizeDelta = new Vector2(0f, 30f);

        GameObject handleObject = CreateRectObject("Handle", handleArea.transform);
        RectTransform handleRect = (RectTransform)handleObject.transform;
        handleRect.anchorMin = new Vector2(initialValue, 0.5f);
        handleRect.anchorMax = new Vector2(initialValue, 0.5f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);
        handleRect.anchoredPosition = Vector2.zero;
        handleRect.sizeDelta = new Vector2(16f, 28f);
        Image handle = handleObject.AddComponent<Image>();
        handle.color = Brown;
        handle.raycastTarget = true;

        Slider slider = root.AddComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = initialValue;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        return slider;
    }

    private static void BuildFooter(Transform parent, TMP_FontAsset font, SettingsTabController controllerHost = null)
    {
        CreateImage("Footer_Divider", parent, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 114f), new Vector2(0f, 1.5f), new Color32(24, 31, 34, 210));

        Image escImage = CreateImage("Back_Key", parent, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(66f, 40f), new Vector2(64f, 38f), new Color32(31, 55, 71, 225));
        CreateText("ESC_Label", "ESC", escImage.transform, font, 17f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(64f, 38f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        CreateText("Back_Label", "Quay lại", parent, font, 20f, WhiteWarm, FontStyles.Bold, TextAlignmentOptions.MidlineLeft, new Vector2(144f, 40f), new Vector2(200f, 40f), new Vector2(0f, 0f), new Vector2(0f, 0f));

        Image doneImage;
        Button done = CreateButton("Btn_Done", parent, new Vector2(-66f, 40f), new Vector2(280f, 56f), Gold, out doneImage, new Vector2(1f, 0f), new Vector2(1f, 0f));
        done.navigation = new Navigation { mode = Navigation.Mode.None };
        CreateText("Done_Label", "XONG", done.transform, font, 25f, Navy, FontStyles.Bold, TextAlignmentOptions.Center, Vector2.zero, new Vector2(280f, 56f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));

        SettingsTabController controller = controllerHost != null ? controllerHost : parent.Find("Settings_Audio_Card").GetComponent<SettingsTabController>();
        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("btnDone").objectReferenceValue = done;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Button CreateButton(string name, Transform parent, Vector2 position, Vector2 size, Color color, out Image image, Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        GameObject go = CreateRectObject(name, parent);
        RectTransform rect = (RectTransform)go.transform;
        Vector2 min = anchorMin ?? new Vector2(0f, 1f);
        Vector2 max = anchorMax ?? new Vector2(0f, 1f);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = min == new Vector2(1f, 0f) ? new Vector2(1f, 0f) : new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = true;
        Sprite rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (rounded != null)
        {
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
        }

        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Gold, 0.13f);
        colors.pressedColor = Color.Lerp(color, Navy, 0.18f);
        colors.selectedColor = color;
        colors.disabledColor = new Color(color.r, color.g, color.b, 0.45f);
        button.colors = colors;
        return button;
    }

    private static Image CreateImage(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size, Color color)
    {
        GameObject go = CreateRectObject(name, parent);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI CreateText(string name, string text, Transform parent, TMP_FontAsset font, float size, Color color, FontStyles style, TextAlignmentOptions alignment, Vector2 position, Vector2 rectSize, Vector2 anchorMin, Vector2 anchorMax, float characterSpacing = 0f)
    {
        GameObject go = CreateRectObject(name, parent);
        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = anchorMin;
        rect.anchoredPosition = position;
        rect.sizeDelta = rectSize;

        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.fontStyle = style;
        label.alignment = alignment;
        label.characterSpacing = characterSpacing;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;
        return label;
    }

    private static GameObject CreateRectObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void PlaceTopLeft(RectTransform rect, float x, float top, Vector2 size, Vector2 anchor)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -top);
        rect.sizeDelta = size;
    }

    private static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color color);
        return color;
    }
}
