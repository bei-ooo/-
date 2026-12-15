using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 一次性修复：在当前打开的场景里找到对话框文字（父级名字里带 dialog），
/// 把文字框收进背景框内部、字号自适应、超出裁掉，然后保存场景。
/// 编译后自动执行一次，也可以走菜单 Tools/修复对话框文字。
/// </summary>
[InitializeOnLoad]
public static class FixDialogTextOnLoad
{
    const string PrefKey = "RubyAdv_FixDialogText_v1";

    static FixDialogTextOnLoad()
    {
        EditorApplication.delayCall += AutoRun;
    }

    static void AutoRun()
    {
        if (EditorPrefs.GetBool(PrefKey, false))
        {
            return;
        }

        EditorPrefs.SetBool(PrefKey, true);
        Fix(false);
    }

    [MenuItem("Tools/修复对话框文字")]
    static void FixFromMenu()
    {
        Fix(true);
    }

    static void Fix(bool fromMenu)
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogWarning("[对话修复] 当前没有打开的场景");
            return;
        }

        TextMeshProUGUI target = null;
        Transform panel = null;

        Transform[] all = Object.FindObjectsOfType<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (!all[i].name.ToLowerInvariant().Contains("dialog"))
            {
                continue;
            }

            TextMeshProUGUI tmp = all[i].GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                target = tmp;
                panel = all[i];
                break;
            }
        }

        if (target == null)
        {
            Debug.LogWarning("[对话修复] 场景里没找到名字带 dialog 且下面有 TextMeshProUGUI 的对象");
            return;
        }

        RectTransform rect = target.rectTransform;
        RectTransform parentRect = rect.parent as RectTransform;

        float w = parentRect != null ? Mathf.Abs(parentRect.rect.width) : 300f;
        float h = parentRect != null ? Mathf.Abs(parentRect.rect.height) : 120f;
        if (w <= 1f) { w = 300f; }
        if (h <= 1f) { h = 120f; }

        Undo.RecordObject(rect, "Fit Dialog Text");

        // 文字撑满背景框，四周按比例留内边距
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.offsetMin = new Vector2(w * 0.08f, h * 0.12f);
        rect.offsetMax = new Vector2(-w * 0.08f, -h * 0.12f);

        Undo.RecordObject(target, "Fit Dialog Text");

        target.enableWordWrapping = true;
        target.overflowMode = TextOverflowModes.Truncate;
        target.enableAutoSizing = true;
        target.fontSizeMin = 6f;
        target.fontSizeMax = Mathf.Clamp(h * 0.40f, 10f, 48f);
        target.alignment = TextAlignmentOptions.MidlineLeft;

        EditorUtility.SetDirty(rect);
        EditorUtility.SetDirty(target);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log(string.Format(
            "[对话修复] 已修正 {0}（父级 {1}，框 {2:F0}x{3:F0}），并保存场景 {4}",
            target.name,
            panel != null ? panel.name : "?",
            w, h, scene.name));
    }
}