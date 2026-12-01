using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyBoardView : MonoBehaviour
{
    [SerializeField] private List<Transform> slots;
    public List<EnemyView> EnemyViews { get; private set; } = new();
    public void AddEnemy(EnemyData enemyData) => AddEnemy(new EnemySpawnConfig(enemyData));

    public void AddEnemy(EnemySpawnConfig config)
    {
        if (config == null || config.Enemy == null) return;
        if (EnemyViews.Count >= slots.Count)
        {
            Debug.LogWarning($"[EnemyBoard] Chỉ có {slots.Count} ô địch, bỏ qua '{config.Enemy.name}'. Thêm Slot vào EnemyBoardView nếu muốn nhiều địch hơn.");
            return;
        }
        Transform slot = slots[EnemyViews.Count];
        EnemyView enemyView = EnemyViewCreator.Instance.CreateEnemyView(config, slot.position, slot.rotation);
        enemyView.transform.parent = slot;
        EnemyViews.Add(enemyView);
    }
    public IEnumerator RemoveEnemy(EnemyView enemyView)
    {
        EnemyViews.Remove(enemyView);
        Tween tween = enemyView.transform.DOScale(Vector3.zero, 0.25f);
        yield return tween.WaitForCompletion();
        Destroy(enemyView.gameObject);
    }
}