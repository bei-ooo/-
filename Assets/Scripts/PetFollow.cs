using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 宠物跟随：弹簧式平滑跟随（SmoothDamp）。
/// 角色加速跑开时宠物会"慢半拍"还没跟上，角色减速停下时宠物再匀速地追到位，
/// 中间那段延迟就是 smoothTime（弹性时间），调大更拖、调小更贴身。
/// 场景里没有宠物时会自动生成一只，不用手动挂。
/// </summary>
public class PetFollow : MonoBehaviour
{
    [Tooltip("跟随目标，留空会自动找 Ruby")]
    public Transform target;

    [Tooltip("弹性时间：宠物落后多少秒才追上，越大越拖")]
    public float smoothTime = 0.45f;

    [Tooltip("宠物最大移动速度")]
    public float maxSpeed = 9f;

    [Tooltip("停在角色左边/右边多远、高低多少（x 为身后的距离）")]
    public Vector2 offset = new Vector2(-1.25f, 0.15f);

    [Tooltip("超过这个距离就直接瞬移过去（防止掉队太远）")]
    public float teleportDistance = 6f;

    [Tooltip("宠物高度相对 Ruby 高度的比例，0.6 就是 60%（比 Ruby 小）")]
    public float sizeRatio = 0.6f;

    Vector3 velocity;
    SpriteRenderer spriteRenderer;
    float lastTargetX;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        if (target == null)
        {
            RubyController ruby = FindObjectOfType<RubyController>();
            if (ruby != null)
            {
                target = ruby.transform;
            }
        }

        if (target != null)
        {
            lastTargetX = target.position.x;
            // 出生时直接站到目标身后，避免开局从远处飘过来
            transform.position = GetGoalPosition();
        }

        if (spriteRenderer != null && target != null)
        {
            SpriteRenderer rubySr = target.GetComponentInChildren<SpriteRenderer>();
            if (rubySr != null)
            {
                spriteRenderer.sortingOrder = rubySr.sortingOrder - 1;
                spriteRenderer.sortingLayerID = rubySr.sortingLayerID;
            }
        }
    }

    void Update()
    {
        if (target == null)
        {
            return;
        }

        // 暂停（timeScale = 0）时宠物不动
        if (Time.timeScale <= 0f)
        {
            return;
        }

        Vector3 goal = GetGoalPosition();

        // 距离太远直接拉回来，免得永远追不上
        if (Vector3.Distance(transform.position, goal) > teleportDistance)
        {
            transform.position = goal;
            velocity = Vector3.zero;
            return;
        }

        // 核心：SmoothDamp —— 有弹性时间的平滑跟随
        transform.position = Vector3.SmoothDamp(
            transform.position, goal, ref velocity, smoothTime, maxSpeed, Time.deltaTime);

        // 面朝角色移动的方向
        if (spriteRenderer != null)
        {
            float dir = target.position.x - transform.position.x;
            if (Mathf.Abs(dir) > 0.05f)
            {
                spriteRenderer.flipX = dir < 0f;
            }
        }
    }

    // 目标位置：角色身后（按角色朝向决定在左还是右）
    Vector3 GetGoalPosition()
    {
        float facing = transform.position.x < target.position.x ? 1f : -1f;
        float x = Mathf.Abs(offset.x) * facing;
        return target.position + new Vector3(offset.x < 0f ? -x : x, offset.y, 0f);
    }

    // 每次加载场景（含“重试”重开）都检查一遍，没有宠物就生成一只
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        AutoSpawnPet();
    }

    static void AutoSpawnPet()
    {
        if (FindObjectOfType<PetFollow>() != null)
        {
            return;
        }

        RubyController ruby = FindObjectOfType<RubyController>();
        if (ruby == null)
        {
            Debug.LogWarning("[宠物] 场景里没有 RubyController，未生成宠物");
            return;
        }

        Sprite sprite = Resources.Load<Sprite>("Pet/PetCat");
        if (sprite == null)
        {
            Debug.LogWarning("[宠物] 没找到 Resources/Pet/PetCat 贴图，未生成宠物");
            return;
        }

        GameObject pet = new GameObject("PetCat");
        SpriteRenderer sr = pet.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;

        SpriteRenderer rubySr = ruby.GetComponentInChildren<SpriteRenderer>();
        if (rubySr != null)
        {
            sr.sortingOrder = rubySr.sortingOrder - 1;
            sr.sortingLayerID = rubySr.sortingLayerID;
        }

        // 按 Ruby 的实际高度算宠物缩放：宠物一定比 Ruby 小
        float rubyHeight = 2.54f;
        if (rubySr != null && rubySr.sprite != null)
        {
            rubyHeight = rubySr.sprite.bounds.size.y * Mathf.Abs(ruby.transform.lossyScale.y);
        }

        float petHeight = sprite.bounds.size.y;
        if (petHeight <= 0.0001f)
        {
            petHeight = 5.12f;
        }

        float scale = rubyHeight * 0.6f / petHeight;
        pet.transform.localScale = Vector3.one * scale;

        pet.transform.position = ruby.transform.position + new Vector3(-1.25f, 0.15f, 0f);

        PetFollow follow = pet.AddComponent<PetFollow>();
        follow.target = ruby.transform;
        follow.sizeRatio = 0.6f;

        Debug.Log("[宠物] 已生成 PetCat，缩放 " + scale.ToString("0.000") + "（Ruby 高度 " + rubyHeight.ToString("0.00") + "）");
    }
}