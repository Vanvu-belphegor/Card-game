using System.Collections.Generic;
using UnityEngine;

// Danh sách các màn theo thứ tự. Asset này PHẢI nằm trong thư mục Resources
// (Level Designer tự tạo tại Assets/ok/Resources/LevelDatabase.asset).
[CreateAssetMenu(menuName = "Data/Level Database")]
public class LevelDatabase : ScriptableObject
{
    public const string ResourceName = "LevelDatabase";

    [SerializeField] private List<LevelData> levels = new();

    public int Count => levels.Count;
    public IReadOnlyList<LevelData> Levels => levels;

    // levelNumber bắt đầu từ 1. Ngoài phạm vi => null.
    public LevelData Get(int levelNumber)
    {
        int i = levelNumber - 1;
        return i >= 0 && i < levels.Count ? levels[i] : null;
    }

    public static LevelDatabase Load() => Resources.Load<LevelDatabase>(ResourceName);
}
