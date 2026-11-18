using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class BackgroundMusic : MonoBehaviour
{
    private static BackgroundMusic instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance() { instance = null; }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        var source = GetComponent<AudioSource>();
        source.loop = true;
        source.spatialBlend = 0f;
        if (source.clip != null && !source.isPlaying) source.Play();
    }

    private void OnDestroy() { if (instance == this) instance = null; }
}
