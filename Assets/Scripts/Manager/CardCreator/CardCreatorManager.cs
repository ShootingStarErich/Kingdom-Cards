using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class CardCreatorManager : MonoBehaviour
{
    public static CardCreatorManager Instance { get; private set; }

    [Header("UI Screens")]
    public GameObject BaseDeckCreatorScreen;
    public GameObject DeckWorkerScreen;
    public GameObject BaseStandardBuyScreen;
    public GameObject BaseMilitaryBuyScreen;
    public GameObject BaseSpecialBuyScreen;
    public GameObject BasePreUpgradeScreen;
    public GameObject BaseUpgradeScreen;

    [Header("Shop UI Setup")]
    public ShopCardSlot shopSlotPrefab;
    public Transform standardShopContainer;
    public Transform militaryShopContainer;
    public Transform specialShopContainer;
    public Transform preUpgradeContainer;
    public Transform upgradeShopContainer;

    [Header("Deck-Builder UI Setup (DeckWorkerScreen)")]
    public DeckCardSlot deckSlotPrefab;
    public Transform deckCardsContainer;     // Das Content-Objekt der ScrollView im DeckWorkerScreen
    public List<TMP_Text> deckCountTexts;    // Ziehe hier die "0"-Texte aus beiden Screens hinein!

    [Header("CardPoints Anzeige (Optional)")]
    public TMP_Text cardPointsOverviewText;

    private List<ShopCardSlot> spawnedShopSlots = new List<ShopCardSlot>();

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        PopulateAllShops();
        RefreshAllUI();
    }

    public void PopulateAllShops()
    {
        if (Manager.Instance == null || shopSlotPrefab == null) return;

        spawnedShopSlots.Clear();
        ClearContainer(standardShopContainer);
        ClearContainer(militaryShopContainer);
        ClearContainer(specialShopContainer);
        ClearContainer(preUpgradeContainer);
        ClearContainer(upgradeShopContainer);

        foreach (CardBlueprint card in Manager.Instance.AllCardsDatabase)
        {
            if (card == null) continue;

            Transform targetContainer = null;

            if (card is EconomyCards) targetContainer = standardShopContainer;
            else if (card is MilitaryCards) targetContainer = militaryShopContainer;
            else if (card is SpecialCards) targetContainer = specialShopContainer;
            else if (card is PreUpgradeCards) targetContainer = preUpgradeContainer;
            else if (card is UpgradeCards) targetContainer = upgradeShopContainer;

            if (targetContainer != null)
            {
                ShopCardSlot slot = Instantiate(shopSlotPrefab, targetContainer);
                slot.Setup(card);
                spawnedShopSlots.Add(slot);
            }
        }
    }

    public void RefreshDeckBuilder()
    {
        if (Manager.Instance == null) return;

        if (deckSlotPrefab != null && deckCardsContainer != null)
        {
            ClearContainer(deckCardsContainer);

            foreach (var entry in Manager.Instance.OwnedCards)
            {
                if (entry.Value <= 0) continue;

                CardBlueprint card = Manager.Instance.GetCardById(entry.Key);
                if (card == null) continue;

                DeckCardSlot slot = Instantiate(deckSlotPrefab, deckCardsContainer);
                slot.Setup(card);
            }
        }

        // Alle "Deck 0"-Texte mit der echten Anzahl (z.B. "8") aktualisieren
        int count = Manager.Instance.GetDeckCount();
        foreach (TMP_Text txt in deckCountTexts)
        {
            if (txt != null) txt.text = count.ToString();
        }
    }

    public void RefreshCardPointsUI()
    {
        if (Manager.Instance == null || cardPointsOverviewText == null) return;

        string text = "";
        foreach (var entry in Manager.Instance.MyCardPoints)
        {
            text += $"{entry.Key}: {entry.Value}   ";
        }
        cardPointsOverviewText.text = text.TrimEnd();
    }

    public void RefreshAllUI()
    {
        foreach (ShopCardSlot slot in spawnedShopSlots)
        {
            if (slot != null) slot.RefreshUI();
        }
        RefreshDeckBuilder();
        RefreshCardPointsUI();
    }

    private void ClearContainer(Transform container)
    {
        if (container == null) return;
        foreach (Transform child in container)
        {
            Destroy(child.gameObject);
        }
    }

    // ==========================================
    // SCREEN-NAVIGATION
    // ==========================================

    public void OpenScreen(GameObject screenToOpen)
    {
        if (BaseDeckCreatorScreen != null) BaseDeckCreatorScreen.SetActive(false);
        if (DeckWorkerScreen != null) DeckWorkerScreen.SetActive(false);
        if (BaseStandardBuyScreen != null) BaseStandardBuyScreen.SetActive(false);
        if (BaseMilitaryBuyScreen != null) BaseMilitaryBuyScreen.SetActive(false);
        if (BaseSpecialBuyScreen != null) BaseSpecialBuyScreen.SetActive(false);
        if (BasePreUpgradeScreen != null) BasePreUpgradeScreen.SetActive(false);
        if (BaseUpgradeScreen != null) BaseUpgradeScreen.SetActive(false);

        if (screenToOpen != null)
        {
            screenToOpen.SetActive(true);
            RefreshAllUI();
        }
    }

    public void DeactivateActivateBaseDeckCreatorScreen()
    {
        if (BaseDeckCreatorScreen != null)
            BaseDeckCreatorScreen.SetActive(!BaseDeckCreatorScreen.activeSelf);
    }

    public void DeactivateActivateDeckWorkerScreen()
    {
        if (DeckWorkerScreen != null)
            DeckWorkerScreen.SetActive(!DeckWorkerScreen.activeSelf);
        RefreshDeckBuilder();
    }

    public void DeacivateActivateBaseStandardBuyScreen()
    {
        if (BaseStandardBuyScreen != null)
            BaseStandardBuyScreen.SetActive(!BaseStandardBuyScreen.activeSelf);
    }

    public void DeactivateActivateBaseMilitaryBuyScreen()
    {
        if (BaseMilitaryBuyScreen != null)
            BaseMilitaryBuyScreen.SetActive(!BaseMilitaryBuyScreen.activeSelf);
    }

    public void DeactivateActivateBaseSpecialBuyScreen()
    {
        if (BaseSpecialBuyScreen != null)
            BaseSpecialBuyScreen.SetActive(!BaseSpecialBuyScreen.activeSelf);
    }

    public void DeactivateActivateBasePreUpgradeScreen()
    {
        if (BasePreUpgradeScreen != null)
            BasePreUpgradeScreen.SetActive(!BasePreUpgradeScreen.activeSelf);
    }

    public void DeactivateActivateBaseUpgradeScreen()
    {
        if (BaseUpgradeScreen != null)
            BaseUpgradeScreen.SetActive(!BaseUpgradeScreen.activeSelf);
    }

    public void LoadTitleScreen()
    {
        SceneManager.LoadScene("TitleScreen");
    }

    public void LoadGame()
    {
        if (Manager.Instance != null)
        {
            Manager.Instance.SetStartingResources();
        }
        SceneManager.LoadScene("Game");
    }
}