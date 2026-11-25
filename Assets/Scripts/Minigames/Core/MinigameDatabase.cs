using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Overclock/Каталог мини-игр", fileName = "MinigameDatabase")]
public class MinigameDatabase : ScriptableObject
{
  public List<MinigameConfig> configs = new List<MinigameConfig>();
}
