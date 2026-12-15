using UnityEngine;

/// <summary>
/// Will handle giving health to the character when they enter the trigger.
/// </summary>
public class HealthCollectible : MonoBehaviour 
{
    void OnTriggerEnter2D(Collider2D other)
    {
        RubyController controller = other.GetComponent<RubyController>();
        if (controller == null)
        {
            // 碰撞体挂在主角子物体上时，也能找到主角
            controller = other.GetComponentInParent<RubyController>();
        }

        if (controller != null)
        {
            controller.ChangeHealth(1);

            // 拾取烟花特效
            PickupEffectPlayer.Play(transform.position);

            // 如果这个 Health 下面还挂着别的 Health（被拖成了子物体），
            // 先把它们拆到同一层级，避免 Destroy 父物体时把其它血包一起删掉
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.GetComponent<HealthCollectible>() != null)
                {
                    child.SetParent(transform.parent, true);
                }
            }

            Destroy(gameObject);
        }
    }
}
