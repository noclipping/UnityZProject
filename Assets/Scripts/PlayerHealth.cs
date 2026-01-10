using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Optional TMP support without requiring you to use TMP.
// If you don't have TMP installed, delete these two lines and the TMP fields below.
#if TMP_PRESENT
using TMPro;
#endif

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("UI (Health Slider)")]
    public Slider healthSlider;           // assign HealthBar slider here
    public Image healthFillImage;         // assign Fill image here

    [Header("Health Bar Colors (High -> Mid -> Low)")]
    public Color fullColor = new Color(0.2f, 1f, 0.2f, 1f);   // green
    public Color midColor = new Color(1f, 0.9f, 0.2f, 1f);   // yellow
    public Color lowColor = new Color(1f, 0.2f, 0.2f, 1f);   // red
    [Range(0f, 1f)] public float midPoint = 0.5f;

    [Header("UI (Health Text)")]
    [Tooltip("Assign a legacy UI Text OR a TMP text (either works).")]
    public Text healthText; // legacy UI Text

#if TMP_PRESENT
    public TextMeshProUGUI healthTextTMP; // TMP text (optional)
#endif

    [Tooltip("Example: \"HP: {0}/{1}\" or \"{0}/{1}\"")]
    public string healthFormat = "HP: {0}/{1}";

    [Header("Damage Flash (Full Screen)")]
    public Image damageFlashImage; // full-screen red overlay
    public Color flashColor = new Color(1f, 0f, 0f, 1f);
    [Range(0f, 1f)] public float maxFlashAlpha = 0.22f;
    public float flashInTime = 0.05f;
    public float flashOutTime = 0.18f;

    [Header("Directional Damage (Optional)")]
    [Tooltip("Assign an Image with a soft gradient/wedge sprite. Stretch full-screen. Color will be set automatically.")]
    public Image directionalHitImage; // gradient overlay (stronger from one side)
    [Range(0f, 1f)] public float directionalMaxAlpha = 0.28f;
    public float directionalInTime = 0.04f;
    public float directionalOutTime = 0.22f;

    [Header("Low Health Vignette / Heartbeat (Optional)")]
    [Tooltip("Assign a full-screen vignette image (dark edges).")]
    public Image lowHealthVignetteImage;
    [Range(0f, 1f)] public float vignetteMaxAlpha = 0.45f;
    [Tooltip("Start pulsing when health % is <= this (0..1).")]
    [Range(0f, 1f)] public float vignetteStartAtHealthPct = 0.35f;
    [Tooltip("Heartbeat speed at very low health.")]
    public float heartbeatMaxBpm = 120f;
    [Tooltip("Heartbeat speed near threshold.")]
    public float heartbeatMinBpm = 72f;

    [Header("Screen Shake (Optional)")]
    public Transform cameraRoot; // assign PlayerCamera transform
    public float shakeDuration = 0.10f;
    public float shakeStrength = 0.07f;

    [Header("Hit Stop (Optional)")]
    public bool enableHitStop = true;
    public float hitStopDuration = 0.04f;
    [Range(0f, 1f)] public float hitStopTimeScale = 0.0f;

    [Header("Invincibility")]
    public float invincibleTime = 0.35f;

    private bool invincible;

    private Coroutine flashRoutine;
    private Coroutine directionalRoutine;
    private Coroutine shakeRoutine;
    private Coroutine hitStopRoutine;
    private Coroutine vignetteRoutine;

    private Vector3 camDefaultLocalPos;

    void Awake()
    {
        currentHealth = maxHealth;
        UpdateHealthUI(force: true);

        if (damageFlashImage != null)
        {
            var c = flashColor; c.a = 0f;
            damageFlashImage.color = c;
            damageFlashImage.enabled = true;
        }

        if (directionalHitImage != null)
        {
            var c = flashColor; c.a = 0f;
            directionalHitImage.color = c;
            directionalHitImage.enabled = true;
        }

        if (lowHealthVignetteImage != null)
        {
            var c = lowHealthVignetteImage.color; c.a = 0f;
            lowHealthVignetteImage.color = c;
            lowHealthVignetteImage.enabled = true;

            vignetteRoutine = StartCoroutine(LowHealthHeartbeatVignette());
        }

        if (cameraRoot != null)
            camDefaultLocalPos = cameraRoot.localPosition;
    }

    // Backwards compatible call (no direction)
    public void TakeDamage(int amount)
    {
        TakeDamage(amount, null);
    }

    // Direction-aware damage call (attacker world position)
    public void TakeDamage(int amount, Vector3? attackerWorldPos)
    {
        if (invincible) return;
        if (amount <= 0) return;

        currentHealth -= amount;
        if (currentHealth < 0) currentHealth = 0;

        UpdateHealthUI();

        // Full-screen flash
        if (damageFlashImage != null)
        {
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashImage(damageFlashImage, maxFlashAlpha, flashInTime, flashOutTime, flashColor));
        }

        // Directional overlay
        if (directionalHitImage != null && attackerWorldPos.HasValue)
        {
            ApplyDirectionalRotation(attackerWorldPos.Value);

            if (directionalRoutine != null) StopCoroutine(directionalRoutine);
            directionalRoutine = StartCoroutine(FlashImage(directionalHitImage, directionalMaxAlpha, directionalInTime, directionalOutTime, flashColor));
        }

        // Screen shake
        if (cameraRoot != null)
        {
            if (shakeRoutine != null) StopCoroutine(shakeRoutine);
            shakeRoutine = StartCoroutine(ScreenShake());
        }

        // Hit stop (uses realtime)
        if (enableHitStop)
        {
            if (hitStopRoutine != null) StopCoroutine(hitStopRoutine);
            hitStopRoutine = StartCoroutine(HitStop());
        }

        // i-frames
        StartCoroutine(InvincibleWindow());

        if (currentHealth <= 0)
            Die();
    }

    public void Heal(int amount)
    {
        if (amount <= 0) return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        UpdateHealthUI();
    }

    float Normalized => (maxHealth <= 0) ? 0f : Mathf.Clamp01((float)currentHealth / maxHealth);

    public void UpdateHealthUI(bool force = false)
    {
        // Text
        string s = string.Format(healthFormat, currentHealth, maxHealth);

        if (healthText != null)
            healthText.text = s;

#if TMP_PRESENT
        if (healthTextTMP != null)
            healthTextTMP.text = s;
#endif

        // Slider value
        if (healthSlider != null)
        {
            float t = Normalized;

            // support 0..1 slider or 0..maxHealth slider
            if (Mathf.Approximately(healthSlider.maxValue, 1f) && Mathf.Approximately(healthSlider.minValue, 0f))
                healthSlider.value = t;
            else
            {
                // if someone left it at 0..1 but wants raw, still fine
                healthSlider.value = currentHealth;
            }
        }

        // Slider fill color (green -> yellow -> red)
        if (healthFillImage != null)
        {
            float t = Normalized;

            Color c;
            if (t >= midPoint)
            {
                float tt = Mathf.InverseLerp(midPoint, 1f, t);
                c = Color.Lerp(midColor, fullColor, tt);
            }
            else
            {
                float tt = Mathf.InverseLerp(0f, midPoint, t);
                c = Color.Lerp(lowColor, midColor, tt);
            }

            healthFillImage.color = c;
        }
    }

    IEnumerator FlashImage(Image img, float peakAlpha, float inTime, float outTime, Color baseColor)
    {
        if (img == null) yield break;

        Color c = baseColor;
        c.a = 0f;
        img.color = c;

        inTime = Mathf.Max(0.0001f, inTime);
        outTime = Mathf.Max(0.0001f, outTime);

        // Fade in
        float t = 0f;
        while (t < inTime)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0f, peakAlpha, t / inTime);
            img.color = c;
            yield return null;
        }

        // Fade out
        t = 0f;
        while (t < outTime)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(peakAlpha, 0f, t / outTime);
            img.color = c;
            yield return null;
        }

        c.a = 0f;
        img.color = c;
    }

    void ApplyDirectionalRotation(Vector3 attackerPos)
    {
        if (cameraRoot == null || directionalHitImage == null) return;

        Vector3 toAttacker = (attackerPos - cameraRoot.position);
        toAttacker.y = 0f;
        if (toAttacker.sqrMagnitude < 0.0001f) return;

        Vector3 camForward = cameraRoot.forward; camForward.y = 0f; camForward.Normalize();
        Vector3 camRight = cameraRoot.right; camRight.y = 0f; camRight.Normalize();

        float x = Vector3.Dot(camRight, toAttacker.normalized);   // -1 left, +1 right
        float z = Vector3.Dot(camForward, toAttacker.normalized); // -1 behind, +1 front

        float angle = Mathf.Atan2(x, z) * Mathf.Rad2Deg;
        directionalHitImage.rectTransform.localEulerAngles = new Vector3(0f, 0f, -angle);
    }

    IEnumerator LowHealthHeartbeatVignette()
    {
        if (lowHealthVignetteImage == null) yield break;

        while (true)
        {
            float hpPct = Normalized;

            if (hpPct > vignetteStartAtHealthPct)
            {
                Color c = lowHealthVignetteImage.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * 2f);
                lowHealthVignetteImage.color = c;
                yield return null;
                continue;
            }

            float t = Mathf.InverseLerp(vignetteStartAtHealthPct, 0.05f, hpPct);
            float bpm = Mathf.Lerp(heartbeatMinBpm, heartbeatMaxBpm, t);
            float pulseSpeed = bpm / 60f;

            float baseAlpha = Mathf.Lerp(0.15f, vignetteMaxAlpha, t);
            float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI * pulseSpeed)), 4f);

            Color col = lowHealthVignetteImage.color;
            col.a = Mathf.Clamp01(baseAlpha + pulse * (baseAlpha * 0.65f));
            lowHealthVignetteImage.color = col;

            yield return null;
        }
    }

    IEnumerator ScreenShake()
    {
        if (cameraRoot == null) yield break;

        float t = 0f;
        Vector3 startPos = camDefaultLocalPos;

        while (t < shakeDuration)
        {
            t += Time.deltaTime;
            float damper = 1f - (t / Mathf.Max(0.0001f, shakeDuration));

            Vector3 offset = Random.insideUnitSphere * (shakeStrength * damper);
            offset.z = 0f;
            cameraRoot.localPosition = startPos + offset;

            yield return null;
        }

        cameraRoot.localPosition = startPos;
    }

    IEnumerator HitStop()
    {
        float prev = Time.timeScale;
        Time.timeScale = hitStopTimeScale;

        yield return new WaitForSecondsRealtime(hitStopDuration);

        Time.timeScale = prev;
    }

    IEnumerator InvincibleWindow()
    {
        invincible = true;
        yield return new WaitForSeconds(invincibleTime);
        invincible = false;
    }

    // Cache death screen reference to avoid expensive FindObjectOfType call
    private DeathScreenController cachedDeathScreen;

    void Start()
    {
        // Cache death screen reference early to avoid expensive lookup on death
        cachedDeathScreen = FindObjectOfType<DeathScreenController>();
    }

    void Die()
    {
        Debug.Log("Player died");

        // Show death screen and disable player input (use cached reference)
        if (cachedDeathScreen != null)
        {
            cachedDeathScreen.ShowDeathScreen();
        }
        else
        {
            // Fallback: try to find it if cache failed
            cachedDeathScreen = FindObjectOfType<DeathScreenController>();
            if (cachedDeathScreen != null)
                cachedDeathScreen.ShowDeathScreen();
            else
                Debug.LogWarning("PlayerHealth: DeathScreenController not found in scene!");
        }
    }
}
