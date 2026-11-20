using UnityEngine;

/// <summary>
/// Runtime-generated original ambience and combat cues.
/// All character and boss dialogue remains text-only; no voice assets are used.
/// </summary>
public class E445Audio : MonoBehaviour
{
    public static E445Audio Instance { get; private set; }
    public AudioSource MusicSource { get; private set; }
    public AudioSource SfxSource { get; private set; }

    private AudioClip ambience;
    private AudioClip parryCue;
    private AudioClip pickupCue;
    private AudioClip dashCue;
    private AudioClip bossCue;
    private AudioClip shotCue;
    private AudioClip damageCue;
    private AudioClip reloadCue;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        MusicSource = gameObject.AddComponent<AudioSource>();
        SfxSource = gameObject.AddComponent<AudioSource>();
        MusicSource.loop = true;
        MusicSource.playOnAwake = false;
        MusicSource.spatialBlend = 0f;
        SfxSource.playOnAwake = false;
        SfxSource.spatialBlend = 0f;

        ambience = CreateAmbient();
        parryCue = CreateSweep("E445 Parry", 0.22f, 880f, 1760f, 0.22f);
        pickupCue = CreateSweep("E445 Pickup", 0.18f, 520f, 1040f, 0.18f);
        dashCue = CreateSweep("E445 Dash", 0.2f, 180f, 720f, 0.24f);
        bossCue = CreateSweep("E445 Boss Arrival", 0.85f, 110f, 55f, 0.3f);
        shotCue = CreateSweep("E445 Weapon Pulse", 0.12f, 240f, 90f, 0.16f);
        damageCue = CreateSweep("E445 Damage Impact", 0.24f, 95f, 42f, 0.28f);
        reloadCue = CreateSweep("E445 Reload", 0.32f, 330f, 660f, 0.12f);

        MusicSource.clip = ambience;
        MusicSource.Play();
        ApplyVolumes();
    }

    private AudioClip CreateAmbient()
    {
        const int rate = 22050;
        const int seconds = 16;
        float[] samples = new float[rate * seconds];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float swell = 0.55f + 0.45f * Mathf.Sin(t * 0.39f);
            float low = Mathf.Sin(2f * Mathf.PI * 55f * t);
            float fifth = Mathf.Sin(2f * Mathf.PI * 82.4f * t + 0.4f);
            float shimmer = Mathf.Sin(2f * Mathf.PI * (164.8f + 1.8f * Mathf.Sin(t * 0.22f)) * t);
            samples[i] = (low * 0.48f + fifth * 0.24f + shimmer * 0.08f) * swell * 0.055f;
        }
        AudioClip clip = AudioClip.Create("E445 Original Ambient Drone", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateSweep(string clipName, float seconds, float startHz, float endHz, float volume)
    {
        const int rate = 22050;
        int count = Mathf.Max(1, Mathf.RoundToInt(rate * seconds));
        float[] samples = new float[count];
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            float frequency = Mathf.Lerp(startHz, endHz, t);
            float envelope = Mathf.Sin(Mathf.PI * t);
            samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * seconds * t) * envelope * volume;
        }
        AudioClip clip = AudioClip.Create(clipName, count, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    public void ApplyVolumes()
    {
        if (MusicSource != null) MusicSource.volume = E445Settings.Music;
        if (SfxSource != null) SfxSource.volume = E445Settings.Sfx;
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || MusicSource == null) return;
        MusicSource.clip = clip;
        MusicSource.loop = true;
        MusicSource.Play();
    }

    public void PlaySfx(AudioClip clip)
    {
        if (clip != null && SfxSource != null) SfxSource.PlayOneShot(clip);
    }

    public void PlayParry() { PlaySfx(parryCue); }
    public void PlayPickup() { PlaySfx(pickupCue); }
    public void PlayDash() { PlaySfx(dashCue); }
    public void PlayBossArrival() { PlaySfx(bossCue); }
    public void PlayWeaponPulse() { PlaySfx(shotCue); }
    public void PlayDamage() { PlaySfx(damageCue); }
    public void PlayReload() { PlaySfx(reloadCue); }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
