using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ResourceCostEntry
{
    public Ressources resource;
    public int amount = 1;
}

[System.Serializable]
public class EnergyRecipe
{
    public string buttonLabel = "Grüne Energie herstellen";
    public CardPoints rewardPointType;
    public int rewardAmount = 1;
    public int turnsRequired = 1;
    public List<ResourceCostEntry> costs = new List<ResourceCostEntry>();
}

[System.Serializable]
public class TechTreeNodeData
{
    public CardBlueprint targetCard;
    [Tooltip("Leer lassen für Start-Karten ganz oben; sonst z. B. Weizenfeld für Mühle eintragen")]
    public CardBlueprint prerequisiteCard;
    public int turnsRequired = 10;
    public List<ResourceCostEntry> costs = new List<ResourceCostEntry>();
}

public class ResearchManager : MonoBehaviour
{
    public static ResearchManager Instance { get; private set; }

    [Header("Energie-Rezepte (Kartenpunkte herstellen)")]
    public List<EnergyRecipe> energyRecipes = new List<EnergyRecipe>();

    [Header("Forschungsbaum (Karten dauerhaft freischalten)")]
    public List<TechTreeNodeData> techTreeNodes = new List<TechTreeNodeData>();

    // Aktive Prozesse (jeweils max. 1 gleichzeitig)
    public EnergyRecipe ActiveEnergyRecipe { get; private set; }
    public int RemainingEnergyTurns { get; private set; }

    public TechTreeNodeData ActiveCardResearch { get; private set; }
    public int RemainingResearchTurns { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    // ==========================================
    // 1. ENERGIE / KARTENPUNKTE HERSTELLEN
    // ==========================================

    public bool CanStartEnergy(EnergyRecipe recipe)
    {
        if (recipe == null || ActiveEnergyRecipe != null || Manager.Instance == null)
            return false;

        foreach (var cost in recipe.costs)
        {
            if (!Manager.Instance.HasEnoughResource(cost.resource, cost.amount))
                return false;
        }
        return true;
    }

    public bool StartEnergyGeneration(EnergyRecipe recipe)
    {
        if (!CanStartEnergy(recipe)) return false;

        foreach (var cost in recipe.costs)
        {
            Manager.Instance.SpendResource(cost.resource, cost.amount);
        }

        ActiveEnergyRecipe = recipe;
        RemainingEnergyTurns = Mathf.Max(1, recipe.turnsRequired);
        return true;
    }

    // ==========================================
    // 2. KARTEN-FORSCHUNG (TECH TREE)
    // ==========================================

    public bool IsCardUnlocked(CardBlueprint card)
    {
        if (card == null || Manager.Instance == null) return false;
        return Manager.Instance.IsCardUnlocked(card.CardId);
    }

    public bool HasPrerequisiteMet(TechTreeNodeData node)
    {
        if (node == null) return false;
        if (node.prerequisiteCard == null) return true;
        return IsCardUnlocked(node.prerequisiteCard);
    }

    public bool CanStartCardResearch(TechTreeNodeData node)
    {
        if (node == null || node.targetCard == null || Manager.Instance == null) return false;
        if (ActiveCardResearch != null) return false;
        if (IsCardUnlocked(node.targetCard)) return false;
        if (!HasPrerequisiteMet(node)) return false;

        foreach (var cost in node.costs)
        {
            if (!Manager.Instance.HasEnoughResource(cost.resource, cost.amount))
                return false;
        }
        return true;
    }

    public bool StartCardResearch(TechTreeNodeData node)
    {
        if (!CanStartCardResearch(node)) return false;

        foreach (var cost in node.costs)
        {
            Manager.Instance.SpendResource(cost.resource, cost.amount);
        }

        ActiveCardResearch = node;
        RemainingResearchTurns = Mathf.Max(1, node.turnsRequired);
        return true;
    }

    // ==========================================
    // 3. RUNDENENDE VERARBEITEN
    // ==========================================

    public void OnTurnOver()
    {
        // Energie-Fortschritt prüfen
        if (ActiveEnergyRecipe != null)
        {
            RemainingEnergyTurns--;
            if (RemainingEnergyTurns <= 0)
            {
                if (Manager.Instance != null)
                {
                    Manager.Instance.AddCardPoints(ActiveEnergyRecipe.rewardPointType, ActiveEnergyRecipe.rewardAmount);
                    SaveSystem.SaveGame();
                }
                Debug.Log($"Energie fertiggestellt: +{ActiveEnergyRecipe.rewardAmount} {ActiveEnergyRecipe.rewardPointType}");
                ActiveEnergyRecipe = null;
            }
        }

        // Karten-Forschung prüfen
        if (ActiveCardResearch != null)
        {
            RemainingResearchTurns--;
            if (RemainingResearchTurns <= 0)
            {
                if (Manager.Instance != null && ActiveCardResearch.targetCard != null)
                {
                    // Dauerhaft für den CardCreator freischalten und speichern
                    Manager.Instance.UnlockCard(ActiveCardResearch.targetCard.CardId);
                    SaveSystem.SaveGame();
                    Debug.Log($"Forschung abgeschlossen! {ActiveCardResearch.targetCard.CardName} ist jetzt im CardCreator kaufbar.");
                }
                ActiveCardResearch = null;
            }
        }

        if (TechTreeUI.Instance != null && TechTreeUI.Instance.techTreePanel != null && TechTreeUI.Instance.techTreePanel.activeSelf)
        {
            TechTreeUI.Instance.RefreshTree();
        }
    }
}