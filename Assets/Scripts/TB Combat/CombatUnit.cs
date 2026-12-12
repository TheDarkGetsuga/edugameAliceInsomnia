using UnityEngine;

public class CombatUnit : MonoBehaviour
{
    public string unitName;
    public bool isPlayer;
    public Subject unitSubject; // Used if enemy to determine question pool
    public Difficulty unitStrength; // Easy, Normal, Hard enemy

    [Header("Runtime Stats")]
    public int level;
    public float currentHP, maxHP;
    public float currentShield, maxShield;
    public int currentMana, maxMana;

    public void Setup(int souls, PlayerHealth pHealth)
    {
        if (isPlayer)
        {
            level = souls / 2000;
            maxHP = pHealth.MaxHealth;
            currentHP = pHealth.CurrentHealth;
            maxShield = pHealth.MaxShield;
            currentShield = pHealth.CurrentShield;
            maxMana = 5;
            currentMana = 3;
        }
    }

    public void TakeDamage(float damage)
    {
        if (currentShield > 0)
        {
            if (damage <= currentShield) { currentShield -= damage; damage = 0; }
            else { damage -= currentShield; currentShield = 0; }
        }
        currentHP = Mathf.Max(0, currentHP - damage);
    }
}