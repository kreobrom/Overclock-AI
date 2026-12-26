using UnityEngine;

public abstract class MinigameConfig : ScriptableObject
{
  public string id;
  public string displayName;
  [Tooltip("Короткое имя для секции в окне тренировок; пусто — используется displayName")]
  public string sectionName;
  [TextArea(2, 4)] public string description = "";
  public GameObject prefab;

  public abstract int PresetCount { get; }

  public abstract MinigameCard GetCard(int index);
  public abstract void ApplyTo(IMinigame game, int index);

  protected virtual void OnValidate()
  {
    if (string.IsNullOrEmpty(id)) id = name;
  }
}
