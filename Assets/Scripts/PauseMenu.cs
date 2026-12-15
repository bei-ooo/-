using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 暂停 / 重试菜单。
/// 每次加载场景都会自动创建（重试重开后依然存在，不会用一次就没了）：
/// 游戏画面右上角常驻两个图标按钮（暂停、重试），按 Esc 或点暂停图标弹出暂停面板。
/// Canvas 用 1280x720 的 CanvasScaler，跟着 Game 视图一起缩放但视觉大小不变。
/// </summary>
public class PauseMenu : MonoBehaviour
{
    GameObject hud;
    GameObject panel;
    bool paused;

    Font uiFont;
    Sprite circleSprite;
    Sprite pauseSprite;
    Sprite playSprite;
    Sprite retrySprite;

    // 游戏启动时挂一次场景加载回调：之后每次 LoadScene（含重试）都会重建菜单
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureExists();
    }

    public static void EnsureExists()
    {
        if (Object.FindObjectOfType<PauseMenu>() != null)
        {
            return;
        }

        GameObject go = new GameObject("PauseMenu");
        go.AddComponent<PauseMenu>();
    }

    void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        uiFont = Resources.Load<Font>("Fonts/simhei");
        if (uiFont == null)
        {
            uiFont = Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 32);
        }

        BuildIcons();
        BuildUI();
        SetPaused(false);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Update()
    {
        if (KeyWasPressed(KeyCode.Escape))
        {
            SetPaused(!paused);
        }
        else if (paused && KeyWasPressed(KeyCode.R))
        {
            Restart();
        }
    }

    void SetPaused(bool value)
    {
        paused = value;

        if (panel != null)
        {
            panel.SetActive(value);
        }

        // 暂停时藏起右上角的图标，改由面板上的按钮接管
        if (hud != null)
        {
            hud.SetActive(!value);
        }

        Time.timeScale = value ? 0f : 1f;
        AudioListener.pause = value;
    }

    void Restart()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;

        Scene current = SceneManager.GetActiveScene();
        if (current.buildIndex >= 0)
        {
            SceneManager.LoadScene(current.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(current.name);
        }
    }

    // ==================== UI ====================
    void BuildUI()
    {
        GameObject canvasGo = new GameObject("PauseCanvas");
        canvasGo.transform.SetParent(transform, false);

        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        canvas.pixelPerfect = false;

        // 跟随 Game 视图缩放，但按钮视觉大小固定
        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        BuildHud(canvasGo.transform);
        BuildPanel(canvasGo.transform);
    }

    // 右上角常驻的图标按钮
    void BuildHud(Transform parent)
    {
        hud = new GameObject("Hud", typeof(RectTransform));
        hud.transform.SetParent(parent, false);

        RectTransform hudRt = hud.GetComponent<RectTransform>();
        hudRt.anchorMin = Vector2.zero;
        hudRt.anchorMax = Vector2.one;
        hudRt.offsetMin = Vector2.zero;
        hudRt.offsetMax = Vector2.zero;

        // 暂停按钮：右上角，距边 20
        CreateIconButton(hud.transform, pauseSprite, "暂停", new Vector2(-20f, -20f), 52f, () => SetPaused(true));

        // 重试按钮：暂停按钮左边
        CreateIconButton(hud.transform, retrySprite, "重试", new Vector2(-84f, -20f), 52f, Restart);
    }

    // 暂停后的遮罩面板
    void BuildPanel(Transform parent)
    {
        panel = new GameObject("Panel");
        panel.transform.SetParent(parent, false);

        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.68f);

        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        CreateLabel(panel.transform, "已暂停", 56, new Vector2(0f, 128f), new Vector2(700f, 80f), Color.white);

        CreateWideButton(panel.transform, playSprite, "继续", "Esc", new Vector2(0f, 20f), () => SetPaused(false));
        CreateWideButton(panel.transform, retrySprite, "重试", "R", new Vector2(0f, -62f), Restart);

        CreateLabel(panel.transform, "Esc 暂停 / 继续    R 重开本关", 20,
            new Vector2(0f, -170f), new Vector2(800f, 30f), new Color(1f, 1f, 1f, 0.7f));
    }

    // 圆形图标按钮（右上角用）
    void CreateIconButton(Transform parent, Sprite icon, string name, Vector2 pos, float size,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject("Btn_" + name, typeof(RectTransform));

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = pos + new Vector2(-size * 0.5f, -size * 0.5f);

        Image bg = go.AddComponent<Image>();
        bg.sprite = circleSprite;
        bg.color = new Color(0.12f, 0.2f, 0.35f, 0.82f);
        bg.preserveAspect = true;

        Button button = go.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(onClick);

        AddIcon(go.transform, icon, size * 0.5f);
    }

    // 胶囊按钮：图标 + 文字标注
    void CreateWideButton(Transform parent, Sprite icon, string label, string hotkey, Vector2 pos,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject("Btn_" + label, typeof(RectTransform));

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(230f, 62f);
        rt.anchoredPosition = pos;

        Image bg = go.AddComponent<Image>();
        bg.sprite = circleSprite;
        bg.color = new Color(0.16f, 0.28f, 0.5f, 0.95f);

        Button button = go.AddComponent<Button>();
        button.targetGraphic = bg;
        button.onClick.AddListener(onClick);

        // 图标圆 + 图标
        GameObject iconCircle = new GameObject("Icon", typeof(RectTransform));
        RectTransform iconRt = iconCircle.GetComponent<RectTransform>();
        iconRt.SetParent(go.transform, false);
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.anchoredPosition = new Vector2(34f, 0f);
        iconRt.sizeDelta = new Vector2(42f, 42f);

        Image iconBg = iconCircle.AddComponent<Image>();
        iconBg.sprite = circleSprite;
        iconBg.color = new Color(1f, 1f, 1f, 0.16f);

        AddIcon(iconCircle.transform, icon, 26f);

        // 文字
        GameObject textGo = new GameObject("Label", typeof(RectTransform));
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.SetParent(go.transform, false);
        textRt.anchorMin = new Vector2(0f, 0.5f);
        textRt.anchorMax = new Vector2(1f, 0.5f);
        textRt.pivot = new Vector2(0.5f, 0.5f);
        textRt.offsetMin = new Vector2(62f, -26f);
        textRt.offsetMax = new Vector2(-10f, 26f);

        Text text = textGo.AddComponent<Text>();
        text.font = uiFont;
        text.text = label + "  " + hotkey;
        text.fontSize = 24;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
    }

    void AddIcon(Transform parent, Sprite icon, float size)
    {
        GameObject go = new GameObject("Icon", typeof(RectTransform));

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = Vector2.zero;

        Image img = go.AddComponent<Image>();
        img.sprite = icon;
        img.color = Color.white;
        img.preserveAspect = true;
        img.raycastTarget = false;
    }

    void CreateLabel(Transform parent, string content, int size, Vector2 pos, Vector2 box, Color color)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform));

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = box;
        rt.anchoredPosition = pos;

        Text text = go.AddComponent<Text>();
        text.font = uiFont;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
    }

    // ==================== 图标（代码绘制，不依赖图片资源）====================
    void BuildIcons()
    {
        circleSprite = DrawIcon("iconCircle", (u, v) =>
        {
            float dx = u - 0.5f;
            float dy = v - 0.5f;
            return dx * dx + dy * dy <= 0.25f;
        });

        pauseSprite = DrawIcon("iconPause", (u, v) =>
        {
            bool left = u > 0.30f && u < 0.43f && Mathf.Abs(v - 0.5f) < 0.28f;
            bool right = u > 0.57f && u < 0.70f && Mathf.Abs(v - 0.5f) < 0.28f;
            return left || right;
        });

        playSprite = DrawIcon("iconPlay", (u, v) =>
        {
            float x0 = 0.34f;
            float x1 = 0.72f;
            if (u < x0 || u > x1)
            {
                return false;
            }

            float t = (u - x0) / (x1 - x0);
            float halfH = (1f - t) * 0.30f;
            return Mathf.Abs(v - 0.5f) <= halfH;
        });

        retrySprite = DrawIcon("iconRetry", (u, v) =>
        {
            float dx = u - 0.5f;
            float dy = v - 0.5f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);

            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            if (ang < 0f)
            {
                ang += 360f;
            }

            bool ring = r >= 0.27f && r <= 0.40f && !(ang > 32f && ang < 84f);
            if (ring)
            {
                return true;
            }

            Vector2 a = Polar(84f, 0.52f);
            Vector2 b = Polar(36f, 0.36f);
            Vector2 c = Polar(84f, 0.16f);
            return InTriangle(new Vector2(u, v), a, b, c);
        });
    }

    static Vector2 Polar(float degrees, float radius)
    {
        float rad = degrees * Mathf.Deg2Rad;
        return new Vector2(0.5f + Mathf.Cos(rad) * radius, 0.5f + Mathf.Sin(rad) * radius);
    }

    static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Sign(p, a, b);
        float d2 = Sign(p, b, c);
        float d3 = Sign(p, c, a);

        bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
        bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(hasNeg && hasPos);
    }

    static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }

    Sprite DrawIcon(string name, System.Func<float, float, bool> inside, int size = 128)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = name;
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                pixels[y * size + x] = inside(u, v)
                    ? new Color32(255, 255, 255, 255)
                    : new Color32(255, 255, 255, 0);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // 兼容新旧输入系统
    bool KeyWasPressed(KeyCode key)
    {
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.Keyboard kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null)
        {
            switch (key)
            {
                case KeyCode.Escape:
                    if (kb.escapeKey.wasPressedThisFrame) return true;
                    break;
                case KeyCode.R:
                    if (kb.rKey.wasPressedThisFrame) return true;
                    break;
            }
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(key))
        {
            return true;
        }
#endif
        return false;
    }
}