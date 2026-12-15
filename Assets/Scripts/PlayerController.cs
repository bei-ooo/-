using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 控制角色移动、生命、动画等
/// </summary>
public class PlayerController : MonoBehaviour
{
    public float speed = 5f;//移动速度

    [SerializeField]
    private int maxHealth = 5;//最大生命值

    private int currentHealth;//当前生命值

    public int MyMaxHealth
    {
        get { return maxHealth; }
    }
    public int MyCurrentHealth
    {
        get { return currentHealth; }
    }
    private float invincibleTime = 2f;//无敌时间2秒

    private float invincibleCounter;//无敌计时器

    private bool isInvincible;//是否处于无敌状态
    Rigidbody2D rbody;//刚体组件
    Vector2 moveInput;
    public GameObject bulletPrefab;//子弹预制体（不手动拖的话会加载 Resources/Bullet）
    public float bulletForce = 300f;//子弹发射力度
    private Vector2 lookDirection = new Vector2(1f, 0f);//最后一次移动的方向，也就是发射方向
    private float shootCooldown = 0.25f;//两次射击之间的间隔
    private float shootTimer;//射击冷却计时器
    // Start is called before the first frame update
    void Start()
    {
        rbody = GetComponent<Rigidbody2D>();
        currentHealth = maxHealth;
        isInvincible = false;
        invincibleCounter = 0;
    }

    // Update is called once per frame
    void Update()
    {
        moveInput.x = Input.GetAxisRaw("Horizontal");//控制水平移动方向 A:-1 D:1 0
        moveInput.y = Input.GetAxisRaw("Vertical");//控制垂直移动方向 W:1 S:-1 0
        //斜向时限制输入长度为 1，避免斜着走更快
        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput = moveInput.normalized;
        }
        if (moveInput.sqrMagnitude > 0f)
        {
            lookDirection = moveInput.normalized;//记住朝向
        }
        if (isInvincible)
        {
            invincibleCounter -= Time.deltaTime;
            if (invincibleCounter <= 0)
            {
                isInvincible = false;//倒计时结束以后，取消无敌状态
            }
        }
        //射击：G 键（也兼容空格、鼠标左键/Ctrl），带冷却时间
        shootTimer -= Time.deltaTime;
        if ((Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.Space) || Input.GetButtonDown("Fire1")) && shootTimer <= 0f)
        {
            Shoot();
            shootTimer = shootCooldown;
        }
    }

    void Shoot()
    {
        GameObject prefab = bulletPrefab;
        if (prefab == null)
        {
            prefab = Resources.Load<GameObject>("Bullet");//没在 Inspector 指定时的默认子弹
        }
        if (prefab == null)
        {
            Debug.LogWarning("没有设置子弹预制体");
            return;
        }
        GameObject bullet = Instantiate(prefab, rbody.position + lookDirection * 0.6f, Quaternion.identity);
        BulletController bc = bullet.GetComponent<BulletController>();
        if (bc != null)
        {
            bc.Move(lookDirection, bulletForce);
        }
    }

    public void StartInvincible()
    {
        isInvincible = true;
        invincibleCounter = invincibleTime;
    }

    public void ChangeHealth(int amount)
    {//把玩家生命值约束在 0 和最大生命值之间
        //如果玩家受到伤害
        if (amount < 0)
        {
            if (isInvincible)
            {
                return;
            }
            else
            {
                isInvincible = true;
                invincibleCounter = invincibleTime;
            }
        }

        currentHealth += amount;
        Debug.Log(currentHealth + "/" + maxHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        Debug.Log(currentHealth + "/" + maxHealth);
    }
    //物理移动放进 FixedUpdate，MovePosition 每个物理步只调用一次
    void FixedUpdate()
    {
        rbody.MovePosition(rbody.position + moveInput * speed * Time.fixedDeltaTime);
    }
}
