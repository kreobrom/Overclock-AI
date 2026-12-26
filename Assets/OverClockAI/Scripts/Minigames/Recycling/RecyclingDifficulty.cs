using System;
using UnityEngine;

[Serializable]
public class RecyclingDifficulty
{
  public string id;
  public string displayName;

  [Header("Раунд")]
  public float roundTime = 60f;
  public int targetScore = 80;

  [Header("Блоки")]
  public float fallSpeed = 300f;

  [Header("Награда")]
  public int moneyReward;
  public int experienceReward;
  [Tooltip("Сколько пользователей приводит выполненный заказ этой сложности")]
  public int usersReward = 1;
}
