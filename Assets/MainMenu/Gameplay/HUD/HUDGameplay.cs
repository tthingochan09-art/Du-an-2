
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HUDGameplay : MonoBehaviour
{
    [Header("Health UI")]
    public Slider healthBar;
    public TMP_Text healthValue;

    [Header("Ammo UI")]
    public TMP_Text ammoValue;

    [Header("Crosshair")]
    public GameObject crosshair;

    [Header("Demo Values")]
    [Min(1)] public int maxHealth = 100;
    [Min(1)] public int maxMagazineAmmo = 30;
    [Min(0)] public int startingReserveAmmo = 120;

    private int currentHealth;
    private int currentAmmo;
    private int reserveAmmo;

    void Start()
    {
        ResetHUD();
    }

    public void ResetHUD()
    {
        currentHealth = maxHealth;
        currentAmmo = maxMagazineAmmo;
        reserveAmmo = startingReserveAmmo;

        UpdateHUD();
    }

    public void SetHealth(int health)
    {
        currentHealth = Mathf.Clamp(
            health, 0, maxHealth
        );

        UpdateHealth();
    }

    public void TakeDamage(int damage)
    {
        if (damage <= 0) return;

        SetHealth(currentHealth - damage);
    }

    public void Heal(int amount)
    {
        if (amount <= 0) return;

        SetHealth(currentHealth + amount);
    }

    public void SetAmmo(int magazine, int reserve)
    {
        currentAmmo = Mathf.Clamp(
            magazine, 0, maxMagazineAmmo
        );

        reserveAmmo = Mathf.Max(0, reserve);

        UpdateAmmo();
    }

    public void Shoot()
    {
        if (currentAmmo <= 0) return;

        currentAmmo--;
        UpdateAmmo();
    }

    public void Reload()
    {
        int missing = maxMagazineAmmo - currentAmmo;

        int amount = Mathf.Min(
            missing, reserveAmmo
        );

        currentAmmo += amount;
        reserveAmmo -= amount;

        UpdateAmmo();
    }

    public void ShowCrosshair(bool show)
    {
        if (crosshair != null)
            crosshair.SetActive(show);
    }

    void UpdateHUD()
    {
        UpdateHealth();
        UpdateAmmo();
    }

    void UpdateHealth()
    {
        if (healthBar != null)
        {
            healthBar.minValue = 0;
            healthBar.maxValue = maxHealth;
            healthBar.SetValueWithoutNotify(
                currentHealth
            );

            Image fill = healthBar.fillRect != null
                ? healthBar.fillRect.GetComponent<Image>()
                : null;

            if (fill != null)
            {
                fill.color = currentHealth <= maxHealth * 0.3f
                    ? new Color32(242, 184, 75, 255)
                    : new Color32(215, 99, 99, 255);
            }
        }

        if (healthValue != null)
        {
            healthValue.text =
                currentHealth + " / " + maxHealth;
        }
    }

    void UpdateAmmo()
    {
        if (ammoValue != null)
        {
            ammoValue.text =
                currentAmmo + " / " + reserveAmmo;
        }
    }

    // ===== TEST TRONG INSPECTOR =====

    [ContextMenu("TEST - Take 20 Damage")]
    public void TestDamage()
    {
        TakeDamage(20);
    }

    [ContextMenu("TEST - Heal 20")]
    public void TestHeal()
    {
        Heal(20);
    }

    [ContextMenu("TEST - Shoot")]
    public void TestShoot()
    {
        Shoot();
    }

    [ContextMenu("TEST - Reload")]
    public void TestReload()
    {
        Reload();
    }

    [ContextMenu("TEST - Reset HUD")]
    public void TestReset()
    {
        ResetHUD();
    }
}
