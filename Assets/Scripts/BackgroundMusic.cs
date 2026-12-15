using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 背景音乐：进场景自动播放 Assets/Resources/Audio/BGM.wav。
/// 用 DontDestroyOnLoad 常驻，重试 / 重开场景音乐不会断、也不会叠成两首。
/// 暂停菜单把 Time.timeScale 设 0 的时候，音频会被 AudioListener.pause 一起暂停。
/// </summary>
public class BackgroundMusic : MonoBehaviour
{
    [Tooltip("背景音乐音量 0~1")]
    public float volume = 0.35f;

    static BackgroundMusic instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsurePlaying();
    }

    public static void EnsurePlaying()
    {
        if (instance != null)
        {
            return;
        }

        AudioClip clip = Resources.Load<AudioClip>("Audio/BGM");
        if (clip == null)
        {
            Debug.LogWarning("[BGM] 没找到 Assets/Resources/Audio/BGM.wav，背景音乐不会播放");
            return;
        }

        GameObject go = new GameObject("BackgroundMusic");
        DontDestroyOnLoad(go);

        AudioSource source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0.35f;

        instance = go.AddComponent<BackgroundMusic>();
        instance.volume = source.volume;

        source.Play();
        Debug.Log("[BGM] 背景音乐已开始播放: " + clip.name);
    }

    void Update()
    {
        // 运行中改音量也能生效
        AudioSource source = GetComponent<AudioSource>();
        if (source != null && !Mathf.Approximately(source.volume, volume))
        {
            source.volume = volume;
        }
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
}