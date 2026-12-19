#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class AutoExportCollectionIcons
{
    private const string SheetPath = "Assets/Resources/Icons/CollectionIcons.png";
    private const string DbPath = "Assets/Resources/Data/game_database.json";
    private const string OutputFolder = "Assets/Resources/Icons";

    // Tự động map cả tên icon mới, tên cũ (troll.json) sang tên sub-sprite trong CollectionIcons.png
    private static readonly Dictionary<string, string> IconAliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "item_ukulele", "collectible_lute" },
        { "item_cove", "collectible_lute" },
        { "item_kinhram", "collectible_disguise_hat" },
        { "item_trong", "collectible_drum" },
        { "item_dui", "collectible_drum" },
        { "item_bantay", "collectible_drum" },
        { "item_drumsticks", "collectible_drum" },
        { "item_mu_hoa", "collectible_travel_hat" },
        { "item_khan", "collectible_travel_hat" },
        { "item_chia_khoa", "collectible_music_key" },
        { "item_mu", "collectible_music_key" },
        { "item_huy_hieu", "collectible_harmony_badge" },
        { "item_dua", "collectible_harmony_badge" },
    };

    [Serializable] private class SimpleDb { public SimpleItem[] items; }
    [Serializable] private class SimpleItem { public string id; public string icon; }

    [MenuItem("Tools/Rhythm Village/Tách Icon Khớp JSON")]
    public static void ExportIcons()
    {
        if (!File.Exists(SheetPath))
        {
            Debug.LogError($"[ExportIcons] Không tìm thấy file: {SheetPath}");
            return;
        }
        if (!File.Exists(DbPath))
        {
            Debug.LogError($"[ExportIcons] Không tìm thấy file: {DbPath}");
            return;
        }

        // 1. Đọc toàn bộ sub-sprite từ CollectionIcons.png
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(SheetPath);
        var spriteMap = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        foreach (var obj in assets)
        {
            if (obj is Sprite sp && !spriteMap.ContainsKey(sp.name))
                spriteMap[sp.name] = sp;
        }

        if (spriteMap.Count == 0)
        {
            Debug.LogError("[ExportIcons] CollectionIcons.png chưa có sub-sprite nào (kiểm tra Sprite Mode = Multiple và đã Apply trong Sprite Editor).");
            return;
        }

        // 2. Đọc thẳng bytes gốc của file PNG để giữ nguyên màu & alpha (không cần bật Read/Write)
        byte[] rawBytes = File.ReadAllBytes(SheetPath);
        Texture2D rawTex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        if (!ImageConversion.LoadImage(rawTex, rawBytes))
        {
            UnityEngine.Object.DestroyImmediate(rawTex);
            Debug.LogError("[ExportIcons] Không đọc được dữ liệu ảnh PNG.");
            return;
        }

        Color32[] srcPixels = rawTex.GetPixels32();
        int rawW = rawTex.width;
        int rawH = rawTex.height;

        // 3. Đọc danh sách icon cần xuất từ game_database.json
        SimpleDb db = JsonUtility.FromJson<SimpleDb>(File.ReadAllText(DbPath));
        if (db == null || db.items == null || db.items.Length == 0)
        {
            UnityEngine.Object.DestroyImmediate(rawTex);
            Debug.LogError("[ExportIcons] Không đọc được mảng items trong game_database.json.");
            return;
        }

        int exported = 0;
        var createdPaths = new List<string>();

        foreach (var item in db.items)
        {
            if (string.IsNullOrWhiteSpace(item.icon)) continue;
            string outIconName = item.icon.Trim();

            string targetSpriteName = IconAliases.TryGetValue(outIconName, out string mapped)
                ? mapped
                : outIconName;

            if (!spriteMap.TryGetValue(targetSpriteName, out Sprite sp))
            {
                Debug.LogWarning($"[ExportIcons] Bỏ qua '{outIconName}' vì không thấy sub-sprite '{targetSpriteName}' trong CollectionIcons.png.");
                continue;
            }

            // Quy đổi tọa độ rect phòng trường hợp Max Size trong Unity nhỏ hơn ảnh gốc
            float scaleX = sp.texture != null && sp.texture.width > 0 ? (float)rawW / sp.texture.width : 1f;
            float scaleY = sp.texture != null && sp.texture.height > 0 ? (float)rawH / sp.texture.height : 1f;

            int x0 = Mathf.Clamp(Mathf.RoundToInt(sp.rect.x * scaleX), 0, rawW - 1);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(sp.rect.y * scaleY), 0, rawH - 1);
            int w = Mathf.Clamp(Mathf.RoundToInt(sp.rect.width * scaleX), 1, rawW - x0);
            int h = Mathf.Clamp(Mathf.RoundToInt(sp.rect.height * scaleY), 1, rawH - y0);

            Color32[] dstPixels = new Color32[w * h];
            for (int row = 0; row < h; row++)
                Array.Copy(srcPixels, (y0 + row) * rawW + x0, dstPixels, row * w, w);

            Texture2D outTex = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            outTex.SetPixels32(dstPixels);
            outTex.Apply();

            string outPath = $"{OutputFolder}/{outIconName}.png";
            File.WriteAllBytes(outPath, ImageConversion.EncodeToPNG(outTex));
            UnityEngine.Object.DestroyImmediate(outTex);

            createdPaths.Add(outPath);
            exported++;
        }

        UnityEngine.Object.DestroyImmediate(rawTex);
        AssetDatabase.Refresh();

        // 4. Tự động chuyển toàn bộ ảnh mới sang Sprite (Single)
        foreach (string path in createdPaths)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
        }

        Debug.Log($"[ExportIcons] Hoàn tất! Đã tách {exported} icon lẻ vào {OutputFolder}/.");
    }
}
#endif