using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopCardSlot : MonoBehaviour
{
    [Header("UI Elemente")]
    public Image cardImage;
    public TMP_Text nameText;
    public TMP_Text costText;
    public TMP_Text ownedText;
    public GameObject lockedOverlay; // Wird angezeigt, solange die Karte nicht erforscht ist
    public Button buyButton;

    private CardBlueprint currentCard;

    public void Setup(CardBlueprint card)
    {
        currentCard = card;

        if (cardImage != null) cardImage.sprite = card.TwoDimensionalPicture;
        if (nameText != null) nameText.text = card.CardName;
        if (costText != null) costText.text = $"{card.ShopCost} {card.ShopCurrency}";

        buyButton.onClick.RemoveAllListeners();
        buyButton.onClick.AddListener(OnBuyClicked);

        RefreshUI();
    }

    public void RefreshUI()
    {
        if (currentCard == null || Manager.Instance == null) return;

        bool isUnlocked = Manager.Instance.IsCardUnlocked(currentCard.CardId);
        int ownedCount = Manager.Instance.GetOwnedCardCount(currentCard.CardId);
        bool maxReached = ownedCount >= currentCard.MaxNumberOfCard;
        bool canAfford = Manager.Instance.HasEnoughCardPoints(currentCard.ShopCurrency, currentCard.ShopCost);

        if (lockedOverlay != null)
            lockedOverlay.SetActive(!isUnlocked);

        if (ownedText != null)
            ownedText.text = $"{ownedCount} / {currentCard.MaxNumberOfCard}";

        buyButton.interactable = isUnlocked && !maxReached && canAfford;
    }

    private void OnBuyClicked()
    {
        if (Manager.Instance == null || currentCard == null) return;

        if (Manager.Instance.BuyCard(currentCard.CardId, currentCard.ShopCurrency, currentCard.ShopCost))
        {
            SaveSystem.SaveGame();
            if (CardCreatorManager.Instance != null)
            {
                CardCreatorManager.Instance.RefreshAllUI();
            }
        }
    }
}