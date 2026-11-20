using UnityEngine;

/// <summary>Audio routing foundation. Original soundtrack clips will be assigned as licensed assets.</summary>
public class E445Audio : MonoBehaviour
{
    public static E445Audio Instance { get; private set; }
    public AudioSource MusicSource { get; private set; }
    public AudioSource SfxSource { get; private set; }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this; DontDestroyOnLoad(gameObject);
        MusicSource = gameObject.AddComponent<AudioSource>();
        SfxSource = gameObject.AddComponent<AudioSource>();
        MusicSource.loop = true; MusicSource.playOnAwake = false; SfxSource.playOnAwake = false;
        ApplyVolumes();
    }
    public void ApplyVolumes()
    {
        if (MusicSource != null) MusicSource.volume = E445Settings.Music;
        if (SfxSource != null) SfxSource.volume = E445Settings.Sfx;
    }
    public void PlayMusic(AudioClip clip) { if (clip == null) return; MusicSource.clip = clip; MusicSource.loop = true; MusicSource.Play(); }
    public void PlaySfx(AudioClip clip) { if (clip != null) SfxSource.PlayOneShot(clip, E445Settings.Sfx); }
}
