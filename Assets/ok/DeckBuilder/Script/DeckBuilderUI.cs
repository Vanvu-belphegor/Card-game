using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Điều khiển Scene DeckBuilder: duyệt bộ sưu tập (lưới 8 lá/trang, lọc Mana + Loại, phím A/D lật trang),
// thêm/bớt lá vào bộ bài, lưu bằng DeckStorage để trận đấu (MatchSetupSystem) dùng.
// Thường không cần tự gắn: Tools > Deck Builder > Tạo Scene DeckBuilder dựng sẵn và nối mọi thứ.
public class DeckBuilderUI : MonoBehaviour
{
    // Giá trị tương ứng từng nút lọc. Builder dùng chung mảng này để thứ tự nút luôn khớp.
    public const int ManaOverflow = 5;                                   // nút "5+" = từ 5 Mana trở lên
    public static readonly int[] ManaFilterValues = { -1, 0, 1, 2, 3, 4, ManaOverflow };   // -1 = Tất cả
    public static readonly int[] TypeFilterValues = { -1, 1, 2, 3, 0 };                    // -1 = Tất cả; còn lại = (int)CardType

    private static readonly Color NormalButton = new(0.14f, 0.16f, 0.24f, 0.95f);
    private static readonly Color SelectedButton = new(0.30f, 0.42f, 0.78f, 1f);
    private static readonly Color InfoColor = new(1f, 1f, 1f, 0.75f);
    private static readonly Color GoodColor = new(0.55f, 0.90f, 0.55f, 1f);
    private static readonly Color WarnColor = new(1f, 0.62f, 0.45f, 1f);

    [Header("Dữ liệu")]
    [Tooltip("Danh sách mọi lá bài được chọn. Để trống = tự lấy Resources/DeckCollection.asset")]
    [SerializeField] private DeckCollection collection;
    [Tooltip("Hero dùng bộ bài mặc định khi người chơi chưa lưu bộ nào / bấm nút Mặc định")]
    [SerializeField] private HeroData heroData;
    [SerializeField] private string menuSceneName = "MainMenu";

    [Header("Bộ sưu tập (bên trái)")]
    [SerializeField] private DeckCardTile tileTemplate;
    [SerializeField] private RectTransform gridRoot;
    [Tooltip("Số lá mỗi trang. Nên khớp số ô của GridLayoutGroup (mặc định 4 cột x 2 hàng = 8)")]
    [SerializeField] private int cardsPerPage = 8;
    [SerializeField] private TMP_Text pageText;
    [Tooltip("Thứ tự nút phải khớp ManaFilterValues: Tất cả, 0, 1, 2, 3, 4, 5+")]
    [SerializeField] private Button[] manaButtons;
    [Tooltip("Thứ tự nút phải khớp TypeFilterValues: Tất cả, Tấn công, Kỹ năng, Năng lực, Khác")]
    [SerializeField] private Button[] typeButtons;

    [Header("Bộ bài (bên phải)")]
    [SerializeField] private DeckRowUI rowTemplate;
    [SerializeField] private RectTransform rowRoot;
    [SerializeField] private TMP_Text deckHeaderText;
    [SerializeField] private TMP_Text statusText;

    [Header("Giao diện")]
    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private float fadeTime = 0.35f;

    private readonly List<CardData> all = new();        // toàn bộ bộ sưu tập (đã xếp)
    private readonly List<CardData> filtered = new();   // sau khi lọc
    private readonly List<CardData> deck = new();       // bộ bài đang xây (mỗi bản một phần tử)
    private readonly List<DeckCardTile> tiles = new();
    private readonly List<DeckRowUI> rows = new();
    private readonly Dictionary<CardData, string> descriptionCache = new();

    private int manaFilter = -1;
    private int typeFilter = -1;
    private int page;
    private bool dirty;
    private bool confirmLeave;
    private bool leaving;

    private int MinDeck => collection != null ? collection.MinDeckSize : 1;
    private int MaxDeck => collection != null ? collection.MaxDeckSize : int.MaxValue;
    private int MaxCopies => collection != null ? collection.MaxCopies : int.MaxValue;
    private bool IsValid => deck.Count >= MinDeck && deck.Count <= MaxDeck;
    private int PageSize => Mathf.Max(1, cardsPerPage);
    private int PageCount => Mathf.Max(1, Mathf.CeilToInt(filtered.Count / (float)PageSize));

    // ── Vòng đời ─────────────────────────────────────────────────────
    private void Start()
    {
        Time.timeScale = 1f;

        if (rootGroup != null)
        {
            rootGroup.alpha = 0f;
            rootGroup.DOFade(1f, fadeTime).SetUpdate(true);
        }

        if (collection == null) collection = DeckCollection.Active;
        if (collection == null || collection.Cards.Count == 0)
        {
            ShowStatus("Chưa có lá bài nào. Chạy Tools > Deck Builder > Cập nhật danh sách bài.", WarnColor);
            RefreshDeck();
            return;
        }

        HashSet<string> seen = new();
        foreach (CardData c in collection.Cards)
            if (c != null && seen.Add(c.name)) all.Add(c);
        all.Sort(CompareCards);

        LoadInitialDeck();
        UpdateFilterButtons();
        ApplyFilters();
        ShowStatus("Bấm lá bài để thêm vào bộ. Chuột phải (hoặc bấm dòng bên phải) để bỏ 1 lá.", InfoColor);
    }

    private void OnDestroy()
    {
        if (rootGroup != null) rootGroup.DOKill();
    }

    private void Update()
    {
        if (leaving) return;

        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) NextPage();
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) PrevPage();
        if (Input.GetKeyDown(KeyCode.Escape)) Back();
    }

    // ── Gắn vào OnClick của Button ───────────────────────────────────
    public void SetManaFilter(int value)
    {
        manaFilter = value;
        UpdateFilterButtons();
        ApplyFilters();
    }

    public void SetTypeFilter(int value)
    {
        typeFilter = value;
        UpdateFilterButtons();
        ApplyFilters();
    }

    public void NextPage()
    {
        page = page >= PageCount - 1 ? 0 : page + 1;
        RefreshGrid();
    }

    public void PrevPage()
    {
        page = page <= 0 ? PageCount - 1 : page - 1;
        RefreshGrid();
    }

    public void Save()
    {
        if (!IsValid)
        {
            ShowStatus($"Chưa lưu được: bộ bài cần từ {MinDeck} đến {MaxDeck} lá (hiện có {deck.Count}).", WarnColor);
            return;
        }

        DeckStorage.Save(deck);
        dirty = false;
        confirmLeave = false;
        RefreshDeck();
        ShowStatus($"Đã lưu bộ bài ({deck.Count} lá). Sẽ dùng ở trận đấu kế tiếp.", GoodColor);
    }

    public void UseDefaultDeck()
    {
        FillDefaultDeck();
        MarkDirty();
        RefreshAll();
        ShowStatus("Đã nạp bộ bài mặc định của Hero. Bấm Lưu để dùng.", InfoColor);
    }

    public void ClearDeck()
    {
        deck.Clear();
        MarkDirty();
        RefreshAll();
        ShowStatus("Đã bỏ hết lá khỏi bộ bài.", InfoColor);
    }

    public void Back()
    {
        if (leaving) return;

        if (dirty)
        {
            if (IsValid)
            {
                DeckStorage.Save(deck);   // rời màn hình thì tự lưu nếu hợp lệ
            }
            else if (!confirmLeave)
            {
                confirmLeave = true;
                ShowStatus($"Bộ bài chưa hợp lệ (cần {MinDeck}-{MaxDeck} lá). Bấm Quay lại lần nữa để thoát và BỎ thay đổi.", WarnColor);
                return;
            }
        }

        if (!Application.CanStreamedLevelBeLoaded(menuSceneName))
        {
            Debug.LogError($"[DeckBuilder] Không tải được scene '{menuSceneName}'. Hãy thêm vào File > Build Settings.");
            ShowStatus($"Không mở được scene '{menuSceneName}' (chưa có trong Build Settings).", WarnColor);
            return;
        }

        leaving = true;
        if (rootGroup != null)
        {
            rootGroup.interactable = false;
            rootGroup.DOFade(0f, fadeTime).SetUpdate(true).OnComplete(LoadMenu);
        }
        else LoadMenu();
    }

    private void LoadMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }

    // ── Bộ bài ───────────────────────────────────────────────────────
    private void LoadInitialDeck()
    {
        List<CardData> saved = DeckStorage.LoadSaved(collection);
        if (saved != null && saved.Count > 0) deck.AddRange(saved);
        else FillDefaultDeck();
        dirty = false;
    }

    private void FillDefaultDeck()
    {
        deck.Clear();
        if (heroData == null || heroData.Deck == null || collection == null) return;

        foreach (CardData c in heroData.Deck)
        {
            // Quy về lá trong DeckCollection (so theo tên) để các bản sao cùng tên được tính chung
            CardData mapped = c != null ? collection.Find(c.name) : null;
            if (mapped != null) deck.Add(mapped);
        }
    }

    private int CountInDeck(CardData card)
    {
        int n = 0;
        foreach (CardData c in deck)
            if (c == card) n++;
        return n;
    }

    private void TryAdd(CardData card)
    {
        if (deck.Count >= MaxDeck)
        {
            ShowStatus($"Bộ bài đã đầy ({MaxDeck} lá).", WarnColor);
            return;
        }
        if (CountInDeck(card) >= MaxCopies)
        {
            ShowStatus($"Chỉ được mang tối đa {MaxCopies} bản của \"{card.name}\".", WarnColor);
            return;
        }

        deck.Add(card);
        MarkDirty();
        RefreshAll();
    }

    private void TryRemove(CardData card)
    {
        int index = deck.LastIndexOf(card);
        if (index < 0) return;

        deck.RemoveAt(index);
        MarkDirty();
        RefreshAll();
    }

    private void MarkDirty()
    {
        dirty = true;
        confirmLeave = false;
    }

    // ── Lọc & làm mới giao diện ──────────────────────────────────────
    private void ApplyFilters()
    {
        filtered.Clear();
        foreach (CardData c in all)
            if (MatchMana(c) && MatchType(c)) filtered.Add(c);

        page = 0;
        RefreshAll();

        if (filtered.Count == 0) ShowStatus("Không có lá nào khớp bộ lọc.", InfoColor);
    }

    private bool MatchMana(CardData c)
    {
        if (manaFilter < 0) return true;
        return manaFilter >= ManaOverflow ? c.Mana >= ManaOverflow : c.Mana == manaFilter;
    }

    private bool MatchType(CardData c) => typeFilter < 0 || (int)c.Type == typeFilter;

    private void RefreshAll()
    {
        RefreshGrid();
        RefreshDeck();
    }

    private void RefreshGrid()
    {
        if (tileTemplate == null || gridRoot == null) return;

        page = Mathf.Clamp(page, 0, PageCount - 1);
        int start = page * PageSize;
        bool deckFull = deck.Count >= MaxDeck;

        for (int i = 0; i < PageSize; i++)
        {
            int index = start + i;
            if (index >= filtered.Count)
            {
                if (i < tiles.Count) tiles[i].gameObject.SetActive(false);
                continue;
            }

            DeckCardTile tile = GetTile(i);
            tile.gameObject.SetActive(true);

            CardData card = filtered[index];
            int inDeck = CountInDeck(card);
            tile.Bind(card, Describe(card), inDeck, MaxCopies, !deckFull && inDeck < MaxCopies, TryAdd, TryRemove);
        }

        if (pageText != null) pageText.text = (page + 1) + "/" + PageCount;
    }

    private void RefreshDeck()
    {
        if (deckHeaderText != null)
        {
            string text = $"Bộ bài: {deck.Count}/{(MaxDeck == int.MaxValue ? "?" : MaxDeck.ToString())}";
            if (deck.Count < MinDeck) text += $"  (cần ≥ {MinDeck})";
            if (dirty) text += "  *";
            deckHeaderText.text = text;
            deckHeaderText.color = IsValid ? Color.white : WarnColor;
        }

        if (rowTemplate == null || rowRoot == null) return;

        var groups = deck.GroupBy(c => c)
            .OrderBy(g => g.Key.Mana)
            .ThenBy(g => g.Key.name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        for (int i = 0; i < groups.Count; i++)
        {
            DeckRowUI row = GetRow(i);
            row.gameObject.SetActive(true);
            row.Bind(groups[i].Key, groups[i].Count(), TryRemove);
        }
        for (int i = groups.Count; i < rows.Count; i++)
            rows[i].gameObject.SetActive(false);
    }

    private void UpdateFilterButtons()
    {
        if (manaButtons != null)
            for (int i = 0; i < manaButtons.Length && i < ManaFilterValues.Length; i++)
                SetSelected(manaButtons[i], ManaFilterValues[i] == manaFilter);

        if (typeButtons != null)
            for (int i = 0; i < typeButtons.Length && i < TypeFilterValues.Length; i++)
                SetSelected(typeButtons[i], TypeFilterValues[i] == typeFilter);
    }

    private static void SetSelected(Button button, bool on)
    {
        if (button == null) return;
        ColorBlock colors = button.colors;
        colors.normalColor = on ? SelectedButton : NormalButton;
        colors.selectedColor = colors.normalColor;
        button.colors = colors;
    }

    // ── Hàm phụ ──────────────────────────────────────────────────────
    private DeckCardTile GetTile(int i)
    {
        while (tiles.Count <= i)
        {
            DeckCardTile t = Instantiate(tileTemplate, gridRoot);
            t.name = "Tile" + tiles.Count;
            tiles.Add(t);
        }
        return tiles[i];
    }

    private DeckRowUI GetRow(int i)
    {
        while (rows.Count <= i)
        {
            DeckRowUI r = Instantiate(rowTemplate, rowRoot);
            r.name = "Row" + rows.Count;
            rows.Add(r);
        }
        return rows[i];
    }

    // Mô tả giống hệt trong trận (số đã tính sẵn). Không có Hero nên chưa cộng Strength.
    private string Describe(CardData card)
    {
        if (descriptionCache.TryGetValue(card, out string cached)) return cached;

        string text;
        try { text = CardDescription.Build(new Card(card), null); }
        catch (Exception) { text = card.Description; }

        text ??= "";
        descriptionCache[card] = text;
        return text;
    }

    private static int CompareCards(CardData a, CardData b)
    {
        int byMana = a.Mana.CompareTo(b.Mana);
        return byMana != 0 ? byMana : string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
    }

    private void ShowStatus(string message, Color color)
    {
        if (statusText == null) return;
        statusText.text = message;
        statusText.color = color;
    }
}
