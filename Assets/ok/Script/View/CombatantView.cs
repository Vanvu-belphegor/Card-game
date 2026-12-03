using DG.Tweening;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CombatantView : MonoBehaviour
{
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private StatusEffectsUI statusEffectsUI;
    [SerializeField] private CombatantAnimation anim;
    public CombatantAnimation Anim => anim;
    public int MaxHealth { get; private set; }
    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }
    public static event System.Action<CombatantView> Died;
    private Dictionary<StatusEffectType, int> statusEffects = new();
    private Vector3 perkAnchorLocal;
    private bool perkAnchorReady;
    // Neo theo frame Idle đã chụp, không theo kích thước các frame tiếp theo.
    protected Vector3 IntentAnchorLocal => perkAnchorLocal + transform.InverseTransformVector(Vector3.up * 0.95f);
    protected SpriteRenderer CharacterRenderer => spriteRenderer;

    protected void SetupBase(int health, Sprite image)
    {
        MaxHealth = CurrentHealth = health;
        IsDead = false;
        spriteRenderer.sprite = image;
        UpdateHealthText();
        CapturePerkAnchor();
    }
    // One EnemyView prefab: create the optional component on its actual sprite object at runtime.
    // Existing Inspector references are kept; no prefab or scene YAML changes required.
    protected void SetupAnimation(CombatantAnimationProfile profile)
    {
        if (spriteRenderer == null) return;
        if (anim == null) anim = spriteRenderer.GetComponent<CombatantAnimation>();
        if (anim == null && profile != null) anim = spriteRenderer.gameObject.AddComponent<CombatantAnimation>();
        if (anim != null)
        {
            anim.BindRenderer(spriteRenderer);
            anim.SetProfile(profile);
        }
        CapturePerkAnchor();
        LayoutPerkIcons();
    }
    private void CapturePerkAnchor()
    {
        if (spriteRenderer == null) return;
        Bounds b = spriteRenderer.bounds;
        perkAnchorLocal = transform.InverseTransformPoint(new Vector3(b.center.x, b.max.y + 0.4f, b.center.z));
        perkAnchorReady = true;
    }
    private void UpdateHealthText() { healthText.text = "HP: " + CurrentHealth; }

    public DamageResult Damage(int damageAmount, bool ignoreArmor = false)
    {
        int remainingDamage = damageAmount;
        int absorbedTotal = 0;
        if (!ignoreArmor)
        {
            int currentArmor = GetStatusEffectStacks(StatusEffectType.ARMOR);
            if (currentArmor > 0)
            {
                int absorbed = Mathf.Min(currentArmor, remainingDamage);
                RemoveStatusEffect(StatusEffectType.ARMOR, absorbed);
                remainingDamage -= absorbed;
                absorbedTotal = absorbed;
            }
        }
        int healthLost = 0;
        if (remainingDamage > 0)
        {
            int before = CurrentHealth;
            CurrentHealth = Mathf.Max(0, CurrentHealth - remainingDamage);
            healthLost = before - CurrentHealth;
            if (healthLost > 0 && anim != null && CurrentHealth > 0) anim.PlayHurt();
        }
        transform.DOShakePosition(0.2f, 0.5f);
        UpdateHealthText();
        bool killed = false;
        if (CurrentHealth <= 0 && !IsDead)
        {
            IsDead = true;
            killed = true;
            if (anim != null) anim.StartDeath();
            Died?.Invoke(this);
        }
        return new DamageResult { Target = this, Amount = damageAmount, Absorbed = absorbedTotal, HealthLost = healthLost, Killed = killed };
    }
    // Hồi máu, trả về lượng thực sự hồi được (đã chặn ở máu tối đa). Người đã chết không hồi được.
    public int Heal(int amount)
    {
        if (IsDead || amount <= 0 || CurrentHealth >= MaxHealth) return 0;
        int before = CurrentHealth;
        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        UpdateHealthText();
        return CurrentHealth - before;
    }
    public bool IsStunned => GetStatusEffectStacks(StatusEffectType.STUN) > 0;
    public bool IsSilenced => GetStatusEffectStacks(StatusEffectType.SILENCE) > 0;
    public void AddStatusEffect(StatusEffectType type, int stackCount)
    {
        if (statusEffects.ContainsKey(type)) statusEffects[type] += stackCount;
        else statusEffects.Add(type, stackCount);
        statusEffectsUI.UpdateStatusEffectUI(type, GetStatusEffectStacks(type));
    }
    public void RemoveStatusEffect(StatusEffectType type, int stackCount)
    {
        if (statusEffects.ContainsKey(type))
        {
            statusEffects[type] -= stackCount;
            if (statusEffects[type] <= 0) statusEffects.Remove(type);
        }
        statusEffectsUI.UpdateStatusEffectUI(type, GetStatusEffectStacks(type));
    }
    private readonly List<(Perk perk, GameObject icon)> perkIcons = new();
    public void AddPerkIcon(Perk perk)
    {
        if (perk.Image == null || spriteRenderer == null) return;
        GameObject go = new("PerkIcon");
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = perk.Image;
        sr.sortingLayerID = spriteRenderer.sortingLayerID;
        sr.sortingOrder = spriteRenderer.sortingOrder + 5;
        perkIcons.Add((perk, go));
        LayoutPerkIcons();
    }
    public void RemovePerkIcon(Perk perk)
    {
        int i = perkIcons.FindIndex(p => p.perk == perk);
        if (i < 0) return;
        Destroy(perkIcons[i].icon);
        perkIcons.RemoveAt(i);
        LayoutPerkIcons();
    }
    private void LayoutPerkIcons()
    {
        if (!perkAnchorReady) CapturePerkAnchor();
        if (!perkAnchorReady) return;
        const float size = 0.5f, gap = 0.6f;
        Vector3 anchor = transform.TransformPoint(perkAnchorLocal);
        float parentScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        for (int i = 0; i < perkIcons.Count; i++)
        {
            GameObject go = perkIcons[i].icon;
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            float spriteSize = Mathf.Max(0.0001f, Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y));
            go.transform.localScale = Vector3.one * (size / spriteSize / parentScale);
            go.transform.position = anchor + Vector3.right * ((i - (perkIcons.Count - 1) / 2f) * gap);
        }
    }
    public int GetStatusEffectStacks(StatusEffectType type) => statusEffects.TryGetValue(type, out int count) ? count : 0;
}
