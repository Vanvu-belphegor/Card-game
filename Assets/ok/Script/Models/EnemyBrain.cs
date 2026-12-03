using System;
using System.Collections.Generic;
using UnityEngine;

// Trạng thái riêng của từng EnemyView, tuyệt đối không sửa asset EnemyData/EnemyMoveData.
public sealed class EnemyBrain : IDisposable
{
    private readonly List<MoveSlot> moves = new();
    private readonly EnemyPattern pattern;
    private readonly EnemyMoveData opening, fallback;
    private readonly int maxRepeat;
    private int sequenceIndex, repeats;
    private bool planned, postponed;
    public EnemyMoveData CurrentMove { get; private set; }
    public bool HasPlan => planned;
    public bool IsLegacy => moves.Count == 0 && opening == null;
    public event Action IntentChanged;

    public EnemyBrain(EnemyData data)
    {
        if (data.Moves != null)
            foreach (var slot in data.Moves)
                if (slot != null && slot.Move != null) moves.Add(new MoveSlot { Move = slot.Move, Weight = Mathf.Max(1, slot.Weight) });
        pattern = data.Pattern;
        opening = data.OpeningMove;
        maxRepeat = Mathf.Max(1, data.MaxRepeat);
        fallback = ScriptableObject.CreateInstance<EnemyMoveData>();
        fallback.hideFlags = HideFlags.HideAndDontSave;
        fallback.name = "Đòn đánh mặc định";
        fallback.DisplayName = "Tấn công";
    }
    public EnemyMoveData Fallback => fallback;
    // Chiêu dự kiến chưa dùng được (vd bị Choáng): lần lên kế hoạch kế tiếp GIỮ NGUYÊN chiêu này thay vì bỏ phí nó
    public void Postpone() { if (planned && CurrentMove != null) postponed = true; }
    public void PlanNext()
    {
        if (postponed)
        {
            postponed = false;
            IntentChanged?.Invoke();
            return;
        }
        EnemyMoveData next;
        if (!planned && opening != null) next = opening;
        else if (moves.Count == 0) next = fallback;
        else if (pattern == EnemyPattern.Sequence)
        {
            next = moves[sequenceIndex].Move;
            sequenceIndex = (sequenceIndex + 1) % moves.Count;
        }
        else next = PickWeighted();
        repeats = next == CurrentMove ? repeats + 1 : 1;
        CurrentMove = next;
        planned = true;
        IntentChanged?.Invoke();
    }
    private EnemyMoveData PickWeighted()
    {
        bool exclude = repeats >= maxRepeat && moves.Exists(s => s.Move != CurrentMove);
        double total = 0;
        foreach (var s in moves) if (!exclude || s.Move != CurrentMove) total += s.Weight;
        double roll = UnityEngine.Random.value * total;
        EnemyMoveData last = fallback;
        foreach (var s in moves)
        {
            if (exclude && s.Move == CurrentMove) continue;
            last = s.Move;
            roll -= s.Weight;
            if (roll < 0) return s.Move;
        }
        return last;
    }
    public void Dispose()
    {
        IntentChanged = null;
        if (fallback != null) UnityEngine.Object.Destroy(fallback);
    }
}
