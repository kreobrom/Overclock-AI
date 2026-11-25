using System;

public enum MinigameResult
{
  Win,
  Lose,
  Aborted
}

public interface IMinigame
{
  event Action<MinigameResult> Finished;
}

// карточку рисует игра по своим данным: у слов это поле и штраф, у скилл-чека чеки и время
public struct MinigameCard
{
  public string presetName;
  public string field;
  public string rules;
  public int moneyReward;
  public int experienceReward;
}

public struct MinigameChoice
{
  public MinigameConfig config;
  public int presetIndex;

  public MinigameChoice(MinigameConfig config, int presetIndex)
  {
    this.config = config;
    this.presetIndex = presetIndex;
  }
}
