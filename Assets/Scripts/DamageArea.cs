using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 伤害陷阱相关
/// </summary>
public class DamageArea : MonoBehaviour
{
    void OnTriggerStay2D(Collider2D other)
    {
        PlayerController pc = other.GetComponent<PlayerController>();
        if (pc != null)
        {
            pc.ChangeHealth(-1);
            Debug.Log("玩家碰撞到伤害陷阱");
            return;
        }
        //也兼容官方 RubyController
        RubyController rc = other.GetComponent<RubyController>();
        if (rc != null)
        {
            rc.ChangeHealth(-1);
            Debug.Log("玩家碰撞到伤害陷阱");
        }
    }
}
