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

public struct MinigameCard
{
  public string presetName;
  public string field;
  public string rules;
  public int moneyReward;
  public int experienceReward;
  public int usersReward;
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
