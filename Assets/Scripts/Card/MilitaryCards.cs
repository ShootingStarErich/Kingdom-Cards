using System.Collections.Generic;
using UnityEngine;

public enum MilitaryBuildingType
{
    UnitSpawner,   // Kaserne, Bogenschießerei
    SupportTower   // Spähturm, Wachturm
}

[System.Serializable]
public class TrainableUnitOption
{
    public string UnitName;
    public Sprite UnitIcon;                      // Bild zum Anklicken im Gebäude-Menü
    public GameObject UnitPrefab;                // Das eigenständige Einheiten-Prefab auf dem Feld
    public List<ResourceCost> TrainingCosts = new List<ResourceCost>(); // z.B. Weizen, Fleisch, Metall
    public int TurnsToTrain = 1;                 // Ausbildungsdauer in Runden
}

[CreateAssetMenu(fileName = "NewMilitaryCard", menuName = "Scriptable Objects/Cards/MilitaryCard")]
public class MilitaryCards : CardBlueprint
{
    public MilitaryBuildingType BuildingType;

    [Header("Für Einheiten-Gebäude (Kaserne etc.)")]
    public List<TrainableUnitOption> TrainableUnits = new List<TrainableUnitOption>();

    [Header("Für Späh-/Wachtürme")]
    public int WaveDetectionRange = 0;           // z.B. 5 Felder Sichtweite für kommende Wellen
    public float CombatAttackBonusPercent = 0f;  // z.B. 0.10f für +10% ATK im Kampffeld
    public string UnlockedCombatAbilityId;       // z.B. "ArrowRain" (Pfeilhagel im Kampf verfügbar)

    public List<TrainableUnitOption> GetAvailableUnits(UpgradeCards appliedUpgrade = null)
    {
        List<TrainableUnitOption> available = new List<TrainableUnitOption>(TrainableUnits);

        if (appliedUpgrade != null && appliedUpgrade.AdditionalTrainableUnits != null)
        {
            available.AddRange(appliedUpgrade.AdditionalTrainableUnits);
        }

        return available;
    }
}