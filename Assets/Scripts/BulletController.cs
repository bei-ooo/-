using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 控制子弹的移动、碰撞
/// </summary>
public class BulletController : MonoBehaviour
{
    Rigidbody2D rbody;

    // Awake 在 Instantiate 时立刻执行，保证紧接着调用 Move 时 rbody 已经拿到
    void Awake()
    {
        rbody = GetComponent<Rigidbody2D>();
    }

    // Start is called before the first frame update
    void Start()
    {
        //子弹飞出 3 秒后自动销毁，避免场景里无限堆积
        Destroy(gameObject, 3f);
    }

    // Update is called once per frame
    void Update()
    {
        //跑出很远后也销毁
        if (transform.position.sqrMagnitude > 1000f * 1000f)
            Destroy(gameObject);
    }

    /// <summary>
    /// 移动子弹
    /// </summary>
    /// <param name="moveDirection"></param>
    /// <param name="moveForce"></param>
    public void Move(Vector2 moveDirection, float moveForce)
    {
        if (rbody == null)
            rbody = GetComponent<Rigidbody2D>();
        rbody.AddForce(moveDirection * moveForce);
    }

    //撞到敌人、墙壁等任何物体就销毁
    void OnCollisionEnter2D(Collision2D other)
    {
        Destroy(gameObject);
    }
}
