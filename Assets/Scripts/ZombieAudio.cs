using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ZombieAudio : MonoBehaviour
{
    [Header("Audio Source")]
    public AudioSource source;

    [Header("Clips")]
    public List<AudioClip> idleClips = new List<AudioClip>();
    public List<AudioClip> aggroClips = new List<AudioClip>();
    public List<AudioClip> attackClips = new List<AudioClip>();
    public List<AudioClip> painClips = new List<AudioClip>();
    public List<AudioClip> deathClips = new List<AudioClip>();


    [Header("Idle Settings")]
    public bool enableIdle = true;
    public float idleIntervalMin = 5f;
    public float idleIntervalMax = 14f;
    [Range(0f, 1f)] public float idleVolume = 0.55f;
    public float idleCooldownAfterAggro = 2.5f;

    [Header("One-shot Volumes")]
    [Range(0f, 1f)] public float aggroVolume = 0.9f;
    [Range(0f, 1f)] public float attackVolume = 0.85f;
    [Range(0f, 1f)] public float painVolume = 0.8f;
    [Range(0f, 1f)] public float deathVolume = 1.0f;

    [Header("Anti-spam Cooldowns")]
    public float painCooldown = 0.35f;
    public float attackCooldown = 0.25f;

    private float nextIdleTime;
    private float nextPainTime;
    private float nextAttackTime;
    private float idleBlockedUntil;

    void Awake()
    {
        if (source == null) source = GetComponent<AudioSource>();

        // Sensible defaults for 3D zombie audio
        source.playOnAwake = false;
        source.spatialBlend = 1f; // 3D
        source.dopplerLevel = 0f;

        ScheduleNextIdle();
    }

    void Update()
    {
        if (!enableIdle) return;
        if (Time.time < idleBlockedUntil) return;

        if (Time.time >= nextIdleTime && HasClips(idleClips))
        {
            PlayRandom(idleClips, idleVolume);
            ScheduleNextIdle();
        }
    }

    void ScheduleNextIdle()
    {
        nextIdleTime = Time.time + Random.Range(idleIntervalMin, idleIntervalMax);
    }

    bool HasClips(List<AudioClip> clips) => clips != null && clips.Count > 0;

    AudioClip PickRandom(List<AudioClip> clips)
    {
        if (!HasClips(clips)) return null;
        return clips[Random.Range(0, clips.Count)];
    }

    void PlayRandom(List<AudioClip> clips, float volume)
    {
        var clip = PickRandom(clips);
        if (clip == null) return;

        source.pitch = Random.Range(0.95f, 1.05f);
        source.PlayOneShot(clip, volume);
    }

    // --- Public API (call these from other scripts / animation events) ---

    public void PlayAggro()
    {
        if (!HasClips(aggroClips)) return;

        idleBlockedUntil = Time.time + idleCooldownAfterAggro;
        PlayRandom(aggroClips, aggroVolume);
        ScheduleNextIdle();
    }

    public void PlayAttack()
    {
        if (Time.time < nextAttackTime) return;
        nextAttackTime = Time.time + attackCooldown;

        PlayRandom(attackClips, attackVolume);
    }

    public void PlayPain()
    {
        if (Time.time < nextPainTime) return;
        nextPainTime = Time.time + painCooldown;

        PlayRandom(painClips, painVolume);
    }

    public void PlayDeath()
    {
        enableIdle = false; // stop ambient idles after death
        PlayRandom(deathClips, deathVolume);
    }
}
