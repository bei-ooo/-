using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 子弹补给包：Ruby 拾取后子弹数 +bulletCount（默认 2）。
/// 规则：加上去不超过上限（图标里的 10）才拾取；一旦会超过上限，就吃不掉、留在原地。
/// </summary>
public class BulletBag : MonoBehaviour
{
    // 拾取一次增加的子弹数量
    public int bulletCount = 2;

    void OnTriggerEnter2D(Collider2D other)
    {
        RubyController pc = other.GetComponent<RubyController>();
        if (pc == null)
        {
            pc = other.GetComponentInParent<RubyController>();
        }

        if (pc == null)
        {
            return;
        }

        // 关键：加上新数量后仍在 10 以内才允许拾取
        if (pc.MyCurBulletCount + bulletCount <= pc.MyMaxBulletCount)
        {
            pc.MyCurBulletCount += bulletCount;
            PickupEffectPlayer.Play(transform.position);
            Destroy(gameObject);
            Debug.Log("[弹药] 拾取 +" + bulletCount + "，当前 " + pc.MyCurBulletCount + "/" + pc.MyMaxBulletCount);
        }
        else
        {
            // 会超过上限：不拾取，补给包留在原地
            Debug.Log("[弹药] 当前 " + pc.MyCurBulletCount + "/" + pc.MyMaxBulletCount
                + "，再加 " + bulletCount + " 会超过上限，不拾取");
        }
    }
}