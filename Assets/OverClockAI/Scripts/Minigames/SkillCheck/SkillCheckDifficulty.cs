using System;
using UnityEngine;

[Serializable]
public class SkillCheckDifficulty
{
  public string id;
  public string displayName;

  [Header("Правила")]
  public float checkTime;
  public int checkCount;
  public int targetPoints;

  [Header("Зоны, градусы")]
  public float threePointAngle = 30f;
  public float twoPointAngle = 45f;
  public float onePointAngle = 60f;

  [Header("Награда")]
  public int moneyReward;
  public int experienceReward;
  [Tooltip("Сколько пользователей приводит выполненный заказ этой сложности")]
  public int usersReward = 1;
}
