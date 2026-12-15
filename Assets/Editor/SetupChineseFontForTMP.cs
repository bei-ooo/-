using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// 一次性工具：把系统里的中文字体（黑体 simhei.ttf）导入项目，生成 TMP 字体资产，
/// 并注册成 TMP 的全局 fallback，让所有 TextMeshPro 文本都能显示中文。
/// 编译完成后自动执行一次，也可以用菜单 Tools/设置 TMP 中文字体 手动重跑。
/// </summary>
[InitializeOnLoad]
public static class SetupChineseFontForTMP
{
    const string PrefKey = "RubyAdv_ChineseFont_Setup_v1";

    const string SourceFontPath = @"C:\Windows\Fonts\simhei.ttf";
    const string FontFolder = "Assets/Resources/Fonts";
    const string FontDestPath = "Assets/Resources/Fonts/simhei.ttf";
    const string FontAssetPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/SimHei SDF.asset";
    const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

    static SetupChineseFontForTMP()
    {
        EditorApplication.delayCall += AutoRun;
    }

    static void AutoRun()
    {
        if (EditorPrefs.GetBool(PrefKey, false))
        {
            return;
        }

        Setup();
        EditorPrefs.SetBool(PrefKey, true);
    }

    [MenuItem("Tools/设置 TMP 中文字体")]
    static void SetupFromMenu()
    {
        Setup();
        AssetDatabase.Refresh();
    }

    static void Setup()
    {
        // 1) 把系统黑体复制进项目
        if (!AssetDatabase.IsValidFolder(FontFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Fonts");
        }

        if (!File.Exists(FontDestPath))
        {
            if (!File.Exists(SourceFontPath))
            {
                Debug.LogWarning("[中文字体] 系统里找不到 " + SourceFontPath);
                return;
            }

            File.Copy(SourceFontPath, FontDestPath);
            AssetDatabase.ImportAsset(FontDestPath);
        }

        Font font = AssetDatabase.LoadAssetAtPath<Font>(FontDestPath);
        if (font == null)
        {
            Debug.LogWarning("[中文字体] 字体文件没导入成功: " + FontDestPath);
            return;
        }

        // 2) 生成动态 TMP 字体资产（运行时按需生成字形，不用预先烘焙几千个字）
        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        if (fontAsset == null)
        {
            fontAsset = TMP_FontAsset.CreateFontAsset(
                font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);

            if (fontAsset == null)
            {
                Debug.LogWarning("[中文字体] 生成 TMP 字体资产失败");
                return;
            }

            fontAsset.name = "SimHei SDF";

            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);

            if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
            {
                fontAsset.atlasTextures[0].name = "SimHei SDF Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            }

            if (fontAsset.material != null)
            {
                fontAsset.material.name = "SimHei SDF Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            Debug.Log("[中文字体] 已生成 TMP 字体资产: " + FontAssetPath);
        }

        // 3) 注册为 TMP 全局 fallback
        TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath);
        if (settings == null)
        {
            Debug.LogWarning("[中文字体] 找不到 TMP Settings: " + TmpSettingsPath);
            return;
        }

        SerializedObject so = new SerializedObject(settings);
        SerializedProperty list = so.FindProperty("m_fallbackFontAssets");

        if (list == null)
        {
            Debug.LogWarning("[中文字体] TMP Settings 里没有 m_fallbackFontAssets 字段");
            return;
        }

        bool already = false;
        for (int i = 0; i < list.arraySize; i++)
        {
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == fontAsset)
            {
                already = true;
                break;
            }
        }

        if (!already)
        {
            list.InsertArrayElementAtIndex(0);
            list.GetArrayElementAtIndex(0).objectReferenceValue = fontAsset;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[中文字体] 已把 SimHei SDF 加入 TMP fallback 列表");
        }
        else
        {
            Debug.Log("[中文字体] SimHei SDF 已经在 TMP fallback 列表里");
        }
    }
}