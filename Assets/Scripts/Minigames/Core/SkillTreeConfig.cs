using System;
using System.Collections.Generic;
using UnityEngine;

// Данные дерева навыков: узлы с позициями, ценой в XP и родителями.
// Ассет Overclock/Дерево навыков, назначается в SkillTreeUI через инспектор.
[CreateAssetMenu(fileName = "SkillTree", menuName = "Overclock/Дерево навыков")]
public class SkillTreeConfig : ScriptableObject
{
  [Serializable]
  public class NodeDef
  {
    public string id;
    public string title;
    [TextArea(1, 3)] public string hint;
    public int cost;
    public Color color;
    public Vector2 pos;
    public string[] parents = Array.Empty<string>();

    [Header("Что открывает узел")]
    [Tooltip("Мини-игры, которые станут доступны в окне задач")]
    public List<MinigameConfig> unlockGames = new List<MinigameConfig>();
    [Tooltip("Сколько дополнительных сложностей добавится всем открытым играм")]
    public int extraDifficulties;
  }

  public List<NodeDef> nodes = new List<NodeDef>();

  public NodeDef Find(string id)
  {
    for (int i = 0; i < nodes.Count; i++)
    {
      if (nodes[i] != null && nodes[i].id == id) return nodes[i];
    }

    return null;
  }
}
