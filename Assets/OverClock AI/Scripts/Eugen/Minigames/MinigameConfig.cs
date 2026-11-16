using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Overclock/Конфиг мини-игры", fileName = "MinigameConfig")]
public class MinigameConfig : ScriptableObject
{
  public string id = "words";
  public string displayName = "Найди два числа";
  [TextArea(2, 4)] public string description = "";
  public GameObject prefab;
  public int order;

  public List<DifficultyPreset> presets = new List<DifficultyPreset>();

  private void OnValidate()
  {
    if (string.IsNullOrEmpty(id)) id = name;

    for (int i = 0; i < presets.Count; i++)
    {
      if (string.IsNullOrEmpty(presets[i].displayName)) presets[i].displayName = "Сложность " + (i + 1);
      if (string.IsNullOrEmpty(presets[i].id)) presets[i].id = presets[i].displayName;
    }
  }
}
