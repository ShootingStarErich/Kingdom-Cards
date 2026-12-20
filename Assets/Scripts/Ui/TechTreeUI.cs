using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TechTreeUI : MonoBehaviour
{
    public static TechTreeUI Instance { get; private set; }

    [Header("Panel & Container")]
    public GameObject techTreePanel;
    public RectTransform treeContentArea;
    public GameObject nodeButtonPrefab;
    public TMP_Text statusHeaderText;

    [Header("Kategorie-Reiter Buttons")]
    public Button economyTabButton;
    public Button militaryTabButton;
    public Button upgradeTabButton;
    public Button preUpgradeTabButton;
    public Button specialTabButton;

    [Header("Layout & Farben")]
    public float horizontalSpacing = 210f;
    public float verticalSpacing = 140f;
    public Color unlockedColor = Color.white;
    public Color lockedColor = new Color(0.55f, 0.55f, 0.55f, 1f);
    public Color researchingColor = new Color(0.45f, 0.85f, 1f, 1f);
    public Color lineUnlockedColor = new Color(0.85f, 0.95f, 0.85f, 0.9f);
    public Color lineLockedColor = new Color(0.4f, 0.4f, 0.4f, 0.6f);

    private enum TechCategory { Economy, Military, Upgrade, PreUpgrade, Special }
    private TechCategory currentCategory = TechCategory.Economy;

    private void Awake()
    {
        Instance = this;
        if (techTreePanel != null) techTreePanel.SetActive(false);

        if (economyTabButton != null) economyTabButton.onClick.AddListener(() => SwitchCategory(TechCategory.Economy));
        if (militaryTabButton != null) militaryTabButton.onClick.AddListener(() => SwitchCategory(TechCategory.Military));
        if (upgradeTabButton != null) upgradeTabButton.onClick.AddListener(() => SwitchCategory(TechCategory.Upgrade));
        if (preUpgradeTabButton != null) preUpgradeTabButton.onClick.AddListener(() => SwitchCategory(TechCategory.PreUpgrade));
        if (specialTabButton != null) specialTabButton.onClick.AddListener(() => SwitchCategory(TechCategory.Special));
    }

    public void OpenPanel()
    {
        if (techTreePanel == null) return;
        techTreePanel.SetActive(true);
        RefreshTree();
    }

    public void ClosePanel()
    {
        if (techTreePanel != null) techTreePanel.SetActive(false);
    }

    private void SwitchCategory(TechCategory category)
    {
        currentCategory = category;
        RefreshTree();
    }

    public void RefreshTree()
    {
        if (treeContentArea == null || nodeButtonPrefab == null || ResearchManager.Instance == null) return;

        foreach (Transform child in treeContentArea)
            Destroy(child.gameObject);

        // Statusanzeige oben aktualisieren
        if (statusHeaderText != null)
        {
            if (ResearchManager.Instance.ActiveCardResearch != null)
            {
                var active = ResearchManager.Instance.ActiveCardResearch;
                statusHeaderText.text = $"Aktive Forschung: {active.targetCard.CardName} (noch {ResearchManager.Instance.RemainingResearchTurns} Runden)";
            }
            else
            {
                statusHeaderText.text = $"Forschungsbaum – {currentCategory} (Klicke eine verfügbare Karte zum Erforschen)";
            }
        }

        // 1. Alle Knoten der gewählten Kategorie sammeln
        List<TechTreeNodeData> categoryNodes = new List<TechTreeNodeData>();
        foreach (var node in ResearchManager.Instance.techTreeNodes)
        {
            if (node != null && node.targetCard != null && MatchesCategory(node.targetCard, currentCategory))
            {
                categoryNodes.Add(node);
            }
        }

        // 2. Tiefe (Zeile von oben nach unten) pro Karte berechnen
        Dictionary<int, List<TechTreeNodeData>> rowsByDepth = new Dictionary<int, List<TechTreeNodeData>>();
        int maxDepth = 0;

        foreach (var node in categoryNodes)
        {
            int depth = GetNodeDepth(node, categoryNodes);
            if (depth > maxDepth) maxDepth = depth;
            if (!rowsByDepth.ContainsKey(depth)) rowsByDepth[depth] = new List<TechTreeNodeData>();
            rowsByDepth[depth].Add(node);
        }

        // 3. Knoten-Buttons platzieren (von oben nach unten)
        Dictionary<CardBlueprint, RectTransform> placedRects = new Dictionary<CardBlueprint, RectTransform>();
        float startY = -75f;

        for (int depth = 0; depth <= maxDepth; depth++)
        {
            if (!rowsByDepth.ContainsKey(depth)) continue;
            List<TechTreeNodeData> rowNodes = rowsByDepth[depth];
            float totalWidth = (rowNodes.Count - 1) * horizontalSpacing;

            for (int i = 0; i < rowNodes.Count; i++)
            {
                TechTreeNodeData nodeData = rowNodes[i];
                GameObject btnObj = Instantiate(nodeButtonPrefab, treeContentArea);
                RectTransform rect = btnObj.GetComponent<RectTransform>();

                rect.anchorMin = new Vector2(0.5f, 1f);
                rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(-totalWidth * 0.5f + i * horizontalSpacing, startY - depth * verticalSpacing);

                placedRects[nodeData.targetCard] = rect;
                ConfigureNodeVisuals(btnObj, nodeData);
            }
        }

        // 4. Verbindungslinien von Voraussetzung (oben) zu Zielkarte (unten) zeichnen
        foreach (var node in categoryNodes)
        {
            if (node.prerequisiteCard != null &&
                placedRects.TryGetValue(node.prerequisiteCard, out RectTransform parentRect) &&
                placedRects.TryGetValue(node.targetCard, out RectTransform childRect))
            {
                bool prereqUnlocked = ResearchManager.Instance.IsCardUnlocked(node.prerequisiteCard);
                CreateConnectionLine(parentRect.anchoredPosition, childRect.anchoredPosition, prereqUnlocked ? lineUnlockedColor : lineLockedColor);
            }
        }
    }

    private void ConfigureNodeVisuals(GameObject btnObj, TechTreeNodeData nodeData)
    {
        bool isUnlocked = ResearchManager.Instance.IsCardUnlocked(nodeData.targetCard);
        bool isResearching = ResearchManager.Instance.ActiveCardResearch == nodeData;
        bool canResearch = ResearchManager.Instance.CanStartCardResearch(nodeData);

        Image bgImage = btnObj.GetComponent<Image>();
        if (bgImage != null)
        {
            if (isResearching) bgImage.color = researchingColor;
            else if (isUnlocked) bgImage.color = unlockedColor;
            else bgImage.color = lockedColor;
        }

        TMP_Text label = btnObj.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            if (isUnlocked)
            {
                label.text = $"{nodeData.targetCard.CardName}\n[Freigeschaltet]";
            }
            else if (isResearching)
            {
                label.text = $"{nodeData.targetCard.CardName}\n(Noch {ResearchManager.Instance.RemainingResearchTurns} Runden)";
            }
            else
            {
                string costStr = FormatCosts(nodeData.costs);
                label.text = $"{nodeData.targetCard.CardName}\n{costStr} | {nodeData.turnsRequired}R";
            }
        }

        Button btn = btnObj.GetComponent<Button>();
        if (btn != null)
        {
            btn.interactable = canResearch;
            TechTreeNodeData capturedNode = nodeData;
            btn.onClick.AddListener(() =>
            {
                if (ResearchManager.Instance.StartCardResearch(capturedNode))
                {
                    RefreshTree();
                }
            });
        }
    }

    private void CreateConnectionLine(Vector2 posA, Vector2 posB, Color color)
    {
        GameObject lineObj = new GameObject("ConnectionLine", typeof(RectTransform), typeof(Image));
        lineObj.transform.SetParent(treeContentArea, false);
        lineObj.transform.SetAsFirstSibling(); // Hinter den Karten-Buttons zeichnen

        Image img = lineObj.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;

        RectTransform rect = lineObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        Vector2 dir = posB - posA;
        float distance = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        rect.anchoredPosition = (posA + posB) * 0.5f;
        rect.sizeDelta = new Vector2(distance, 4f);
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private int GetNodeDepth(TechTreeNodeData node, List<TechTreeNodeData> allInCategory)
    {
        int depth = 0;
        CardBlueprint currentPrereq = node.prerequisiteCard;
        int safety = 0;

        while (currentPrereq != null && safety < 15)
        {
            depth++;
            TechTreeNodeData parentNode = allInCategory.Find(n => n.targetCard == currentPrereq);
            currentPrereq = parentNode != null ? parentNode.prerequisiteCard : null;
            safety++;
        }
        return depth;
    }

    private bool MatchesCategory(CardBlueprint card, TechCategory category)
    {
        return category switch
        {
            TechCategory.Economy => card is EconomyCards,
            TechCategory.Military => card is MilitaryCards,
            TechCategory.Upgrade => card is UpgradeCards,
            TechCategory.PreUpgrade => card is PreUpgradeCards,
            TechCategory.Special => card is SpecialCards,
            _ => false
        };
    }

    private string FormatCosts(List<ResourceCostEntry> costs)
    {
        if (costs == null || costs.Count == 0) return "Kostenlos";
        List<string> parts = new List<string>();
        foreach (var c in costs) parts.Add($"{c.amount} {c.resource}");
        return string.Join(", ", parts);
    }
}