using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Дерево навыков: узлы — заранее расставленные на сцене дети объекта Tree,
// имена детей совпадают с id узлов в SkillTreeConfig. Стрелки между узлами расставлены на сцене вручную.
// Состояния: закрыт (серый) -> доступен (все родители изучены, цветной) -> изучен (цветной).
// Разблокировка тратит XP из Resourses и сообщает MinigameHost, что открыть.
public class SkillTreeUI : MonoBehaviour
{
  [Header("Данные")]
  public SkillTreeConfig config;

  [Header("Экономика")]
  public Resourses resourses;

  [Header("Вид узлов")]
  [Tooltip("Оттенок значка, пока узел закрыт")]
  public Color lockedTint;

  [Header("Награда узла")]
  [Tooltip("Хост, которому узел сообщает об открытии игр и сложностей")]
  public MinigameHost host;

  [Header("Звук")]
  public AudioSource sfx;
  public AudioClip uiClick;
  public AudioClip mistake;
  public AudioClip correct;

  private readonly Dictionary<string, bool> unlocked = new Dictionary<string, bool>();
  private readonly Dictionary<string, RectTransform> nodes = new Dictionary<string, RectTransform>();
  private readonly Dictionary<string, List<Image>> nodeImages = new Dictionary<string, List<Image>>();

  private bool built;

  private void OnEnable()
  {
    // окно неактивно до первого открытия, поэтому привязываемся здесь, а не в Start
    if (!built && config != null) Bind();
    else Refresh();
  }

  // Привязка к расставленным на сцене значкам: имя ребёнка = id узла из конфига
  public void Bind()
  {
    built = true;

    for (int i = 0; i < config.nodes.Count; i++)
    {
      SkillTreeConfig.NodeDef def = config.nodes[i];
      if (def == null || string.IsNullOrEmpty(def.id)) continue;

      Transform child = transform.Find(def.id);
      if (child == null)
      {
        Debug.LogWarning("SkillTreeUI: не найден узел '" + def.id + "' среди детей " + name);
        continue;
      }

      // узел без родителей — корень, открыт сразу
      if (def.parents == null || def.parents.Length == 0) unlocked[def.id] = true;

      nodes[def.id] = child.GetComponent<RectTransform>();
      nodeImages[def.id] = new List<Image>(child.GetComponentsInChildren<Image>(true));

      Button button = child.GetComponent<Button>();
      if (button == null) button = child.gameObject.AddComponent<Button>();
      button.onClick.RemoveAllListeners();
      string captured = def.id;
      button.onClick.AddListener(delegate { OnNodeClicked(captured); });
    }

    Refresh();
  }

  private void Refresh()
  {
    for (int i = 0; i < config.nodes.Count; i++)
    {
      SkillTreeConfig.NodeDef def = config.nodes[i];
      if (def == null || !nodes.ContainsKey(def.id)) continue;

      bool isUnlocked = IsUnlocked(def.id);
      bool isAvailable = !isUnlocked && ParentsDone(def.id);

      // закрыт — серый значок, доступен/изучен — цветной
      Color tint = isUnlocked || isAvailable ? Color.white : lockedTint;
      List<Image> images = nodeImages[def.id];
      for (int img = 0; img < images.Count; img++) images[img].color = tint;
    }
  }

  private void OnNodeClicked(string id)
  {
    PlaySound(uiClick);
    TryUnlock(id);
  }

  public void TryUnlock(string id)
  {
    SkillTreeConfig.NodeDef def = config.Find(id);
    if (def == null || IsUnlocked(id)) return;

    if (!ParentsDone(id))
    {
      PlaySound(mistake);
      return;
    }

    int cost = Mathf.Max(0, def.cost);
    if (resourses == null || resourses.XP < cost)
    {
      PlaySound(mistake);
      return;
    }

    resourses.XP -= cost;
    unlocked[id] = true;

    // сообщаем хосту, что открывает этот узел
    if (host != null)
    {
      for (int i = 0; i < def.unlockGames.Count; i++) host.OpenGame(def.unlockGames[i]);
      if (def.extraDifficulties > 0) host.AddDifficulties(def.extraDifficulties);
    }

    PlaySound(correct);
    Refresh();
  }

  private void PlaySound(AudioClip clip)
  {
    if (sfx != null && clip != null) sfx.PlayOneShot(clip);
  }

  private bool IsUnlocked(string id)
  {
    return unlocked.TryGetValue(id, out bool value) && value;
  }

  private bool ParentsDone(string id)
  {
    SkillTreeConfig.NodeDef def = config.Find(id);
    if (def == null || def.parents == null || def.parents.Length == 0) return false;

    for (int i = 0; i < def.parents.Length; i++)
    {
      if (!IsUnlocked(def.parents[i])) return false;
    }

    return true;
  }
}
