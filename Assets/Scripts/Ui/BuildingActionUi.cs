using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BuildingActionUI : MonoBehaviour
{
    public static BuildingActionUI Instance { get; private set; }

    [Header("UI Elemente")]
    public GameObject actionPanel;
    public TMP_Text titleText;
    public TMP_Text infoText;
    public Button actionButton;
    public TMP_Text actionButtonText;
    public Button toggleActiveButton;

    [Header("Forschungslabor Dynamische Buttons")]
    public Transform extraButtonsContainer; // Optionales Layout-Objekt im ActionPanel für Energie-Buttons
    public GameObject extraButtonPrefab;    // Einfacher UI-Button mit TMP_Text

    [Header("Einheiten-Ausbildung (Kaserne)")]
    public MapUnit allyUnitPrefab;
    public Ressources trainCostResource = Ressources.Wheat;
    public int trainCostAmount = 2;

    private PlacedBuilding selectedBuilding;
    private List<GameObject> spawnedExtraButtons = new List<GameObject>();

    private void Awake()
    {
        Instance = this;
        if (actionPanel != null) actionPanel.SetActive(false);
    }

    public void OpenForBuilding(PlacedBuilding building)
    {
        if (building == null || actionPanel == null) return;

        selectedBuilding = building;
        actionPanel.SetActive(true);
        ClearExtraButtons();

        if (titleText != null)
            titleText.text = $"{building.blueprint.CardName} ({building.currentHealth}/{building.maxHealth} HP)";

        actionButton.gameObject.SetActive(false);
        actionButton.onClick.RemoveAllListeners();

        // Fall 1: Kaserne -> Einheit ausbilden
        if (building.blueprint is MilitaryCards milCard && milCard.BuildingType != MilitaryBuildingType.SupportTower)
        {
            actionButton.gameObject.SetActive(true);
            if (infoText != null) infoText.text = "Bilde eine Einheit auf einem freien Nachbarfeld aus.";
            if (actionButtonText != null) actionButtonText.text = $"Einheit ausbilden ({trainCostAmount} {trainCostResource})";
            actionButton.onClick.AddListener(TrainUnit);
        }
        // Fall 2: Forschungslabor -> Forschungsbaum öffnen + Energie (Grün, Blau, ...) herstellen
        else if (building.blueprint is SpecialCards)
        {
            SetupResearchLabUI();
        }
        else
        {
            if (infoText != null)
                infoText.text = building.isActive ? "Status: Aktiv (produziert Ressourcen)" : "Status: Pausiert";
        }

        if (toggleActiveButton != null)
        {
            toggleActiveButton.gameObject.SetActive(!building.isMainBuilding);
            toggleActiveButton.onClick.RemoveAllListeners();
            toggleActiveButton.onClick.AddListener(() =>
            {
                selectedBuilding.isActive = !selectedBuilding.isActive;
                OpenForBuilding(selectedBuilding);
            });
        }
    }

    private void SetupResearchLabUI()
    {
        // Hauptbutton öffnet den Forschungsbaum (TechTreeUI)
        actionButton.gameObject.SetActive(true);
        if (actionButtonText != null) actionButtonText.text = "Forschungsbaum öffnen";
        actionButton.onClick.AddListener(() =>
        {
            ClosePanel();
            if (TechTreeUI.Instance != null) TechTreeUI.Instance.OpenPanel();
        });

        var rm = ResearchManager.Instance;
        if (rm == null) return;

        if (infoText != null)
        {
            infoText.text = rm.ActiveEnergyRecipe != null
                ? $"Energie in Arbeit: +{rm.ActiveEnergyRecipe.rewardAmount} {rm.ActiveEnergyRecipe.rewardPointType} (noch {rm.RemainingEnergyTurns} Runden)"
                : "Wähle eine Energie-Herstellung oder öffne den Forschungsbaum:";
        }

        // Für jedes konfigurierte Energie-Rezept (Grün, Blau, ...) einen Button erzeugen
        if (extraButtonsContainer != null && extraButtonPrefab != null)
        {
            foreach (EnergyRecipe recipe in rm.energyRecipes)
            {
                GameObject btnObj = Instantiate(extraButtonPrefab, extraButtonsContainer);
                spawnedExtraButtons.Add(btnObj);

                TMP_Text txt = btnObj.GetComponentInChildren<TMP_Text>();
                if (txt != null)
                {
                    List<string> costParts = new List<string>();
                    foreach (var c in recipe.costs) costParts.Add($"{c.amount} {c.resource}");
                    txt.text = $"{recipe.buttonLabel}\n({string.Join(", ", costParts)} | {recipe.turnsRequired}R)";
                }

                Button btn = btnObj.GetComponent<Button>();
                if (btn != null)
                {
                    btn.interactable = rm.CanStartEnergy(recipe);
                    EnergyRecipe captured = recipe;
                    btn.onClick.AddListener(() =>
                    {
                        if (rm.StartEnergyGeneration(captured))
                        {
                            OpenForBuilding(selectedBuilding);
                        }
                    });
                }
            }
        }
    }

    private void ClearExtraButtons()
    {
        foreach (GameObject obj in spawnedExtraButtons)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedExtraButtons.Clear();
    }

    public void ClosePanel()
    {
        ClearExtraButtons();
        selectedBuilding = null;
        if (actionPanel != null) actionPanel.SetActive(false);
    }

    private void TrainUnit()
    {
        if (selectedBuilding == null || selectedBuilding.occupiedTile == null || allyUnitPrefab == null) return;
        if (Manager.Instance == null || !Manager.Instance.HasEnoughResource(trainCostResource, trainCostAmount)) return;

        HexTile spawnTile = selectedBuilding.occupiedTile.neighbors.Find(n =>
            n != null && !n.IsOccupied && (GameManager.Instance == null || !GameManager.Instance.IsTileOccupiedByUnit(n)));

        if (spawnTile == null)
        {
            if (infoText != null) infoText.text = "Kein freies Nachbarfeld neben der Kaserne!";
            return;
        }

        Manager.Instance.SpendResource(trainCostResource, trainCostAmount);

        float heightOffset = GameManager.Instance != null ? GameManager.Instance.unitHeightOffset : 0.5f;
        MapUnit unit = Instantiate(allyUnitPrefab, spawnTile.transform.position + Vector3.up * heightOffset, Quaternion.identity);
        unit.isEnemy = false;
        unit.currentTile = spawnTile;

        if (GameManager.Instance != null)
            GameManager.Instance.RegisterUnit(unit);

        if (infoText != null) infoText.text = $"{unit.unitName} wurde ausgebildet!";
    }
}