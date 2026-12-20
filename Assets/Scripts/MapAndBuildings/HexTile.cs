using System.Collections.Generic;
using UnityEngine;

public class HexTile : MonoBehaviour
{
    [Header("Belegung auf diesem Sechseck")]
    public PlacedBuilding currentBuilding;
    public List<AppliedPreUpgradeState> waitingPreUpgrades = new List<AppliedPreUpgradeState>();

    [Header("Nachbarn (werden automatisch erkannt)")]
    public List<HexTile> neighbors = new List<HexTile>();

    public bool IsOccupied => currentBuilding != null || waitingPreUpgrades.Count > 0;

    /// <summary>
    /// Findet automatisch alle direkt angrenzenden Sechsecke im Umkreis.
    /// </summary>
    public void FindNeighbors(float searchRadius)
    {
        neighbors.Clear();
        Collider[] hits = Physics.OverlapSphere(transform.position, searchRadius);

        foreach (Collider hit in hits)
        {
            HexTile otherTile = hit.GetComponent<HexTile>();
            if (otherTile != null && otherTile != this && !neighbors.Contains(otherTile))
            {
                neighbors.Add(otherTile);
            }
        }
    }

    /// <summary>
    /// Prüft, ob mindestens ein direktes Nachbarfeld bereits bebaut ist.
    /// </summary>
    public bool HasOccupiedNeighbor()
    {
        foreach (HexTile neighbor in neighbors)
        {
            if (neighbor != null && neighbor.IsOccupied)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Prüft alle Regeln, ob eine bestimmte Karte hier gelegt werden darf.
    /// </summary>
    public bool CanPlaceCard(CardBlueprint card)
    {
        if (card == null || !card.CanAfford()) return false;

        // Fall 1: UpgradeCard -> darf nur auf das passende bestehende Gebäude gelegt werden
        if (card is UpgradeCards upgCard)
        {
            return currentBuilding != null
                && currentBuilding.appliedUpgrade == null
                && currentBuilding.blueprint.CardId == upgCard.TargetBuildingCardId;
        }

        // Fall 2: PreUpgradeCard -> darf auf bestehendes Gebäude (z.B. Pflügen) ODER auf anliegendes freies Feld
        if (card is PreUpgradeCards preCard)
        {
            if (currentBuilding != null)
            {
                return preCard.CanApplyToExistingBuilding
                    && !currentBuilding.preUpgrades.Exists(p => p.card.CardId == preCard.CardId);
            }

            return HasOccupiedNeighbor()
                && !waitingPreUpgrades.Exists(p => p.card.CardId == preCard.CardId);
        }

        // Fall 3: Normales Gebäude (Economy / Military / Special)
        if (currentBuilding != null) return false; // Schon bebaut
        if (!HasOccupiedNeighbor()) return false;  // Muss an ein bestehendes Gebäude angrenzen!

        // Prüfen, ob ein PreUpgrade als Fundament nötig ist (z.B. Mine)
        if (card.RequiresPreUpgrade)
        {
            if (waitingPreUpgrades.Count == 0) return false;

            // Mindestens ein liegendes PreUpgrade muss fertig (Cooldown == 0) sein
            bool hasReadyPre = waitingPreUpgrades.Exists(p =>
                p.IsReady && (string.IsNullOrEmpty(card.RequiredPreUpgradeCardId) || p.card.CardId == card.RequiredPreUpgradeCardId));

            return hasReadyPre;
        }

        return true;
    }
}