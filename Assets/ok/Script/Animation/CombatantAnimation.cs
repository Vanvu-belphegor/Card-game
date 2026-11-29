using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Gắn cùng GameObject có Animator (Hero). Phát hoạt ảnh theo TÊN STATE nên không cần Parameter/Transition.
// Thứ tự ưu tiên chọn hoạt ảnh cho lá bài: AnimationOverride > nhãn (tagStates) > CardType.
public class CombatantAnimation : MonoBehaviour
{
    [Serializable]
    public struct TagAnim
    {
        public CardTag tag;
        public string state;
    }

    [SerializeField] private Animator animator;

    [Header("Mặc định theo CardType (tên state trong Player.controller)")]
    [SerializeField] private string attackState = "attack";
    [SerializeField] private string skillState = "buff1";
    [SerializeField] private string powerState = "buff2";

    [Header("Ưu tiên hơn CardType - chỉ liệt kê nhãn thật sự đổi động tác (vd: Fire -> spellAttack)")]
    [SerializeField] private List<TagAnim> tagStates = new();

    [Header("Khác")]
    [SerializeField] private string idleState = "Idle";
    [SerializeField] private string hurtState = "hurt";
    [Tooltip("Phần trăm clip phải chạy xong trước khi Effect (sát thương...) được thực hiện")]
    [Range(0.1f, 1f)][SerializeField] private float hitPoint = 0.5f;

    private int playToken;

    private void Reset() => animator = GetComponent<Animator>();

    private void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
    }

    public string ResolveState(Card card)
    {
        if (card == null) return null;

        // Tầng 1: lá bài chỉ định riêng
        if (!string.IsNullOrEmpty(card.AnimationOverride)) return card.AnimationOverride;

        // Tầng 2: nhãn
        foreach (var t in tagStates)
            if (t.tag != null && !string.IsNullOrEmpty(t.state) && card.HasTag(t.tag)) return t.state;

        // Tầng 3: CardType
        return card.Type switch
        {
            CardType.Attack => attackState,
            CardType.Skill => skillState,
            CardType.Power => powerState,
            _ => null // None: không chạy hoạt ảnh
        };
    }

    // Chờ đến "điểm chạm" của clip rồi trả quyền cho ActionSystem; phần còn lại tự về Idle.
    public IEnumerator PlayForCard(Card card)
    {
        string state = ResolveState(card);
        if (string.IsNullOrEmpty(state)) yield break;
        if (!Begin(state, out int token)) yield break; // thiếu state: bỏ qua, không làm kẹt trận

        while (token == playToken && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < hitPoint)
            yield return null;

        StartCoroutine(BackToIdle(token));
    }

    public void PlayHurt()
    {
        if (Begin(hurtState, out int token)) StartCoroutine(BackToIdle(token));
    }

    private bool Begin(string state, out int token)
    {
        token = 0;
        if (animator == null || string.IsNullOrEmpty(state)) return false;

        int hash = Animator.StringToHash(state);
        if (!animator.HasState(0, hash))
        {
            Debug.LogWarning($"[CombatantAnimation] Animator không có state '{state}' (phân biệt hoa thường).", this);
            return false;
        }

        token = ++playToken;      // hoạt ảnh mới ngắt hoạt ảnh cũ (vd Hurt ngắt Attack)
        animator.Play(hash, 0, 0f);
        animator.Update(0f);      // cập nhật ngay để normalizedTime thuộc state mới
        return true;
    }

    private IEnumerator BackToIdle(int token)
    {
        while (token == playToken && animator.GetCurrentAnimatorStateInfo(0).normalizedTime < 1f)
            yield return null;
        if (token == playToken) animator.Play(idleState, 0, 0f);
    }
}
