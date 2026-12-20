using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class AppliedPreUpgradeState
{
    public PreUpgradeCards card;
    public int remainingCooldown;

    public AppliedPreUpgradeState(PreUpgradeCards card)
    {
        this.card = card;
        this.remainingCooldown = card != null ? card.CooldownTurns : 0;
    }

    public bool IsReady => remainingCooldown <= 0;
}

public class PlacedBuilding : MonoBehaviour
{
    public CardBlueprint blueprint;
    public HexTile occupiedTile;
    public UpgradeCards appliedUpgrade;
    public List<AppliedPreUpgradeState> preUpgrades = new List<AppliedPreUpgradeState>();

    public bool isActive = true;            // Manuell vom Spieler umschaltbar (z.B. Schlachterei)
    public bool isMainBuilding = false;
    private bool pausedForThisTurn = false; // Automatisch true, wenn in diesem Zug gepflügt/gedüngt wurde

    public int maxHealth = 100;
    public int currentHealth = 100;
    private int turnCounter = 0;

    public void Initialize(CardBlueprint data, List<AppliedPreUpgradeState> existingPreUpgrades = null, bool mainBuildingOverride = false)
    {
        blueprint = data;
        maxHealth = data != null && data.BuildingMaxHealth > 0 ? data.BuildingMaxHealth : 100;
        currentHealth = maxHealth;
        turnCounter = 0;

        isMainBuilding = mainBuildingOverride || (data is EconomyCards eco && eco.IsMainBuilding);

        if (existingPreUpgrades != null)
        {
            preUpgrades = existingPreUpgrades;
        }
    }

    /// <summary>
    /// Fügt eine PreUpgrade-Karte (z.B. Pflügen oder Düngen) hinzu – auch nachträglich!
    /// </summary>
    public bool AddPreUpgrade(PreUpgradeCards preCard)
    {
        if (preCard == null) return false;

        if (preUpgrades.Exists(p => p.card.CardId == preCard.CardId))
        {
            Debug.Log($"{preCard.CardName} liegt bereits auf diesem Feld!");
            return false;
        }

        preUpgrades.Add(new AppliedPreUpgradeState(preCard));

        if (preCard.DeactivateBuildingForTurn)
        {
            pausedForThisTurn = true;
        }

        return true;
    }

    public void ToggleActive()
    {
        isActive = !isActive;
    }

    public void OnTurnOver()
    {
        // 1. Erst Produktion ausführen, falls aktiv und nicht in dieser Runde durch Umbau pausiert
        if (blueprint is EconomyCards ecoCard && isActive && !pausedForThisTurn)
        {
            turnCounter++;
            if (turnCounter >= ecoCard.ProduceEveryXTurns)
            {
                turnCounter = 0;
                ecoCard.Produce(true, GetReadyPreUpgrades(), appliedUpgrade);
            }
        }

        // 2. Cooldowns aller liegenden Pre-Upgrades um 1 Runde reduzieren
        foreach (var pre in preUpgrades)
        {
            if (pre.remainingCooldown > 0)
            {
                pre.remainingCooldown--;
            }
        }

        // 3. Runden-Pause durch nachträgliches Pflügen/Düngen für die nächste Runde wieder aufheben
        pausedForThisTurn = false;
    }

    private List<PreUpgradeCards> GetReadyPreUpgrades()
    {
        List<PreUpgradeCards> ready = new List<PreUpgradeCards>();
        foreach (var pre in preUpgrades)
        {
            if (pre.IsReady)
            {
                ready.Add(pre.card);
            }
        }
        return ready;
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        if (currentHealth <= 0)
        {
            DestroyBuilding();
        }
    }

    private void DestroyBuilding()
    {
        if (occupiedTile != null)
        {
            occupiedTile.currentBuilding = null;
        }

        if (isMainBuilding && GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }

        Destroy(gameObject);
    }
}