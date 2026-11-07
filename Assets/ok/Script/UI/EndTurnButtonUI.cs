using UnityEngine;

public class EndTurnButtonUI : MonoBehaviour
{
    public void OnClick()
    {
        // Tạm dừng / đã kết thúc trận / đang có hành động: bỏ qua
        if (!Interactions.Instance.PlayerCanInteract()) return;

        EnemyTurnGA enemyTurnGA = new();
        ActionSystem.Instance.Perform(enemyTurnGA);
    }

}
