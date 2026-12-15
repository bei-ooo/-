using UnityEngine;

/// <summary>
/// 拾取道具时播放烟花/粒子特效的统一入口。
/// 特效预制体放在 Assets/Resources/PickupEffect.prefab，运行时可自动加载，
/// 不需要在 Inspector 里手动拖引用。
/// </summary>
public static class PickupEffectPlayer
{
    const string ResourcePath = "PickupEffect";
    const string SoundPath = "Audio/PickupSound";

    static GameObject m_Prefab;
    static AudioClip m_PickupClip;

    /// <summary>
    /// 在世界坐标 worldPosition 处播放一次拾取特效，并播放拾取音效。
    /// </summary>
    public static void Play(Vector3 worldPosition)
    {
        PlaySound(worldPosition);

        GameObject prefab = GetPrefab();
        if (prefab == null)
        {
            return;
        }

        GameObject effect = Object.Instantiate(prefab, worldPosition, Quaternion.identity);

        // 预制体是 playOnAwake，这里再主动 Play 一次，保证每次都从头播放
        ParticleSystem[] systems = effect.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            systems[i].Clear();
            systems[i].Play();
        }

        // 兜底：预制体自身 stopAction = Destroy 会在 3 秒后自动销毁，
        // 万一被改成别的方式，这里 4 秒后强制清掉，避免残留对象
        Object.Destroy(effect, 4f);
    }

    // 拾取音效：Resources/Audio/PickupSound.wav，找不到就静默跳过
    static void PlaySound(Vector3 worldPosition)
    {
        if (m_PickupClip == null)
        {
            m_PickupClip = Resources.Load<AudioClip>(SoundPath);
        }

        if (m_PickupClip == null)
        {
            return;
        }

        AudioSource.PlayClipAtPoint(m_PickupClip, worldPosition, 1f);
    }

    static GameObject GetPrefab()
    {
        if (m_Prefab == null)
        {
            m_Prefab = Resources.Load<GameObject>(ResourcePath);
        }

        if (m_Prefab == null)
        {
            Debug.LogWarning("找不到拾取特效：Assets/Resources/PickupEffect.prefab");
        }

        return m_Prefab;
    }
}