using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct ResourceCost
{
    public Ressources resourceType;
    public int amount;
}

public abstract class CardBlueprint : ScriptableObject
{
    [Header("Basis-Infos")]
    public string CardId;
    public string CardName;
    [TextArea(2, 4)]
    public string Description;

    [Header("Shop & Deck")]
    public CardPoints ShopCurrency;
    public int ShopCost;
    public int MaxNumberOfCard = 3;

    [Header("Gebäude-Werte & Baukosten")]
    public int BuildingMaxHealth = 100; // Jedes Gebäude kann zerstört werden
    public List<ResourceCost> BuildCosts = new List<ResourceCost>();

    [Header("Bau-Voraussetzung (Optional)")]
    public bool RequiresPreUpgrade = false;
    public string RequiredPreUpgradeCardId; // z.B. "card_eisensucher" (leer = jedes PreUpgrade erlaubt)

    [Header("Optik")]
    public Sprite TwoDimensionalPicture;
    public GameObject ThreeDimensionalForm;

    public bool CanAfford()
    {
        if (Manager.Instance == null) return false;
        foreach (ResourceCost cost in BuildCosts)
        {
            if (!Manager.Instance.HasEnoughResource(cost.resourceType, cost.amount))
                return false;
        }
        return true;
    }

    public bool PayCost()
    {
        if (!CanAfford()) return false;
        foreach (ResourceCost cost in BuildCosts)
        {
            Manager.Instance.SpendResource(cost.resourceType, cost.amount);
        }
        return true;
    }
}