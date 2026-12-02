using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using N = CombatantAnimationNames;

[DisallowMultipleComponent]
public class CombatantAnimation : MonoBehaviour
{
    // Do not rename legacy serialized fields: existing Hero scene still uses them.
    [Serializable] public struct TagAnim { public CardTag tag; public string state; }
    [SerializeField] private Animator animator;
    [SerializeField] private string attackState = "attack";
    [SerializeField] private string skillState = "buff1";
    [SerializeField] private string powerState = "buff2";
    [SerializeField] private List<TagAnim> tagStates = new();
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string hurtState = "hurt";
    [Range(0.1f, 1f)][SerializeField] private float hitPoint = 0.5f;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private CombatantAnimationProfile profile;
    private Coroutine playback;
    private int playToken;
    private bool isDead, deathFinished = true, animatorDisabledByProfile;
    private float elapsed;
    private bool started;
    public bool UsesProfile => profile != null;
    public bool IsDeathFinished => deathFinished;
    public float DeathDuration => profile != null && profile.TryGet(N.Death, out var e) ? e.Duration : 0;
    private bool LegacyAvailable => animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null;

    private void Reset() { animator = GetComponent<Animator>(); spriteRenderer = GetComponent<SpriteRenderer>(); }
    private void Awake() { if (animator == null) animator = GetComponent<Animator>(); if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>(); }
    public void BindRenderer(SpriteRenderer renderer) { if (renderer != null) spriteRenderer = renderer; }
    public void SetProfile(CombatantAnimationProfile value)
    {
        CancelPlayback(); isDead = false; deathFinished = true; profile = value;
        if (profile != null)
        {
            if (animator != null && animator.enabled) { animator.enabled = false; animatorDisabledByProfile = true; }
            PlayIdle();
        }
        else if (animatorDisabledByProfile && animator != null)
        {
            animator.enabled = true; animatorDisabledByProfile = false;
            if (LegacyAvailable && animator.HasState(0, Animator.StringToHash(idleState))) animator.Play(idleState, 0, 0);
        }
    }
    private void OnDisable() { CancelPlayback(); deathFinished = true; }
    private void CancelPlayback()
    {
        ++playToken; started = false;
        if (playback != null) StopCoroutine(playback);
        playback = null;
    }
    public string ResolveState(Card card)
    {
        if (profile != null) return profile.ResolveForCard(card);
        if (card == null) return null;
#pragma warning disable CS0618
        if (!string.IsNullOrEmpty(card.AnimationOverride)) return card.AnimationOverride;
#pragma warning restore CS0618
        foreach (var rule in tagStates)
            if (rule.tag != null && !string.IsNullOrEmpty(rule.state) && card.HasTag(rule.tag)) return rule.state;
        return card.Type switch { CardType.Attack => attackState, CardType.Skill => skillState, CardType.Power => powerState, _ => null };
    }
    public IEnumerator PlayForCard(Card card)
    {
        string name = profile != null ? profile.RequestedForCard(card) : ResolveState(card);
        yield return PlayToHit(name);
    }
    public IEnumerator PlayAttack() { yield return PlayToHit(profile != null ? N.Attack : attackState); }
    // Chiêu địch dùng tên tùy ý từ hồ sơ, không cần thêm enum hoặc Animator.
    public IEnumerator PlayMove(string name) { yield return PlayToHit(name); }
    private IEnumerator PlayToHit(string name)
    {
        if (isDead || string.IsNullOrEmpty(name)) yield break;
        if (profile != null)
        {
            if (!TryEntry(name, out var e) || !BeginSprite(e, out int token)) yield break;
            float fraction = float.IsNaN(e.HitPoint) ? 0.5f : Mathf.Clamp01(e.HitPoint);
            float goal = e.Duration * fraction, waited = 0;
            while (this != null && isActiveAndEnabled && token == playToken && started && elapsed < goal && waited < e.Duration + 1f)
            { yield return null; waited += Time.deltaTime; }
        }
        else if (BeginLegacy(name, out int legacyToken))
        {
            float waited = 0;
            float limit = LegacyLimit();
            while (this != null && legacyToken == playToken && LegacyAvailable && isActiveAndEnabled && started && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < Mathf.Clamp01(hitPoint) && waited < limit)
            { yield return null; waited += Time.deltaTime; }
        }
    }
    public void PlayHurt() { if (!isDead) PlaySimple(profile != null ? N.Hurt : hurtState); }
    public void PlayIdle() { if (!isDead) PlaySimple(profile != null ? N.Idle : idleState); }
    public void PlayVictory() { if (!isDead && profile != null) PlaySimple(N.Victory); }
    public void StartDeath()
    {
        if (isDead) return;
        isDead = true; deathFinished = true; CancelPlayback();
        if (profile != null && TryEntry(N.Death, out var e))
        {
            deathFinished = false;
            if (!BeginSprite(e, out _)) deathFinished = true;
        }
    }
    public IEnumerator PlayDeath() { StartDeath(); yield return WaitForDeath(); }
    public IEnumerator WaitForDeath()
    {
        float waited = 0, limit = DeathDuration + 1f;
        while (this != null && isActiveAndEnabled && !deathFinished && waited < limit)
        { yield return null; waited += Time.deltaTime; }
    }
    private bool TryEntry(string name, out CombatantAnimationProfile.Entry entry)
    {
        if (profile.TryGet(name, out entry)) return true;
        profile.WarnMissing(name); return false;
    }
    private void PlaySimple(string name)
    {
        if (profile != null) { if (TryEntry(name, out var e)) BeginSprite(e, out _); }
        else BeginLegacy(name, out _);
    }
    private bool BeginSprite(CombatantAnimationProfile.Entry entry, out int token)
    {
        token = 0;
        if (!isActiveAndEnabled || spriteRenderer == null || !entry.IsValid) return false;
        CancelPlayback(); token = playToken; elapsed = 0; started = true;
        spriteRenderer.sprite = entry.Frames[0];
        playback = StartCoroutine(SpriteRoutine(entry, token));
        return true;
    }
    private IEnumerator SpriteRoutine(CombatantAnimationProfile.Entry e, int token)
    {
        // Only Idle is allowed to loop indefinitely; actions cannot block gameplay.
        while (this != null && isActiveAndEnabled && token == playToken && spriteRenderer != null)
        {
            yield return null;
            if (token != playToken || spriteRenderer == null) break;
            elapsed += Time.deltaTime;
            int index = Mathf.Min(e.Frames.Length - 1, Mathf.FloorToInt(elapsed * e.SafeFps));
            spriteRenderer.sprite = e.Frames[index];
            if (elapsed < e.Duration) continue;
            if (e.Name == N.Idle && e.Loop) { elapsed %= e.Duration; spriteRenderer.sprite = e.Frames[Mathf.Min(e.Frames.Length - 1, Mathf.FloorToInt(elapsed * e.SafeFps))]; continue; }
            break;
        }
        if (token != playToken) yield break;
        started = false; playback = null;
        if (e.Name == N.Death) { deathFinished = true; yield break; }
        if (isDead || e.Name == N.Victory || e.Name == N.Idle || e.HoldLastFrame) yield break;
        PlayIdle();
    }
    private bool BeginLegacy(string state, out int token)
    {
        token = 0;
        if (!isActiveAndEnabled || !LegacyAvailable || string.IsNullOrEmpty(state)) return false;
        int hash = Animator.StringToHash(state);
        if (!animator.HasState(0, hash)) return false;
        CancelPlayback(); token = playToken; started = true;
        animator.Play(hash, 0, 0f); animator.Update(0f);
        if (state != idleState) playback = StartCoroutine(LegacyRoutine(token, LegacyLimit()));
        return true;
    }
    private float LegacyLimit()
    {
        var info = animator.GetCurrentAnimatorStateInfo(0);
        return Mathf.Max(1, info.length / Mathf.Max(0.01f, Mathf.Abs(animator.speed * info.speed * info.speedMultiplier)) + 1);
    }
    private IEnumerator LegacyRoutine(int token, float limit)
    {
        float waited = 0;
        while (this != null && isActiveAndEnabled && token == playToken && LegacyAvailable && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1 && waited < limit)
        { yield return null; waited += Time.deltaTime; }
        if (token != playToken) yield break;
        started = false; playback = null;
        if (!isDead && LegacyAvailable && animator.HasState(0, Animator.StringToHash(idleState))) animator.Play(idleState, 0, 0);
    }
}
