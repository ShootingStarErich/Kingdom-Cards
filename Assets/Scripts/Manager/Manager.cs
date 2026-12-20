using UnityEngine;
using System;
using System.Collections.Generic;

// ==========================================
// Safe structures for Json & Inspector
// ==========================================

[System.Serializable]
public struct CardPointSaveData
{
    public CardPoints pointType;
    public int amount;

    public CardPointSaveData(CardPoints type, int amount)
    {
        this.pointType = type;
        this.amount = amount;
    }
}

[System.Serializable]
public struct OwnedCardSaveData
{
    public string cardId;
    public int count;

    public OwnedCardSaveData(string cardId, int count)
    {
        this.cardId = cardId;
        this.count = count;
    }
}

[System.Serializable]
public class PlayerSaveData
{
    public List<CardPointSaveData> cardPoints = new List<CardPointSaveData>();
    public List<string> unlockedCardIds = new List<string>();
    public List<OwnedCardSaveData> ownedCards = new List<OwnedCardSaveData>();
}

[System.Serializable]
public struct StarterCardEntry
{
    public CardBlueprint card;
    [Min(1)]
    public int amount;
}

// ==========================================
// MANAGER
// ==========================================

public class Manager : MonoBehaviour
{
    [Header("Alle im Spiel verfügbaren Karten-Assets")]
    public List<CardBlueprint> AllCardsDatabase = new List<CardBlueprint>();

    [Header("Starterdeck (Wird bei neuem Spiel vergeben)")]
    public List<StarterCardEntry> StarterDeckSetup = new List<StarterCardEntry>();

    public static Manager Instance { get; private set; }

    // Data to Save
    public Dictionary<CardPoints, int> MyCardPoints = new Dictionary<CardPoints, int>();
    public HashSet<string> UnlockedCards = new HashSet<string>(); // Freigeschaltete CardIDs
    public Dictionary<string, int> OwnedCards = new Dictionary<string, int>(); // Key: CardID, Value: Anzahl

    // Data that runs ingame
    public List<CardBlueprint> Deck = new List<CardBlueprint>();
    public Dictionary<Ressources, int> MyResources = new Dictionary<Ressources, int>();

 
    public event Action OnResourcesChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeResources();
        InitializeCardPoints();
    }

    // ==========================================
    // Init, Reset & StarterDeck
    // ==========================================

    public void InitializeResources()
    {
        MyResources.Clear();
        foreach (Ressources resource in Enum.GetValues(typeof(Ressources)))
        {
            MyResources[resource] = 0;
        }
    }

    // Starting Resources
    public void SetStartingResources()
    {
        InitializeResources();
        SetResource(Ressources.Labor, 3);
        SetResource(Ressources.Wheat, 3);
        SetResource(Ressources.Wood, 3);
    }

    // Init for CardPoints
    public void InitializeCardPoints()
    {
        MyCardPoints.Clear();
        foreach (CardPoints cardPoint in Enum.GetValues(typeof(CardPoints)))
        {
            MyCardPoints[cardPoint] = 0;
        }
    }

    /// <summary>
    /// Schaltet alle Starterkarten frei, fügt sie dem Besitz hinzu und baut das Start-Deck.
    /// </summary>
    public void GiveStarterDeck()
    {
        Deck.Clear();

        foreach (StarterCardEntry entry in StarterDeckSetup)
        {
            if (entry.card == null || entry.amount <= 0) continue;

            UnlockCard(entry.card.CardId);
            OwnedCards[entry.card.CardId] = GetOwnedCardCount(entry.card.CardId) + entry.amount;

            for (int i = 0; i < entry.amount; i++)
            {
                AddCardToDeck(entry.card);
            }
        }
    }

    public CardBlueprint GetCardById(string cardId)
    {
        return AllCardsDatabase.Find(c => c != null && c.CardId == cardId);
    }

    // ==========================================
    // Save and Load API for SaveSystem
    // ==========================================

    public PlayerSaveData CreateSaveData()
    {
        PlayerSaveData data = new PlayerSaveData();

        foreach (var entry in MyCardPoints)
        {
            data.cardPoints.Add(new CardPointSaveData(entry.Key, entry.Value));
        }

        foreach (string id in UnlockedCards)
        {
            data.unlockedCardIds.Add(id);
        }

        foreach (var entry in OwnedCards)
        {
            data.ownedCards.Add(new OwnedCardSaveData(entry.Key, entry.Value));
        }

        return data;
    }

    public void LoadSaveData(PlayerSaveData data)
    {
        InitializeCardPoints();
        UnlockedCards.Clear();
        OwnedCards.Clear();
        Deck.Clear();

        if (data == null) return;

        foreach (var entry in data.cardPoints)
        {
            SetCardPoints(entry.pointType, entry.amount);
        }

        foreach (string id in data.unlockedCardIds)
        {
            UnlockedCards.Add(id);
        }

        foreach (var entry in data.ownedCards)
        {
            if (entry.count > 0)
            {
                OwnedCards[entry.cardId] = entry.count;

                CardBlueprint card = GetCardById(entry.cardId);
                if (card != null)
                {
                    for (int i = 0; i < entry.count; i++)
                    {
                        AddCardToDeck(card);
                    }
                }
            }
        }
    }

    // ==========================================
    // Unlocking, Buying Cards and Deckbuild
    // ==========================================

    public bool UnlockCard(string cardId)
    {
        if (string.IsNullOrEmpty(cardId)) return false;
        return UnlockedCards.Add(cardId);
    }

    public bool IsCardUnlocked(string cardId)
    {
        return UnlockedCards.Contains(cardId);
    }

    public int GetOwnedCardCount(string cardId)
    {
        return OwnedCards.TryGetValue(cardId, out int count) ? count : 0;
    }

    public bool BuyCard(string cardId, CardPoints currencyType, int cost)
    {
        if (!IsCardUnlocked(cardId)) return false;
        if (!SpendCardPoints(currencyType, cost)) return false;

        OwnedCards[cardId] = GetOwnedCardCount(cardId) + 1;
        return true;
    }

    public int GetDeckCount()
    {
        return Deck.Count;
    }

    public bool AddCardToDeck(CardBlueprint card)
    {
        if (card == null) return false;

        int inDeckCount = Deck.FindAll(c => c.CardId == card.CardId).Count;
        if (inDeckCount >= GetOwnedCardCount(card.CardId)) return false;

        Deck.Add(card);
        return true;
    }

    public bool RemoveCardFromDeck(CardBlueprint card)
    {
        if (card == null) return false;
        return Deck.Remove(card);
    }

    // ==========================================
    // Card Points Functions
    // ==========================================

    public int GetCardPoints(CardPoints type)
    {
        return MyCardPoints.TryGetValue(type, out int amount) ? amount : 0;
    }

    public void SetCardPoints(CardPoints type, int amount)
    {
        MyCardPoints[type] = Mathf.Max(0, amount);
    }

    public void AddCardPoints(CardPoints type, int amount)
    {
        if (amount <= 0) return;
        SetCardPoints(type, GetCardPoints(type) + amount);
    }

    public bool HasEnoughCardPoints(CardPoints type, int amount)
    {
        return GetCardPoints(type) >= amount;
    }

    public bool SpendCardPoints(CardPoints type, int amount)
    {
        if (amount <= 0) return true;
        if (!HasEnoughCardPoints(type, amount)) return false;

        SetCardPoints(type, GetCardPoints(type) - amount);
        return true;
    }

    // ==========================================
    // Ingame Resource Functions (Wood, Stone...)
    // ==========================================

    public int GetResource(Ressources type)
    {
        return MyResources.TryGetValue(type, out int amount) ? amount : 0;
    }

    public void SetResource(Ressources type, int amount)
    {
        MyResources[type] = Mathf.Max(0, amount);
        OnResourcesChanged?.Invoke();
    }

    public void AddResource(Ressources type, int amount)
    {
        if (amount <= 0) return;
        SetResource(type, GetResource(type) + amount);
    }

    public bool HasEnoughResource(Ressources type, int amount)
    {
        return GetResource(type) >= amount;
    }

    public bool SpendResource(Ressources type, int amount)
    {
        if (amount <= 0) return true;
        if (!HasEnoughResource(type, amount)) return false;

        SetResource(type, GetResource(type) - amount);
        return true;
    }
}