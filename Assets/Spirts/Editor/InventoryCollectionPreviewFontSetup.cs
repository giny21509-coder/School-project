#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Generate a separate dynamic font so captions can contain new Chinese characters,
// while the existing game's static UI font remains untouched.
[InitializeOnLoad]
public static class InventoryCollectionPreviewFontSetup
{
    private const string FontPath = "Assets/Resources/InventoryCollectionPreviewFont.asset";
    private const string SourceFontPath = "Assets/Text/Cubic_11.ttf";

    static InventoryCollectionPreviewFontSetup()
    {
        EditorApplication.delayCall += EnsureFont;
    }

    public static void EnsureFont()
    {
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath) != null) return;
        Font source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
        if (source == null)
        {
            Debug.LogWarning("收集圖片預覽：找不到中文字型 " + SourceFontPath);
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 28, 5,
            GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (font == null)
        {
            Debug.LogWarning("收集圖片預覽：無法建立中文字型。");
            return;
        }

        font.name = "InventoryCollectionPreviewFont";
        font.isMultiAtlasTexturesEnabled = true;
        AssetDatabase.CreateAsset(font, FontPath);
        AssetDatabase.AddObjectToAsset(font.material, font);
        foreach (Texture2D atlas in font.atlasTextures)
            if (atlas != null) AssetDatabase.AddObjectToAsset(atlas, font);
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
    }
}

// Also cover command-line builds that start before the delayed editor callback.
public sealed class InventoryCollectionPreviewFontBuildSetup : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        InventoryCollectionPreviewFontSetup.EnsureFont();
    }
}
#endif
