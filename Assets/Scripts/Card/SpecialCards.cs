using UnityEngine;

public enum SpecialBuildingFunction
{
    ResearchLab, // Öffnet Forschungs-UI zum dauerhaften Freischalten neuer Karten und CardPointsGeneration
    Merchant     // Öffnet Händler-UI für Gold-Artefakte (wechselndes Angebot pro Zug)
}

[CreateAssetMenu(fileName = "NewSpecialCard", menuName = "Scriptable Objects/Cards/SpecialCard")]
public class SpecialCards : CardBlueprint
{
    [Header("Spezialgebäude-Typ")]
    public SpecialBuildingFunction BuildingFunction;

    [Header("Händler-Einstellungen")]
    public int MerchantOfferSlots = 3; // Wie viele Artefakte gleichzeitig angeboten werden
    public bool RefreshOffersEveryTurn = true;
}