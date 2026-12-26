using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Overclock/Конфиг королев", fileName = "QueensConfig")]
public class QueensConfig : MinigameConfig
{
  public List<QueensDifficulty> presets = new List<QueensDifficulty>();

  public override int PresetCount => presets.Count;

  public override MinigameCard GetCard(int index)
  {
    QueensDifficulty preset = presets[index];

    return new MinigameCard
    {
      presetName = preset.displayName,
      field = preset.boardSize + " × " + preset.boardSize,
      rules = "логика · без таймера",
      moneyReward = preset.moneyReward,
      experienceReward = preset.experienceReward,
      usersReward = preset.usersReward,
    };
  }

  public override void ApplyTo(IMinigame game, int index)
  {
    Queens queens = game as Queens;
    if (queens == null) { Debug.LogError("В префабе королев нет компонента Queens", this); return; }

    queens.ApplyPreset(presets[index]);
  }

  protected override void OnValidate()
  {
    base.OnValidate();

    for (int i = 0; i < presets.Count; i++)
    {
      if (string.IsNullOrEmpty(presets[i].displayName)) presets[i].displayName = "Сложность " + (i + 1);
      if (string.IsNullOrEmpty(presets[i].id)) presets[i].id = presets[i].displayName;
    }
  }
}
