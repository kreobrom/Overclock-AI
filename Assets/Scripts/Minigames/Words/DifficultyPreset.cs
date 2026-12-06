using System;
using UnityEngine;

[Serializable]
public class DifficultyPreset
{
  public string id;
  public string displayName;

  [Header("Поле")]
  public int columns;
  public int rows;

  [Header("Правила")]
  public float roundTime;
  public float wrongPenalty;
  public float refreshInterval;

  [Header("Награда")]
  public int moneyReward;
  public int experienceReward;
  [Tooltip("Сколько пользователей приводит выполненный заказ этой сложности")]
  public int usersReward = 1;
}
