using System;
using System.Collections.Generic;
using UnityEngine;

public static class CombatantAnimationNames
{
    public const string Idle = "Idle", Attack = "Attack", Skill = "Skill", Power = "Power",
        Hurt = "Hurt", Death = "Death", Victory = "Victory";
    public static readonly string[] Core = { Idle, Attack, Skill, Power, Hurt, Death, Victory };
    public static string ForType(CardType type) => type switch
    {
        CardType.Attack => Attack, CardType.Skill => Skill, CardType.Power => Power, _ => null
    };
}

[CreateAssetMenu(menuName = "Data/Hồ sơ hoạt ảnh nhân vật")]
public class CombatantAnimationProfile : ScriptableObject
{
    [Serializable] public class Entry
    {
        public string Name;
        public Sprite[] Frames = Array.Empty<Sprite>();
        [Min(1)] public float Fps = 12;
        public bool Loop;
        public bool HoldLastFrame;
        [Range(0, 1)] public float HitPoint = 0.5f;
        public float Duration => Frames == null ? 0 : Frames.Length / SafeFps;
        public float SafeFps => float.IsNaN(Fps) || float.IsInfinity(Fps) ? 12 : Mathf.Clamp(Fps, 1, 240);
        public bool IsValid => Frames != null && Frames.Length > 0 && Array.TrueForAll(Frames, s => s != null);
    }
    public enum RuleKind { Card, Tag, Type }
    [Serializable] public class CardRule
    {
        public RuleKind Kind;
        public CardData Card;
        public CardTag Tag;
        public CardType Type;
        public string AnimationName;
    }
    public List<Entry> Entries = new();
    public List<CardRule> CardRules = new();
    public bool TryGet(string name, out Entry entry)
    {
        entry = null;
        if (string.IsNullOrEmpty(name) || Entries == null) return false;
        foreach (var e in Entries)
            if (e != null && e.Name == name && e.IsValid) { entry = e; return true; }
        return false;
    }
    public string RequestedForCard(Card card)
    {
        if (card == null) return null;
        // Priority tiers; list order breaks ties inside each tier.
        foreach (RuleKind kind in new[] { RuleKind.Card, RuleKind.Tag, RuleKind.Type })
        {
            if (CardRules == null) break;
            foreach (var r in CardRules)
            {
                if (r == null || r.Kind != kind) continue;
                bool match = kind switch
                {
                    RuleKind.Card => r.Card != null && r.Card == card.Data,
                    RuleKind.Tag => r.Tag != null && card.HasTag(r.Tag),
                    _ => r.Type == card.Type
                };
                if (match) return r.AnimationName;
            }
        }
        return CombatantAnimationNames.ForType(card.Type);
    }
    public string ResolveForCard(Card card)
    {
        string name = RequestedForCard(card);
        return TryGet(name, out _) ? name : null;
    }
    [NonSerialized] private HashSet<string> warned;
    internal void WarnMissing(string name)
    {
        if (string.IsNullOrEmpty(name)) return;
        warned ??= new HashSet<string>();
        if (warned.Add(name)) Debug.LogWarning($"[CombatantAnimation] {this.name}: thiếu hoặc không hợp lệ '{name}'.", this);
    }
}
