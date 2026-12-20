using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewPreUpgradeCard", menuName = "Scriptable Objects/Cards/PreUpgradeCard")]
public class PreUpgradeCards : CardBlueprint
{
    [Header("Pre-Upgrade Einstellungen")]
    public int CooldownTurns = 1; // 0 = sofort aktiv, 1 = 1 Runde warten (z.B. Pflügen)

    [Tooltip("Kennung für komplette Produktions-Änderungen (z.B. 'IronVein' für die Mine)")]
    public string FieldModifierTag;

    [Header("Flacher Produktions-Bonus (Stapelbar)")]
    [Tooltip("Wird zusätzlich zum normalen Ertrag generiert (z.B. +1 Wheat für Pflügen/Düngen)")]
    public List<ResourceCost> BonusOutputPerTurn = new List<ResourceCost>();

    [Header("Nachträgliche Anwendung")]
    public bool CanApplyToExistingBuilding = true; // Darf auch gelegt werden, wenn das Feld schon steht
    public bool DeactivateBuildingForTurn = true;  // Pausiert das Gebäude in der Runde des Auflegens
}