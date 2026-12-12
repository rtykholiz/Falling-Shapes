using System.Collections.Generic;
using UnityEngine;

// Усі рівні гри по порядку; рівень N — це елемент N-1, як у прототипі
[CreateAssetMenu(fileName = "LevelDatabase", menuName = "Falling Shapes/Level Database")]
public class LevelDatabase : ScriptableObject
{
    [SerializeField] private List<LevelData> _levels = new List<LevelData>();

    public int Count => _levels.Count;

    public LevelData GetLevel(int number)
    {
        if (number < 1 || number > _levels.Count)
        {
            Debug.LogError($"{name}: рівня {number} немає (усього {_levels.Count})", this);
            return null;
        }

        return _levels[number - 1];
    }

    // Помилку в налаштуваннях видно одразу в інспекторі, а не під час гри
    private void OnValidate()
    {
        for (int i = 0; i < _levels.Count; i++)
        {
            string emptyList = _levels[i]?.FindEmptyList();
            if (emptyList != null)
                Debug.LogWarning($"{name}: у рівні {i + 1} порожній список {emptyList}", this);
        }
    }
}
