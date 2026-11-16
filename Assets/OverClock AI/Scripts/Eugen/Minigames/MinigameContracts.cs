using System;

public enum MinigameResult
{
  Win,
  Lose,
  Aborted
}

public interface IMinigame
{
  void ApplyPreset(DifficultyPreset preset);
  event Action<MinigameResult> Finished;
}

public struct MinigameChoice
{
  public MinigameConfig config;
  public DifficultyPreset preset;

  public MinigameChoice(MinigameConfig config, DifficultyPreset preset)
  {
    this.config = config;
    this.preset = preset;
  }
}
