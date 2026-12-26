using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Overclock/Конфиг скилл-чека", fileName = "SkillCheckConfig")]
public class SkillCheckConfig : MinigameConfig
{
  public List<SkillCheckDifficulty> presets = new List<SkillCheckDifficulty>();

  public override int PresetCount => presets.Count;

  public override MinigameCard GetCard(int index)
  {
    SkillCheckDifficulty preset = presets[index];

    return new MinigameCard
    {
      presetName = preset.displayName,
      field = "чеков: " + preset.checkCount,
      rules = preset.checkTime.ToString("0.0") + " с на чек   ·   цель " + preset.targetPoints,
      moneyReward = preset.moneyReward,
      experienceReward = preset.experienceReward,
      usersReward = preset.usersReward,
    };
  }

  public override void ApplyTo(IMinigame game, int index)
  {
    SkillCheck skillCheck = game as SkillCheck;
    if (skillCheck == null) { Debug.LogError("В префабе скилл-чека нет компонента SkillCheck", this); return; }

    skillCheck.ApplyPreset(presets[index]);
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
