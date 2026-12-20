using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct ConditionalProduction
{
    public string RequiredFieldModifierTag;
    public List<ResourceCost> AlternativeOutput;
}

[CreateAssetMenu(fileName = "NewEconomyCard", menuName = "Scriptable Objects/Cards/EconomyCard")]
public class EconomyCards : CardBlueprint
{
    [Header("Spezial-Rolle")]
    public bool IsMainBuilding = false;

    [Header("Verbrauch & Produktion")]
    [Min(1)]
    public int ProduceEveryXTurns = 1;
    public List<ResourceCost> InputPerTurn = new List<ResourceCost>();
    public List<ResourceCost> OutputPerTurn = new List<ResourceCost>();

    [Header("Sonderproduktion durch Pre-Upgrade")]
    public List<ConditionalProduction> PreUpgradeOverrides = new List<ConditionalProduction>();

    public void Produce(bool isActive, List<PreUpgradeCards> readyPreUpgrades, UpgradeCards appliedUpgrade = null)
    {
        if (!isActive || Manager.Instance == null) return;

        // 1. Input bestimmen & prüfen
        List<ResourceCost> currentInput = (appliedUpgrade != null && appliedUpgrade.OverrideEconomyProduction)
            ? appliedUpgrade.NewInputPerTurn
            : InputPerTurn;

        foreach (ResourceCost input in currentInput)
        {
            if (!Manager.Instance.HasEnoughResource(input.resourceType, input.amount))
                return;
        }

        foreach (ResourceCost input in currentInput)
        {
            Manager.Instance.SpendResource(input.resourceType, input.amount);
        }

        // 2. Basis-Output bestimmen (Upgrade-Override > PreUpgrade-Tag-Override > Standard)
        List<ResourceCost> finalOutput = new List<ResourceCost>(OutputPerTurn);

        if (appliedUpgrade != null && appliedUpgrade.OverrideEconomyProduction)
        {
            finalOutput = new List<ResourceCost>(appliedUpgrade.NewOutputPerTurn);
        }
        else if (readyPreUpgrades != null)
        {
            foreach (PreUpgradeCards pre in readyPreUpgrades)
            {
                if (string.IsNullOrEmpty(pre.FieldModifierTag)) continue;

                foreach (var cond in PreUpgradeOverrides)
                {
                    if (cond.RequiredFieldModifierTag == pre.FieldModifierTag)
                    {
                        finalOutput = new List<ResourceCost>(cond.AlternativeOutput);
                        break;
                    }
                }
            }
        }

        // 3. Alle gestapelten Pre-Upgrade-Boni (+1 Wheat von Pflügen, +1 Wheat von Düngen) addieren
        if (readyPreUpgrades != null)
        {
            foreach (PreUpgradeCards pre in readyPreUpgrades)
            {
                if (pre.BonusOutputPerTurn != null)
                {
                    finalOutput.AddRange(pre.BonusOutputPerTurn);
                }
            }
        }

        // 4. Multiplikator anwenden & Ressourcen gutschreiben
        float multiplier = (appliedUpgrade != null) ? appliedUpgrade.ProductionMultiplier : 1f;

        foreach (ResourceCost output in finalOutput)
        {
            int finalAmount = Mathf.RoundToInt(output.amount * multiplier);
            Manager.Instance.AddResource(output.resourceType, finalAmount);
        }
    }
}