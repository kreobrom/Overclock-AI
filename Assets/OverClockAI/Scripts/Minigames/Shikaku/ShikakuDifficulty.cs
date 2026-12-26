using System;
using UnityEngine;

[Serializable]
public class ShikakuDifficulty
{
  public string id;
  public string displayName;

  [Header("Поле")]
  [Range(2, 12)] public int columns = 6;
  [Range(2, 12)] public int rows = 6;

  [Header("Награда")]
  public int moneyReward;
  public int experienceReward;
  [Tooltip("Сколько пользователей приводит выполненный заказ этой сложности")]
  public int usersReward = 1;
}
