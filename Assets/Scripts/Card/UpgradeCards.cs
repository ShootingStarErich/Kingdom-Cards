using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewUpgradeCard", menuName = "Scriptable Objects/Cards/UpgradeCard")]
public class UpgradeCards : CardBlueprint
{
    [Header("Ziel-Gebäude")]
    [Tooltip("CardId des Basis-Gebäudes, auf das dieses Upgrade gelegt werden darf")]
    public string TargetBuildingCardId;

    [Header("Allgemeine Verbesserungen")]
    public int BonusBuildingHealth = 0;
    public GameObject Upgraded3DModel; // Optional: Ersetzt das bisherige 3D-Modell

    [Header("1. Economy-Anpassungen")]
    public float ProductionMultiplier = 1f; // z.B. 2.0f für doppelte Menge (1.0f = unverändert)

    [Tooltip("Aktivieren, wenn das Gebäude nach dem Upgrade andere Ressourcen verbraucht/produziert")]
    public bool OverrideEconomyProduction = false;
    public List<ResourceCost> NewInputPerTurn = new List<ResourceCost>();
    public List<ResourceCost> NewOutputPerTurn = new List<ResourceCost>();

    [Header("2. Militär-Anpassungen (Einheiten-Gebäude)")]
    [Tooltip("Neue Einheiten, die nach dem Upgrade in diesem Gebäude ausgebildet werden können")]
    public List<TrainableUnitOption> AdditionalTrainableUnits = new List<TrainableUnitOption>();

    [Header("3. Militär-Anpassungen (Wach-/Spähtürme)")]
    public int BonusWaveDetectionRange = 0;
    public float BonusCombatAttackPercent = 0f;
    public string UnlockedCombatAbilityId; // z.B. "ArrowRain" (leer = keine neue Fähigkeit)
}