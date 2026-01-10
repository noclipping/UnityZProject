using System;
using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    public enum Phase { Day, Dusk, Night, Dawn }

    [Header("Night Shadow Handling")]
    public bool disableShadowsAtNight = true;
    public float shadowsOffBelowIntensity = 0.12f;

    [Header("Sun (Directional Light)")]
    public Light sun;

    [Tooltip("Yaw (compass direction) the sun points toward. Keep constant.")]
    public float sunYaw = 20f;

    [Tooltip("Pitch at midday (higher = higher sun).")]
    public float daySunPitch = 55f;

    [Tooltip("Pitch at midnight (lower = below horizon-ish).")]
    public float nightSunPitch = -35f;

    [Header("Durations (seconds)")]
    public float dayDuration = 240f;
    public float nightDuration = 180f;

    [Tooltip("How long dusk/dawn takes.")]
    public float transitionDuration = 20f;

    [Header("Sun Lighting")]
    public float dayIntensity = 1.15f;
    public float nightIntensity = 0.05f;

    public bool tintSunColor = true;
    public Color daySunColor = new Color(1f, 0.98f, 0.92f);
    public Color nightSunColor = new Color(0.55f, 0.65f, 1f);

    [Header("Ambient / Skybox (Built-in RP)")]
    [Tooltip("If true, lerp RenderSettings ambient intensity during transitions.")]
    public bool controlAmbient = true;

    [Tooltip("Ambient intensity at day (Lighting window uses this).")]
    public float dayAmbientIntensity = 1.0f;

    [Tooltip("Ambient intensity at night.")]
    public float nightAmbientIntensity = 0.25f;

    [Tooltip("If true and a skybox material exists, lerp its exposure.")]
    public bool controlSkyboxExposure = true;

    [Tooltip("Skybox exposure property name. Default skybox uses _Exposure.")]
    public string skyboxExposureProperty = "_Exposure";

    public float daySkyboxExposure = 1.2f;
    public float nightSkyboxExposure = 0.25f;

    [Header("Fog (optional)")]
    public bool controlFog = false;
    public Color dayFogColor = new Color(0.75f, 0.85f, 0.95f);
    public Color nightFogColor = new Color(0.05f, 0.05f, 0.08f);
    public float dayFogDensity = 0.003f;
    public float nightFogDensity = 0.01f;

    [Header("State (read-only)")]
    public Phase currentPhase = Phase.Day;
    public bool IsNight => currentPhase == Phase.Night || currentPhase == Phase.Dusk;

    public event Action<bool> OnNightChanged; // true = night rules active

    float phaseTimer;
    Material skyboxMat;

    void Awake()
    {
        if (sun == null)
        {
            // Auto-find a directional light
            var lights = FindObjectsOfType<Light>();
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    sun = l;
                    break;
                }
            }
        }

        skyboxMat = RenderSettings.skybox;
        if (sun == null)
            Debug.LogWarning("[DayNightCycle] No Directional Light assigned/found. Assign your sun.");
    }

    void Start()
    {
        // Start at Day
        ApplyInstant(isDay: true);
        NotifyNightChanged(false);
    }

    void Update()
    {
        if (sun == null) return;

        phaseTimer += Time.deltaTime;

        switch (currentPhase)
        {
            case Phase.Day:
                if (phaseTimer >= dayDuration)
                    BeginDusk();
                break;

            case Phase.Night:
                if (phaseTimer >= nightDuration)
                    BeginDawn();
                break;

            case Phase.Dusk:
                TickTransition(toNight: true);
                break;

            case Phase.Dawn:
                TickTransition(toNight: false);
                break;
        }
    }

    void BeginDusk()
    {
        currentPhase = Phase.Dusk;
        phaseTimer = 0f;
        NotifyNightChanged(true); // dusk counts as "night difficulty begins"
    }

    void BeginDawn()
    {
        currentPhase = Phase.Dawn;
        phaseTimer = 0f;
        NotifyNightChanged(false); // dawn counts as "day difficulty begins"
    }

    void TickTransition(bool toNight)
    {
        float t = transitionDuration <= 0.001f ? 1f : Mathf.Clamp01(phaseTimer / transitionDuration);
        t = Mathf.SmoothStep(0f, 1f, t);

        float fromPitch = toNight ? daySunPitch : nightSunPitch;
        float toPitch = toNight ? nightSunPitch : daySunPitch;

        float fromInt = toNight ? dayIntensity : nightIntensity;
        float toInt = toNight ? nightIntensity : dayIntensity;

        sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(fromPitch, toPitch, t), sunYaw, 0f);
        sun.intensity = Mathf.Lerp(fromInt, toInt, t);

        if (disableShadowsAtNight)
        {
            sun.shadows = (sun.intensity <= shadowsOffBelowIntensity)
                ? LightShadows.None
                : LightShadows.Soft;
        }

        if (tintSunColor)
        {
            Color fromC = toNight ? daySunColor : nightSunColor;
            Color toC = toNight ? nightSunColor : daySunColor;
            sun.color = Color.Lerp(fromC, toC, t);
        }

        if (controlAmbient)
        {
            RenderSettings.ambientIntensity = Mathf.Lerp(
                toNight ? dayAmbientIntensity : nightAmbientIntensity,
                toNight ? nightAmbientIntensity : dayAmbientIntensity,
                t
            );
        }

        if (controlSkyboxExposure && skyboxMat != null && skyboxMat.HasProperty(skyboxExposureProperty))
        {
            float exp = Mathf.Lerp(
                toNight ? daySkyboxExposure : nightSkyboxExposure,
                toNight ? nightSkyboxExposure : daySkyboxExposure,
                t
            );
            skyboxMat.SetFloat(skyboxExposureProperty, exp);
            DynamicGI.UpdateEnvironment(); // helps reflections/ambient update in built-in RP
        }

        if (controlFog)
        {
            RenderSettings.fogColor = Color.Lerp(
                toNight ? dayFogColor : nightFogColor,
                toNight ? nightFogColor : dayFogColor,
                t
            );
            RenderSettings.fogDensity = Mathf.Lerp(
                toNight ? dayFogDensity : nightFogDensity,
                toNight ? nightFogDensity : dayFogDensity,
                t
            );
        }

        if (t >= 1f)
        {
            currentPhase = toNight ? Phase.Night : Phase.Day;
            phaseTimer = 0f;
        }
    }

    void ApplyInstant(bool isDay)
    {
        sun.transform.rotation = Quaternion.Euler(isDay ? daySunPitch : nightSunPitch, sunYaw, 0f);
        sun.intensity = isDay ? dayIntensity : nightIntensity;

        if (tintSunColor)
            sun.color = isDay ? daySunColor : nightSunColor;

        if (controlAmbient)
            RenderSettings.ambientIntensity = isDay ? dayAmbientIntensity : nightAmbientIntensity;

        if (controlSkyboxExposure && skyboxMat != null && skyboxMat.HasProperty(skyboxExposureProperty))
        {
            skyboxMat.SetFloat(skyboxExposureProperty, isDay ? daySkyboxExposure : nightSkyboxExposure);
            DynamicGI.UpdateEnvironment();
        }

        if (controlFog)
        {
            RenderSettings.fogColor = isDay ? dayFogColor : nightFogColor;
            RenderSettings.fogDensity = isDay ? dayFogDensity : nightFogDensity;
        }
        if (disableShadowsAtNight)
        {
            sun.shadows = isDay ? LightShadows.Soft : LightShadows.None;
        }

    }

    void NotifyNightChanged(bool isNight)
    {
        OnNightChanged?.Invoke(isNight);
    }

    [ContextMenu("Force Day")]
    public void ForceDay()
    {
        currentPhase = Phase.Day;
        phaseTimer = 0f;
        ApplyInstant(true);
        NotifyNightChanged(false);
    }

    [ContextMenu("Force Night")]
    public void ForceNight()
    {
        currentPhase = Phase.Night;
        phaseTimer = 0f;
        ApplyInstant(false);
        NotifyNightChanged(true);
    }

    /// <summary>
    /// Gets the current time in the cycle (for save/load).
    /// Returns total elapsed time since cycle start.
    /// </summary>
    public float GetCurrentTime()
    {
        float totalTime = phaseTimer;
        
        // Add time from previous phases
        switch (currentPhase)
        {
            case Phase.Dusk:
                totalTime += dayDuration;
                break;
            case Phase.Night:
                totalTime += dayDuration + transitionDuration;
                break;
            case Phase.Dawn:
                totalTime += dayDuration + transitionDuration + nightDuration;
                break;
        }
        
        return totalTime;
    }

    /// <summary>
    /// Sets the day/night cycle time (for save/load).
    /// </summary>
    public void SetTime(float totalTime, Phase phase)
    {
        currentPhase = phase;
        
        // Calculate phaseTimer based on phase
        switch (phase)
        {
            case Phase.Day:
                phaseTimer = totalTime % dayDuration;
                ApplyInstant(true);
                NotifyNightChanged(false);
                break;
            case Phase.Dusk:
                phaseTimer = (totalTime - dayDuration) % transitionDuration;
                TickTransition(toNight: true);
                NotifyNightChanged(true);
                break;
            case Phase.Night:
                phaseTimer = (totalTime - dayDuration - transitionDuration) % nightDuration;
                ApplyInstant(false);
                NotifyNightChanged(true);
                break;
            case Phase.Dawn:
                phaseTimer = (totalTime - dayDuration - transitionDuration - nightDuration) % transitionDuration;
                TickTransition(toNight: false);
                NotifyNightChanged(false);
                break;
        }
    }
}
