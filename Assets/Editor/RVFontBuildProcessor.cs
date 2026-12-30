using TMPro;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// TMP clears dynamic atlases at order 0. Rebuild the primary font lookup
// so cached fallback glyphs cannot address an atlas that no longer exists.
internal sealed class RVFontBuildProcessor : IPreprocessBuildWithReport
{
    public int callbackOrder => 1;

    public void OnPreprocessBuild(BuildReport report)
    {
        var font = TMP_Settings.defaultFontAsset;
        if (font != null) font.ReadFontAssetDefinition();
    }
}
