using UnityEngine;
using UnityEngine.UI;

public class PlayerHunger : MonoBehaviour
{
    [Header("Hunger")]
    public float maxHunger = 100f;
    public float hunger = 100f;
    public float drainPerSecond = 0.75f;

    [Header("Starvation Damage")]
    public bool starvationEnabled = true;
    public int starvationDamage = 2;            // damage per tick when hunger is 0
    public float starvationTickRate = 1.0f;     // seconds between damage ticks
    private float nextStarveTime;

    [Header("UI")]
    public Slider hungerSlider;
    public Image hungerFillImage;          // assign Fill image here
    public Image vignetteImage;            // optional fullscreen overlay image

    [Header("Color (High -> Mid -> Low)")]
    public Color fullColor = new Color(0.2f, 1f, 0.2f, 1f);   // green
    public Color midColor = new Color(1f, 0.9f, 0.2f, 1f);   // yellow
    public Color lowColor = new Color(1f, 0.2f, 0.2f, 1f);   // red
    [Range(0f, 1f)] public float midPoint = 0.5f;            // where it becomes �yellow-ish�

    [Header("Vignette")]
    [Range(0f, 1f)] public float vignetteMaxAlpha = 0.55f;
    [Range(0f, 1f)] public float vignetteStartAt = 0.35f;    // vignette begins when hunger <= 35%
    public float vignetteLerpSpeed = 8f;

    private PlayerHealth playerHealth;

    void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
    }

    void Start()
    {
        hunger = Mathf.Clamp(hunger, 0f, maxHunger);
        nextStarveTime = Time.time + starvationTickRate;
        UpdateUI(force: true);
    }

    void Update()
    {
        Drain(Time.deltaTime * drainPerSecond);

        // Starvation damage when hunger is empty
        if (starvationEnabled && hunger <= 0f && playerHealth != null)
        {
            if (Time.time >= nextStarveTime)
            {
                nextStarveTime = Time.time + starvationTickRate;
                playerHealth.TakeDamage(starvationDamage);
            }
        }
    }

    public void Drain(float amount)
    {
        if (amount <= 0f) return;
        hunger = Mathf.Max(0f, hunger - amount);
        UpdateUI();
    }

    public void AddHunger(float amount)
    {
        if (amount <= 0f) return;
        hunger = Mathf.Min(maxHunger, hunger + amount);

        // give a small grace period after eating so you don't instantly tick damage again
        nextStarveTime = Time.time + starvationTickRate;

        UpdateUI();
    }

    public void RestoreHunger(float amount)
    {
        if (Normalized >= 0.999f) return;
        AddHunger(amount);
    }

    float Normalized => (maxHunger <= 0f) ? 0f : Mathf.Clamp01(hunger / maxHunger);

    public void UpdateUI(bool force = false)
    {
        float t = Normalized;

        // Slider
        if (hungerSlider != null)
        {
            // Works if slider min=0 max=1 OR min=0 max=100; we�ll set value accordingly:
            if (Mathf.Approximately(hungerSlider.maxValue, 1f) && Mathf.Approximately(hungerSlider.minValue, 0f))
                hungerSlider.value = t;
            else
                hungerSlider.value = hunger;
        }

        // Fill color gradient (green -> yellow -> red)
        if (hungerFillImage != null)
        {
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
            hungerFillImage.color = c;
        }

        // Vignette alpha (starts at vignetteStartAt and ramps to 0 hunger)
        if (vignetteImage != null)
        {
            float targetAlpha = 0f;

            if (t <= vignetteStartAt)
            {
                float tt = Mathf.InverseLerp(vignetteStartAt, 0f, t);
                targetAlpha = Mathf.Lerp(0f, vignetteMaxAlpha, tt);
            }

            Color vc = vignetteImage.color;
            float newA = force ? targetAlpha : Mathf.Lerp(vc.a, targetAlpha, Time.deltaTime * vignetteLerpSpeed);
            vignetteImage.color = new Color(vc.r, vc.g, vc.b, newA);
        }
    }
}
