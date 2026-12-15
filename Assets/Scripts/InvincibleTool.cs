using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 吃掉这个道具后，给主角加一段时间的“无敌”（霸体，不掉血）
/// </summary>
public class PowerInvincibleItem : MonoBehaviour
{
    public float buffTime = 3f;
    public AudioClip pickSound;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 不依赖 Tag，直接找主角身上的 RubyController（自己身上没有就往上找）
        RubyController ruby = other.GetComponent<RubyController>();
        if (ruby == null)
        {
            ruby = other.GetComponentInParent<RubyController>();
        }
        if (ruby == null)
        {
            return;
        }

        ruby.SetPowerInvincible(buffTime);
        if (pickSound != null)
        {
            ruby.PlaySound(pickSound);
        }

        // 拾取烟花特效
        PickupEffectPlayer.Play(transform.position);

        // 如果这个蛋糕下面还套着别的蛋糕，先把它们拆出来，避免一起被删掉
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.GetComponent<PowerInvincibleItem>() != null)
            {
                child.SetParent(transform.parent, true);
            }
        }

        Destroy(gameObject);
    }
}