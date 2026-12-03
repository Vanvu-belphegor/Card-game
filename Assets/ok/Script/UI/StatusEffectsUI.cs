using System.Collections.Generic;
using UnityEngine;

public class StatusEffectsUI : MonoBehaviour
{
    [SerializeField] private StatusEffectUI statusEffectUIPrefab;
    [SerializeField] private Sprite armorSprite, burnSprite;
    [SerializeField] private Sprite poisonSprite, strengthSprite, weakSprite, vulnerableSprite;
    [Tooltip("Để trống: dùng chấm màu tạm (vàng = Choáng, tím = Câm lặng) cho tới khi bạn có icon riêng")]
    [SerializeField] private Sprite stunSprite, silenceSprite;
    private static Sprite fallbackStun, fallbackSilence;
    private Dictionary<StatusEffectType, StatusEffectUI> statusEffectUIs = new();

    public void UpdateStatusEffectUI(StatusEffectType statusEffectType, int stackCount)
    {
        if (stackCount == 0)
        {
            if (statusEffectUIs.ContainsKey(statusEffectType))
            {
                StatusEffectUI statusEffectUI = statusEffectUIs[statusEffectType];
                statusEffectUIs.Remove(statusEffectType);
                Destroy(statusEffectUI.gameObject);
            }
        }
        else
        {
            if (!statusEffectUIs.ContainsKey(statusEffectType))
            {
                StatusEffectUI statusEffectUI = Instantiate(statusEffectUIPrefab, transform);
                statusEffectUIs.Add(statusEffectType, statusEffectUI);
            }
            Sprite sprite = GetSpriteByType(statusEffectType);
            statusEffectUIs[statusEffectType].Set(sprite, stackCount);
        }
    }

    // Chấm tròn đơn sắc tạo lúc chạy, chỉ để có thứ hiện ra khi chưa gán icon
    private static Sprite MakeDot(Color color)
    {
        const int size = 32;
        Texture2D tex = new(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float r = size / 2f - 1f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                tex.SetPixel(x, y, d <= r ? color : Color.clear);
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private Sprite GetSpriteByType(StatusEffectType statusEffectType)
    {
        return statusEffectType switch
        {
            StatusEffectType.ARMOR => armorSprite,
            StatusEffectType.BURN => burnSprite,
            StatusEffectType.POISON => poisonSprite,
            StatusEffectType.STRENGTH => strengthSprite,
            StatusEffectType.WEAK => weakSprite,
            StatusEffectType.VULNERABLE => vulnerableSprite,
            StatusEffectType.STUN => stunSprite != null ? stunSprite : (fallbackStun ??= MakeDot(new Color(1f, 0.85f, 0.2f))),
            StatusEffectType.SILENCE => silenceSprite != null ? silenceSprite : (fallbackSilence ??= MakeDot(new Color(0.7f, 0.45f, 1f))),
            _ => null,
        };
    }
}
