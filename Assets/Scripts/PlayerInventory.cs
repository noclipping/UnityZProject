using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerInventory : MonoBehaviour
{
    [Header("Counts")]
    public int foodCount = 0;
    public int bandageCount = 0;

    [Header("Hotkeys")]
    public KeyCode useFoodKey = KeyCode.F;
    public KeyCode useBandageKey = KeyCode.H;

    [Header("Effects (MVP)")]
    public float foodHungerRestore = 25f;     // later when hunger exists
    public int bandageHealAmount = 25;

    [Header("UI (Optional)")]
    public Text foodText;
    public Text bandageText;

    [Header("Ammo")]
    public int pistolAmmo = 0;

    private PlayerHealth playerHealth;

    void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        UpdateUI();
    }

    void Update()
    {
        if (Input.GetKeyDown(useFoodKey))
            UseFood();

        if (Input.GetKeyDown(useBandageKey))
            UseBandage();
    }

    public void AddFood(int amount)
    {
        foodCount += Mathf.Max(0, amount);
        UpdateUI();
    }

    public void AddBandage(int amount)
    {
        bandageCount += Mathf.Max(0, amount);
        UpdateUI();
    }

    void UseFood()
    {
        if (foodCount <= 0) return;

        foodCount--;

        // Restore hunger
        var hunger = GetComponent<PlayerHunger>();
        if (hunger != null)
            hunger.RestoreHunger(foodHungerRestore);

        Debug.Log("Ate food.");
        UpdateUI();
    }

    void UseBandage()
    {
        if (bandageCount <= 0) return;

        bandageCount--;

        if (playerHealth != null)
            playerHealth.Heal(bandageHealAmount);

        UpdateUI();
    }

    public void UpdateUI()
    {
        if (foodText != null) foodText.text = $"Food: {foodCount}";
        if (bandageText != null) bandageText.text = $"Bandage: {bandageCount}";
    }

    public void AddPistolAmmo(int amount)
    {
        pistolAmmo += Mathf.Max(0, amount);
    }

}
