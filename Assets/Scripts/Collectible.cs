using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 草莓被玩家碰撞时检测的相关类
/// </summary>
public class Collectible : MonoBehaviour
{
    /// <summary>
    /// 碰撞检测相关
    /// </summary>
    /// <param name="other"></param>
    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController pc = other.GetComponent<PlayerController>();
        if (pc == null)
        {
            pc = other.GetComponentInParent<PlayerController>();
        }
        if (pc != null)
        {
            if (pc.MyCurrentHealth < pc.MyMaxHealth)
            {
                pc.ChangeHealth(1);
                PickupEffectPlayer.Play(transform.position);
                Debug.Log("玩家碰撞到草莓");
                Destroy(this.gameObject);
            }
            return;
        }
        //也兼容官方 RubyController
        RubyController rc = other.GetComponent<RubyController>();
        if (rc == null)
        {
            rc = other.GetComponentInParent<RubyController>();
        }
        if (rc != null)
        {
            if (rc.health < rc.maxHealth)
            {
                rc.ChangeHealth(1);
                PickupEffectPlayer.Play(transform.position);
                Debug.Log("玩家碰撞到草莓");
                Destroy(this.gameObject);
            }
        }
    }
}