using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class DeckCardSlot : MonoBehaviour, IPointerClickHandler
{
    [Header("UI Elemente")]
    public Image cardImage;
    public TMP_Text nameText;
    public TMP_Text countText; // Zeigt z.B. "2 / 2" (Im Deck / Im Besitz)

    private CardBlueprint currentCard;

    public void Setup(CardBlueprint card)
    {
        currentCard = card;

        if (cardImage != null) cardImage.sprite = card.TwoDimensionalPicture;
        if (nameText != null) nameText.text = card.CardName;

        RefreshUI();
    }

    public void RefreshUI()
    {
        if (currentCard == null || Manager.Instance == null) return;

        int owned = Manager.Instance.GetOwnedCardCount(currentCard.CardId);
        int inDeck = Manager.Instance.Deck.FindAll(c => c.CardId == currentCard.CardId).Count;

        if (countText != null)
        {
            countText.text = $"{inDeck} / {owned}";
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (Manager.Instance == null || currentCard == null) return;

        bool changed = false;

        // Linksklick: Karte ins Deck legen (falls noch freie Kopien im Lager sind)
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            changed = Manager.Instance.AddCardToDeck(currentCard);
        }
        // Rechtsklick: Karte aus dem Deck entfernen
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            changed = Manager.Instance.RemoveCardFromDeck(currentCard);
        }

        if (changed && CardCreatorManager.Instance != null)
        {
            CardCreatorManager.Instance.RefreshDeckBuilder();
        }
    }
}