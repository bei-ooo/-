using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public class RubyController : MonoBehaviour
{
    // ========= MOVEMENT =================
    public float speed = 4;
    public InputAction moveAction;
    
    // ======== HEALTH ==========
    public int maxHealth = 5;
    public float timeInvincible = 2.0f;
    public Transform respawnPosition;
    public ParticleSystem hitParticle;
    
    // ======== PROJECTILE ==========
    public GameObject projectilePrefab;
    public InputAction launchAction;

    // ======== AUDIO ==========
    public AudioClip hitSound;
    public AudioClip shootingSound;
    
    // ======== HEALTH ==========
    public int health
    {
        get { return currentHealth; }
    }
    
    // ======== DIALOGUE ==========
    public InputAction dialogAction;
    
    // =========== MOVEMENT ==============
    Rigidbody2D rigidbody2d;
    Vector2 currentInput;
    
    // ======== HEALTH ==========
    int currentHealth;
    float invincibleTimer;
    bool isInvincible;

    //===== 新增：道具霸体 =====
    public bool powerInvincible;
    public float powerInvincibleTimer;
    public Color powerBuffColor = new Color(1, 1, 0, 0.7f);
    private SpriteRenderer spriteRenderer;

    // ==== ANIMATION =====
    Animator animator;
    Vector2 lookDirection = new Vector2(1, 0);

    // ==== UGUI 血条（Canvas/HeadFrame/HealthBar）====
    Image uguiHealthBar;

    // ==== 对话文字兜底 ====
    string fallbackDialog = "";
    float fallbackDialogTimer;
    Font uiFont;

    // ==== UGUI 对话框（Canvas 里，默认隐藏）====
    GameObject dialogPanel;
    TextMeshProUGUI dialogText;

    // ==== 子弹数量（图标上的 0/10）====
    public int bulletMax = 10;
    [Tooltip("出生时自带的子弹数，0 表示一开始没子弹要去捡")]
    public int startBulletCount = 0;
    int bulletCount;
    TextMeshProUGUI bulletCountText;
    Text bulletCountTextLegacy;
    
    // ================= SOUNDS =======================
    AudioSource audioSource;
    Vector3 startPosition;
    
    void Start()
    {
        // =========== MOVEMENT ==============
        rigidbody2d = GetComponent<Rigidbody2D>();
        moveAction.Enable();        
        
        // ======== HEALTH ==========
        invincibleTimer = -1.0f;
        currentHealth = maxHealth;
        startPosition = transform.position;
        
        // ==== ANIMATION =====
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        
        // ==== AUDIO =====
        audioSource = GetComponent<AudioSource>();
        
        // ==== ACTIONS ====
        launchAction.Enable();
        dialogAction.Enable();

        launchAction.performed += LaunchProjectile;

        // ==== UGUI 血条：抓 Canvas/HeadFrame/HealthBar 上的 Image，用 fillAmount 显示血量 ====
        FindUGUIHealthBar();
        UpdateHealthUI();

        Debug.Log("[初始化] 场景中 NonPlayerCharacter 数量: " + FindObjectsOfType<NonPlayerCharacter>().Length + "，血条对象: " + (uguiHealthBar != null ? uguiHealthBar.name : "未找到"));

        // ==== 对话框：运行时在 Canvas 里建一个，默认隐藏 ====
        BuildDialogPanel();

        // ==== 子弹数量图标：找到 0/10 那个文本，并按出生子弹数初始化 ====
        FindBulletCounterText();
        bulletCount = Mathf.Clamp(startBulletCount, 0, bulletMax);
        UpdateBulletCountUI();
    }

    void Update()
    {
        //===== 对话兜底计时 =====
        if (fallbackDialogTimer > 0)
        {
            fallbackDialogTimer -= Time.deltaTime;
            if (fallbackDialogTimer <= 0 && dialogPanel != null && dialogPanel.activeSelf)
            {
                dialogPanel.SetActive(false);
            }
        }

        //===== 新增：霸体倒计时 =====
        if (powerInvincible)
        {
            powerInvincibleTimer -= Time.deltaTime;
            if (powerInvincibleTimer < 0)
            {
                powerInvincible = false;
                spriteRenderer.color = Color.white;
            }
        }

        // ================= HEALTH ====================
        if (isInvincible)
        {
            invincibleTimer -= Time.deltaTime;
            if (invincibleTimer < 0)
                isInvincible = false;
        }

        // ============== MOVEMENT ======================
        Vector2 move = moveAction.ReadValue<Vector2>();

        if (Keyboard.current != null)
        {
            float wasdX = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
            float wasdY = (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f);
            if (wasdX != 0f || wasdY != 0f)
            {
                move = new Vector2(wasdX, wasdY).normalized;
            }
        }
        
        if(!Mathf.Approximately(move.x, 0.0f) || !Mathf.Approximately(move.y, 0.0f))
        {
            lookDirection.Set(move.x, move.y);
            lookDirection.Normalize();
        }

        currentInput = move;


        // ============== ANIMATION =======================

        animator.SetFloat("Look X", lookDirection.x);
        animator.SetFloat("Look Y", lookDirection.y);
        animator.SetFloat("Speed", move.magnitude);

        // 支持 G 键发射
        if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
        {
            LaunchProjectile();
        }

        // ======== DIALOGUE ==========
        bool dialogPressed = dialogAction.WasPressedThisFrame();
        if (Keyboard.current != null)
        {
            // 直接读键盘，避免 InputAction 绑定丢失时对话完全没反应（X / E / F 都认）
            if (Keyboard.current.xKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame)
                dialogPressed = true;
        }

        if (dialogPressed)
        {
            NonPlayerCharacter character = null;

            // 1) 先按面朝方向打一条射线
            int npcLayer = LayerMask.NameToLayer("NPC");
            int mask = npcLayer >= 0 ? (1 << npcLayer) : ~0;
            RaycastHit2D hit = Physics2D.Raycast(rigidbody2d.position + Vector2.up * 0.2f, lookDirection, 2.5f, mask);
            if (hit.collider != null)
            {
                character = hit.collider.GetComponent<NonPlayerCharacter>();
                if (character == null)
                    character = hit.collider.GetComponentInParent<NonPlayerCharacter>();
            }

            // 2) 射线没命中，就找身边最近的 NPC（不要求严格面朝）
            if (character == null)
            {
                NonPlayerCharacter[] all = FindObjectsOfType<NonPlayerCharacter>();
                float nearest = 2.5f;
                for (int i = 0; i < all.Length; i++)
                {
                    float d = Vector2.Distance(all[i].transform.position, rigidbody2d.position);
                    if (d < nearest)
                    {
                        nearest = d;
                        character = all[i];
                    }
                }
            }

            if (character != null)
            {
                Debug.Log("[对话] 触发 NPC: " + character.name);

                // 优先用场景里自己的对话框（Canvas/dialogFrame/Text）
                if (dialogPanel != null)
                {
                    ShowFallbackDialog(character.name == "JambiIdle1"
                        ? "你好呀，冒险者，请帮助我寻找损坏的机器人，并且修复他们"
                        : "你好，我是" + character.name + "！");
                }
                else if (UIHandler.instance != null)
                {
                    UIHandler.instance.DisplayDialog();
                }
                else
                {
                    ShowFallbackDialog("你好，我是 Jambi，很高兴见到你！");
                }
            }
            else
            {
                NonPlayerCharacter[] allNpc = FindObjectsOfType<NonPlayerCharacter>();
                float minD = -1f;
                for (int i = 0; i < allNpc.Length; i++)
                {
                    float d = Vector2.Distance(allNpc[i].transform.position, rigidbody2d.position);
                    if (minD < 0 || d < minD) minD = d;
                }
                Debug.Log("[对话] 没找到可对话的 NPC。数量: " + allNpc.Length + "，最近距离: " + minD.ToString("F2") + " 米，我的位置: " + rigidbody2d.position.ToString());
            }
        }
 
    }

    void FixedUpdate()
    {
        Vector2 position = rigidbody2d.position;
        
        position = position + currentInput * speed * Time.deltaTime;
        
        rigidbody2d.MovePosition(position);
    }

    // ===================== HEALTH ==================
    public void ChangeHealth(int amount)
    {
        //===== 新增：霸体优先，霸体期间不掉血（但吃血包仍然生效）=====
        if (powerInvincible && amount < 0)
            return;

        if (amount < 0)
        { 
            if (isInvincible)
                return;
            
            isInvincible = true;
            invincibleTimer = timeInvincible;
            
            if (animator != null)
                animator.SetTrigger("Hit");
            if (audioSource != null && hitSound != null)
                audioSource.PlayOneShot(hitSound);
            if (hitParticle != null)
                Instantiate(hitParticle, transform.position + Vector3.up * 0.5f, Quaternion.identity);
        }
        
        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        
        if(currentHealth == 0)
            Respawn();
        
        if (UIHandler.instance != null)
            UIHandler.instance.SetHealthValue(currentHealth / (float)maxHealth);
        //UIHealthBar.Instance.SetValue(currentHealth / (float)maxHealth);

        UpdateHealthUI();
    }

    // ===== 找场景 Canvas 里的血条 Image（名字叫 HealthBar）=====
    void FindUGUIHealthBar()
    {
        GameObject barObject = GameObject.Find("HealthBar");
        if (barObject != null)
        {
            uguiHealthBar = barObject.GetComponent<Image>();
        }

        if (uguiHealthBar == null)
        {
            // 兜底：在场景所有 Image 里找名字带 HealthBar 的
            Image[] images = FindObjectsOfType<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i].name.Contains("HealthBar"))
                {
                    uguiHealthBar = images[i];
                    break;
                }
            }
        }

        if (uguiHealthBar != null)
        {
            uguiHealthBar.type = Image.Type.Filled;
            uguiHealthBar.fillMethod = Image.FillMethod.Horizontal;
            uguiHealthBar.fillOrigin = (int)Image.OriginHorizontal.Left;
            uguiHealthBar.fillAmount = 1f;
        }
    }

    // ===== 统一刷新血量显示（UI Toolkit 血条 + Canvas 血条）=====
    void UpdateHealthUI()
    {
        float percentage = Mathf.Clamp01(currentHealth / (float)maxHealth);

        if (UIHandler.instance != null)
        {
            UIHandler.instance.SetHealthValue(percentage);
        }

        if (uguiHealthBar != null)
        {
            uguiHealthBar.fillAmount = percentage;
        }
    }

    // 场景里没有 UIHandler 时，简单显示生命值和无敌状态；对话也用屏幕文字兜底
    void OnGUI()
    {
        if (UIHandler.instance == null)
        {
            GUI.Box(new Rect(20, 20, 200, 22), "");
            GUI.Box(new Rect(20, 20, 200f * currentHealth / maxHealth, 22), "");
            GUI.Label(new Rect(20, 44, 300, 22), "HP: " + currentHealth + "/" + maxHealth);
            if (isInvincible)
                GUI.Label(new Rect(20, 66, 300, 22), "INVINCIBLE");
            if (powerInvincible)
                GUI.Label(new Rect(20, 88, 300, 22), "POWER INVINCIBLE");
        }

        // 只有 Canvas 对话框没建起来时，才用屏幕文字兜底
        if (dialogPanel == null && fallbackDialogTimer > 0 && !string.IsNullOrEmpty(fallbackDialog))
        {
            // 默认 GUI 字体不含中文，这里换成系统/项目里的中文字体
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.font = GetUIFont();
            style.fontSize = 18;
            style.alignment = TextAnchor.MiddleCenter;
            style.wordWrap = true;
            style.clipping = TextClipping.Clip;

            // 框宽固定，框高按文字实际高度算，保证文字一定在框内、不突出去
            float w = Mathf.Min(Screen.width - 80f, 620f);
            float padding = 24f;
            float innerW = w - padding * 2f;
            float textHeight = style.CalcHeight(new GUIContent(fallbackDialog), innerW);
            float h = Mathf.Max(96f, textHeight + padding * 2f);

            Rect boxRect = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 40f, w, h);
            GUI.Box(boxRect, "");

            // 用裁剪区域兜底，任何情况下文字都不会溢出背景框
            Rect innerRect = new Rect(boxRect.x + padding, boxRect.y + padding, innerW, h - padding * 2f);
            GUI.BeginClip(innerRect);
            GUI.Label(new Rect(0f, 0f, innerRect.width, innerRect.height), fallbackDialog, style);
            GUI.EndClip();
        }
    }

    // ===== 取一个支持中文的字体（优先项目内的黑体）=====
    Font GetUIFont()
    {
        if (uiFont == null)
        {
            uiFont = Resources.Load<Font>("Fonts/simhei");
        }

        if (uiFont == null)
        {
            uiFont = Font.CreateDynamicFontFromOSFont(
                new string[] { "Microsoft YaHei", "SimHei", "SimSun", "Arial" }, 18);
        }

        return uiFont;
    }

    // ===== 没有 UI Toolkit 对话窗口时的兜底提示 =====
    void ShowFallbackDialog(string message)
    {
        fallbackDialog = message;
        fallbackDialogTimer = 3.0f;

        // 优先用 Canvas 里的对话框：位置固定、不会跑、不会溢出背景框
        if (dialogPanel != null)
        {
            // 先激活，父级尺寸才有效，然后再把文字严格收进框内
            dialogPanel.SetActive(true);

            if (dialogText != null)
            {
                FitDialogText(dialogText);
                dialogText.text = message;
                dialogText.ForceMeshUpdate();
            }

            // 诊断日志：能看出对话框显示在哪、有没有被缩放成 0
            Canvas parentCanvas = dialogPanel.GetComponentInParent<Canvas>();
            Debug.Log(string.Format(
                "[对话] 显示 {0} | activeInHierarchy={1} | 世界坐标={2} | 实际缩放={3} | 框尺寸={4} | 文字尺寸={5} | Canvas={6}({7}) | 文字='{8}'",
                dialogPanel.name,
                dialogPanel.activeInHierarchy,
                dialogPanel.transform.position.ToString("F2"),
                dialogPanel.transform.lossyScale.ToString("F3"),
                ((RectTransform)dialogPanel.transform).rect.size.ToString("F1"),
                dialogText != null ? dialogText.rectTransform.rect.size.ToString("F1") : "-",
                parentCanvas != null ? parentCanvas.name : "无",
                parentCanvas != null ? parentCanvas.renderMode.ToString() : "-",
                message));
        }
    }

    // ===== 准备对话框：优先用场景里你自己搭的（Canvas/DialogFrame/Text），没有才自建 =====
    void BuildDialogPanel()
    {
        if (dialogPanel != null)
        {
            return;
        }

        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogWarning("[对话] 场景里没有 Canvas，对话框改用屏幕文字显示");
            return;
        }

        // 1) 先找场景里已有的对话框（名字里带 dialog 的都算，不限层级、不依赖 Canvas）
        Transform existing = FindDialogInCanvas(null);
        if (existing != null)
        {
            dialogPanel = existing.gameObject;
            dialogText = dialogPanel.GetComponentInChildren<TextMeshProUGUI>(true);

            if (dialogText != null)
            {
                FitDialogText(dialogText);
            }

            // 关键：Play 一开始必须是藏起来的
            dialogPanel.SetActive(false);
            Debug.Log("[对话] 使用场景里的对话框: " + dialogPanel.name + "，文字对象: " + (dialogText != null ? dialogText.name : "未找到"));
            return;
        }

        // 背景框
        dialogPanel = new GameObject("DialogPanel", typeof(RectTransform), typeof(Image));
        dialogPanel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = dialogPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.15f, 0f);
        panelRect.anchorMax = new Vector2(0.85f, 0f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.anchoredPosition = new Vector2(0f, 48f);
        panelRect.sizeDelta = new Vector2(0f, 150f);
        panelRect.localScale = Vector3.one;

        Image bg = dialogPanel.GetComponent<Image>();
        bg.color = new Color(0.10f, 0.12f, 0.18f, 0.92f);
        bg.raycastTarget = false;

        // 文字（撑满背景框内部，留出内边距；超出用省略号截断，绝不外溢）
        GameObject textObject = new GameObject("DialogText", typeof(RectTransform));
        textObject.transform.SetParent(dialogPanel.transform, false);

        dialogText = textObject.AddComponent<TextMeshProUGUI>();
        dialogText.fontSize = 26f;
        dialogText.color = Color.white;
        dialogText.alignment = TextAlignmentOptions.MidlineLeft;

        FitDialogText(dialogText);
        dialogText.text = "";

        dialogPanel.SetActive(false);
        Debug.Log("[对话] 已自建对话框 DialogPanel");
    }

    // 按名字找对话框（DialogFrame / dialogFrame / DialogPanel 都认），
// 传 null 表示全场景搜索（含未激活对象），这样不受 Canvas 层级影响
    Transform FindDialogInCanvas(Transform root)
    {
        Transform[] all = root != null
            ? root.GetComponentsInChildren<Transform>(true)
            : FindObjectsOfType<Transform>(true);

        for (int i = 0; i < all.Length; i++)
        {
            if (!all[i].name.ToLowerInvariant().Contains("dialog"))
            {
                continue;
            }

            if (all[i].GetComponentInChildren<TextMeshProUGUI>(true) != null)
            {
                return all[i];
            }
        }

        return null;
    }

    // 只做"不改变布局"的文字设置：不动 RectTransform、不动缩放、不动字号，
// 避免把你自己摆好的文字位置弄乱
    void FitDialogText(TextMeshProUGUI text)
    {
        text.enableWordWrapping = true;
        text.overflowMode = TextOverflowModes.Truncate; // 超出部分直接裁掉，不画到框外
        text.enableAutoSizing = true;
        text.fontSizeMin = 6f;
        text.raycastTarget = false;

        // 把文字收进背景框：撑满父级 + 按父级尺寸留内边距，字号自适应
        RectTransform rect = text.rectTransform;
        RectTransform parent = rect.parent as RectTransform;

        float parentW = parent != null ? Mathf.Abs(parent.rect.width) : 300f;
        float parentH = parent != null ? Mathf.Abs(parent.rect.height) : 120f;
        if (parentW <= 1f) { parentW = 300f; }
        if (parentH <= 1f) { parentH = 120f; }

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;

        float padX = parentW * 0.08f;
        float padY = parentH * 0.12f;
        rect.offsetMin = new Vector2(padX, padY);
        rect.offsetMax = new Vector2(-padX, -padY);

        text.fontSizeMax = Mathf.Clamp(parentH * 0.40f, 10f, 48f);
        text.alignment = TextAlignmentOptions.MidlineLeft;

        // 立刻按新尺寸重算，避免第一帧还是竖排 / 溢出
        text.ForceMeshUpdate();
    }

    //===== 新增：给道具调用，开启霸体 =====
    public void SetPowerInvincible(float duration)
    {
        powerInvincible = true;
        powerInvincibleTimer = duration;
        spriteRenderer.color = powerBuffColor;
    }
    
    void Respawn()
    {
        ChangeHealth(maxHealth);
        transform.position = respawnPosition != null ? respawnPosition.position : startPosition;
    }
    
    // =============== PROJECTICLE ========================
    void LaunchProjectile(InputAction.CallbackContext context)
    {
        LaunchProjectile();
    }

    void LaunchProjectile()
    {
        if (projectilePrefab == null)
        {
            return;
        }

        // 没子弹就打不出去
        if (bulletCount <= 0)
        {
            Debug.Log("[子弹] 没有子弹了，先去捡 CollectibleAmmo");
            return;
        }

        GameObject projectileObject = Instantiate(projectilePrefab, rigidbody2d.position + Vector2.up * 0.5f, Quaternion.identity);

        Projectile projectile = projectileObject.GetComponent<Projectile>();
        projectile.Launch(lookDirection, 300);

        animator.SetTrigger("Launch");

        if (audioSource != null && shootingSound != null)
        {
            audioSource.PlayOneShot(shootingSound);
        }

        // 打出 1 发，数量 -1
        ConsumeBullet(1);
    }

    // 发射消耗子弹，图标同步减少
    void ConsumeBullet(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        bulletCount = Mathf.Clamp(bulletCount - amount, 0, bulletMax);
        UpdateBulletCountUI();
        Debug.Log("[子弹] 发射 1 发，剩余 " + bulletCount + "/" + bulletMax);
    }

    // ===== 子弹计数（图标上的 0/10）=====
    // 给拾取物用：当前子弹数 / 上限（赋值时自动夹紧到 0~上限 并刷新图标）
    public int MyCurBulletCount
    {
        get { return bulletCount; }
        set
        {
            bulletCount = Mathf.Clamp(value, 0, bulletMax);
            UpdateBulletCountUI();
        }
    }

    public int MyMaxBulletCount
    {
        get { return bulletMax; }
        set
        {
            bulletMax = Mathf.Max(1, value);
            UpdateBulletCountUI();
        }
    }

    void UpdateBulletCountUI()
    {
        string text = bulletCount + "/" + bulletMax;

        if (bulletCountText != null)
        {
            bulletCountText.text = text;
        }

        if (bulletCountTextLegacy != null)
        {
            bulletCountTextLegacy.text = text;
        }
    }

    // 找场景里显示“0/10”的文本（按名字关键词或内容格式匹配）
    void FindBulletCounterText()
    {
        TextMeshProUGUI[] tmps = FindObjectsOfType<TextMeshProUGUI>(true);
        for (int i = 0; i < tmps.Length; i++)
        {
            if (IsBulletCounterObject(tmps[i].name, tmps[i].text))
            {
                bulletCountText = tmps[i];
                TryParseDenominator(tmps[i].text);
                Debug.Log("[子弹] 使用 TMP 计数文本: " + tmps[i].name + "，上限 " + bulletMax);
                return;
            }
        }

        Text[] legacyTexts = FindObjectsOfType<Text>(true);
        for (int i = 0; i < legacyTexts.Length; i++)
        {
            if (IsBulletCounterObject(legacyTexts[i].name, legacyTexts[i].text))
            {
                bulletCountTextLegacy = legacyTexts[i];
                TryParseDenominator(legacyTexts[i].text);
                Debug.Log("[子弹] 使用 Text 计数文本: " + legacyTexts[i].name + "，上限 " + bulletMax);
                return;
            }
        }

        Debug.LogWarning("[子弹] 没找到显示 0/10 的文本，计数不会显示");
    }

    bool IsBulletCounterObject(string objectName, string content)
    {
        string n = (objectName ?? "").ToLowerInvariant();
        if (n.Contains("bullet") || n.Contains("ammo") || n.Contains("count") || n.Contains("子弹"))
        {
            return true;
        }

        return LooksLikeCounter(content);
    }

    // 形如 "0/10" 才算计数文本
    bool LooksLikeCounter(string content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return false;
        }

        int slash = content.IndexOf('/');
        if (slash <= 0 || slash >= content.Length - 1)
        {
            return false;
        }

        int left;
        int right;
        return int.TryParse(content.Substring(0, slash).Trim(), out left)
            && int.TryParse(content.Substring(slash + 1).Trim(), out right);
    }

    // 从 "0/10" 里读出分母当上限：界面写 10 就最多加到 10
    void TryParseDenominator(string content)
    {
        if (string.IsNullOrEmpty(content))
        {
            return;
        }

        int slash = content.IndexOf('/');
        if (slash <= 0 || slash >= content.Length - 1)
        {
            return;
        }

        int denominator;
        if (int.TryParse(content.Substring(slash + 1).Trim(), out denominator) && denominator > 0)
        {
            bulletMax = denominator;
        }
    }
    
    // =============== SOUND ==========================

    //Allow to play a sound on the player sound source. used by Collectible
    public void PlaySound(AudioClip clip)
    {
        // clip 没挂时静默跳过，避免 PlayOneShot(null) 刷警告
        if (audioSource == null || clip == null)
        {
            return;
        }

        audioSource.PlayOneShot(clip);
    }
}
