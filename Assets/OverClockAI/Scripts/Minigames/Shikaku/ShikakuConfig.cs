using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Overclock/Конфиг сикаку", fileName = "ShikakuConfig")]
public class ShikakuConfig : MinigameConfig
{
  public List<ShikakuDifficulty> presets = new List<ShikakuDifficulty>();

  public override int PresetCount => presets.Count;

  public override MinigameCard GetCard(int index)
  {
    ShikakuDifficulty preset = presets[index];

    return new MinigameCard
    {
      presetName = preset.displayName,
      field = preset.columns + " × " + preset.rows,
      rules = "логика · без таймера",
      moneyReward = preset.moneyReward,
      experienceReward = preset.experienceReward,
      usersReward = preset.usersReward,
    };
  }

  public override void ApplyTo(IMinigame game, int index)
  {
    Shikaku shikaku = game as Shikaku;
    if (shikaku == null) { Debug.LogError("В префабе сикаку нет компонента Shikaku", this); return; }

    shikaku.ApplyPreset(presets[index]);
  }

  protected override void OnValidate()
  {
    base.OnValidate();

    for (int i = 0; i < presets.Count; i++)
    {
      if (string.IsNullOrEmpty(presets[i].displayName)) presets[i].displayName = "Сложность " + (i + 1);
      if (string.IsNullOrEmpty(presets[i].id)) presets[i].id = presets[i].displayName;

      presets[i].columns = Mathf.Clamp(presets[i].columns, 2, 12);
      presets[i].rows = Mathf.Clamp(presets[i].rows, 2, 12);
    }
  }
}
