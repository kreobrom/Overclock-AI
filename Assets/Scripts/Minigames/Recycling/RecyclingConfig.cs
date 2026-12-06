using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Overclock/Конфиг переработки", fileName = "RecyclingConfig")]
public class RecyclingConfig : MinigameConfig
{
  public List<RecyclingDifficulty> presets = new List<RecyclingDifficulty>();

  public override int PresetCount => presets.Count;

  public override MinigameCard GetCard(int index)
  {
    RecyclingDifficulty preset = presets[index];

    return new MinigameCard
    {
      presetName = preset.displayName,
      field = preset.targetScore + " очков",
      rules = Mathf.RoundToInt(preset.roundTime) + " сек · падение " + Mathf.RoundToInt(preset.fallSpeed),
      moneyReward = preset.moneyReward,
      experienceReward = preset.experienceReward,
      usersReward = preset.usersReward,
    };
  }

  public override void ApplyTo(IMinigame game, int index)
  {
    Recycling recycling = game as Recycling;
    if (recycling == null) { Debug.LogError("В префабе переработки нет компонента Recycling", this); return; }

    recycling.ApplyPreset(presets[index]);
  }

  protected override void OnValidate()
  {
    base.OnValidate();

    for (int i = 0; i < presets.Count; i++)
    {
      if (string.IsNullOrEmpty(presets[i].displayName)) presets[i].displayName = "Сложность " + (i + 1);
      if (string.IsNullOrEmpty(presets[i].id)) presets[i].id = presets[i].displayName;

      presets[i].roundTime = Mathf.Max(10f, presets[i].roundTime);
      presets[i].targetScore = Mathf.Max(1, presets[i].targetScore);
      presets[i].fallSpeed = Mathf.Max(50f, presets[i].fallSpeed);
    }
  }
}
