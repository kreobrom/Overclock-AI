using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Overclock/Конфиг слов", fileName = "WordsConfig")]
public class WordsConfig : MinigameConfig
{
  public List<DifficultyPreset> presets = new List<DifficultyPreset>();

  public override int PresetCount => presets.Count;

  public override MinigameCard GetCard(int index)
  {
    DifficultyPreset preset = presets[index];

    return new MinigameCard
    {
      presetName = preset.displayName,
      field = preset.columns + " × " + preset.rows,
      rules = Mathf.RoundToInt(preset.roundTime) + " с   ·   штраф " + Mathf.RoundToInt(preset.wrongPenalty),
      moneyReward = preset.moneyReward,
      experienceReward = preset.experienceReward,
      usersReward = preset.usersReward,
    };
  }

  public override void ApplyTo(IMinigame game, int index)
  {
    Words words = game as Words;
    if (words == null) { Debug.LogError("В префабе слов нет компонента Words", this); return; }

    words.ApplyPreset(presets[index]);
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
