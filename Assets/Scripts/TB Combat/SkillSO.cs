using UnityEngine;

[CreateAssetMenu(fileName = "New Skill", menuName = "Combat/Skill")]
public class SkillSO : ScriptableObject
{
    public string skillID;
    public string skillName;
    public string description;
    public int manaCost = 1;
    public float damageMultiplier = 1.5f;
    public GameObject hitEffectPrefab; // Visual effect to spawn on enemy
}