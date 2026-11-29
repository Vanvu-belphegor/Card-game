using System;
using System.Collections.Generic;
using UnityEngine;

// Lưu / đọc bộ bài người chơi đã xây (PlayerPrefs, dạng JSON danh sách TÊN lá bài).
// Trận đấu gọi ResolveDeck: có bộ bài đã lưu và hợp lệ thì dùng, không thì dùng bộ bài mặc định của Hero.
public static class DeckStorage
{
    private const string Key = "Deck.Cards";

    [Serializable]
    private class SavedDeck
    {
        public List<string> cards = new();
    }

    public static bool HasSavedDeck => PlayerPrefs.HasKey(Key);

    public static void Save(IEnumerable<CardData> deck)
    {
        SavedDeck data = new();
        foreach (CardData c in deck)
            if (c != null) data.cards.Add(c.name);
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    // Trả về bộ bài đã lưu (bỏ qua lá không còn tồn tại). Không có / hỏng => null.
    public static List<CardData> LoadSaved(DeckCollection collection)
    {
        if (collection == null || !PlayerPrefs.HasKey(Key)) return null;

        SavedDeck data;
        try { data = JsonUtility.FromJson<SavedDeck>(PlayerPrefs.GetString(Key)); }
        catch (Exception) { return null; }
        if (data == null || data.cards == null) return null;

        List<CardData> result = new();
        foreach (string cardName in data.cards)
        {
            CardData card = collection.Find(cardName);
            if (card != null) result.Add(card);
        }
        return result;
    }

    // Dùng trong MatchSetupSystem: bộ bài thật sự đem vào trận.
    public static List<CardData> ResolveDeck(List<CardData> defaultDeck)
    {
        DeckCollection collection = DeckCollection.Active;
        List<CardData> saved = LoadSaved(collection);
        if (saved != null && collection != null && saved.Count >= collection.MinDeckSize)
            return saved;

        if (saved != null)
            Debug.LogWarning("[DeckStorage] Bộ bài đã lưu không hợp lệ (quá ít lá). Dùng bộ bài mặc định của Hero.");
        return defaultDeck;
    }
}
