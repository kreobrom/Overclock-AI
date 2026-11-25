using System;
using UnityEngine;

[Serializable]
public class QueensDifficulty
{
  public string id;
  public string displayName;

  [Header("Поле")]
  public int boardSize = 6;

  [Header("Награда")]
  public int moneyReward;
  public int experienceReward;
}
