using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBoardView : MonoBehaviour
{
    [SerializeField] private List<Transform> slots;
    public List<EnemyView> EnemyViews { get; private set; } = new();
    public void AddEnemy(EnemyData enemyData) => AddEnemy(new EnemySpawnConfig(enemyData));

    // Ô trống đầu tiên (trái -> phải). Không dựa vào số địch: địch ở giữa chết thì ô đó trống lại cho địch triệu hồi.
    private int FirstFreeSlot()
    {
        for (int i = 0; i < slots.Count; i++)
            if (slots[i] != null && !EnemyViews.Exists(e => e != null && e.transform.parent == slots[i])) return i;
        return -1;
    }
    public bool HasFreeSlot => FirstFreeSlot() >= 0;
    public int FreeSlotCount
    {
        get
        {
            int free = 0;
            for (int i = 0; i < slots.Count; i++)
                if (slots[i] != null && !EnemyViews.Exists(e => e != null && e.transform.parent == slots[i])) free++;
            return free;
        }
    }

    // Trả về địch vừa tạo, hoặc null nếu hết ô / cấu hình sai
    public EnemyView AddEnemy(EnemySpawnConfig config)
    {
        if (config == null || config.Enemy == null) return null;
        int index = FirstFreeSlot();
        if (index < 0)
        {
            Debug.LogWarning($"[EnemyBoard] Chỉ có {slots.Count} ô địch, bỏ qua '{config.Enemy.name}'. Thêm Slot vào EnemyBoardView nếu muốn nhiều địch hơn.");
            return null;
        }
        Transform slot = slots[index];
        EnemyView enemyView = EnemyViewCreator.Instance.CreateEnemyView(config, slot.position, slot.rotation);
        enemyView.transform.parent = slot;
        EnemyViews.Add(enemyView);
        return enemyView;
    }
    public IEnumerator RemoveEnemy(EnemyView enemyView)
    {
        EnemyViews.Remove(enemyView);
        Tween tween = enemyView.transform.DOScale(Vector3.zero, 0.25f);
        yield return tween.WaitForCompletion();
        Destroy(enemyView.gameObject);
    }
}
