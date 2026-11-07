using UnityEngine;

public class Interactions : Singleton<Interactions>
{
    public bool PlayerIsDragging { get; set; } = false;

    public bool PlayerCanInteract()
    {
        // Đang tạm dừng hoặc đã thắng/thua: khóa mọi thao tác
        if (GameFlowSystem.Instance != null && !GameFlowSystem.Instance.IsPlaying) return false;

        if (!ActionSystem.Instance.IsPerforming) return true;
        else return false;
    }

    public bool PlayerCanHover()
    {
        if (GameFlowSystem.Instance != null && !GameFlowSystem.Instance.IsPlaying) return false;
        if (PlayerIsDragging) return false;
        return true;
    }
}
