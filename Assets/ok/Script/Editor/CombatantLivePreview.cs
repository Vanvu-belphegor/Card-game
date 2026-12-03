#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Khi đang Play, chỉnh chiều cao hoặc độ lệch chân (trong Inspector hoặc tab Kích thước) là nhân vật trong game đổi ngay.
[InitializeOnLoad]
public static class CombatantLivePreview
{
    static CombatantLivePreview() { EditorApplication.update += Tick; }

    private static void Tick()
    {
        if (!Application.isPlaying) return;
        foreach (var view in Object.FindObjectsOfType<CombatantView>()) view.RefreshVisualIfChanged();
    }
}
#endif
