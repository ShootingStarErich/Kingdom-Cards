using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HandCardUI : MonoBehaviour
{
    [Header("UI Elemente")]
    public Image cardImage;
    public TMP_Text nameText;
    public TMP_Text costText;
    public GameObject selectedHighlight; // Optional: Rahmen, wenn die Karte ausgewählt ist
    public Button selectButton;

    public CardBlueprint CardData { get; private set; }

    public void Setup(CardBlueprint card)
    {
        CardData = card;

        if (cardImage != null) cardImage.sprite = card.TwoDimensionalPicture;
        if (nameText != null) nameText.text = card.CardName;

        if (costText != null)
        {
            string costs = "";
            foreach (var c in card.BuildCosts)
            {
                costs += $"{c.amount} {c.resourceType} ";
            }
            costText.text = string.IsNullOrWhiteSpace(costs) ? "Kostenlos" : costs.Trim();
        }

        selectButton.onClick.RemoveAllListeners();
        selectButton.onClick.AddListener(() =>
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SelectHandCard(this);
            }
        });

        SetSelected(false);
    }

    public void SetSelected(bool isSelected)
    {
        if (selectedHighlight != null)
        {
            selectedHighlight.SetActive(isSelected);
        }
    }
}