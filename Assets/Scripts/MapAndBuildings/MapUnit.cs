using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class CombatSkill
{
    public string skillName = "Schwertschlag";
    public int damage = 15;
    public int healAmount = 0;
    public int range = 1;          // Reichweite im Kampf-Gitter (1 = Nahkampf, 3 = Fernkampf)
    public bool hitsAllEnemies = false;
}

public class MapUnit : MonoBehaviour
{
    [Header("Einheiten-Daten")]
    public string unitName = "Miliz";
    public Sprite unitIcon;
    public bool isEnemy = false;
    public int maxHealth = 50;
    public int currentHealth = 50;
    public int baseAttack = 10;

    [Header("Fähigkeiten im Taktik-Kampf")]
    public List<CombatSkill> skills = new List<CombatSkill>();

    [HideInInspector] public HexTile currentTile;
    [HideInInspector] public bool hasMovedThisTurn = false;

    private void Awake()
    {
        currentHealth = maxHealth;

        // Standard-Skill anlegen, falls im Inspector noch keiner eingetragen wurde
        if (skills.Count == 0)
        {
            skills.Add(new CombatSkill { skillName = "Angriff", damage = baseAttack, range = 1 });
        }
    }

    public void ResetTurn()
    {
        hasMovedThisTurn = false;
    }
}