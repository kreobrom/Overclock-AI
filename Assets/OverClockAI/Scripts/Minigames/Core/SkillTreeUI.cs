using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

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

    [Header("Описание узла")]
    [Tooltip("Окно описания узла по центру экрана: заранее выключенный инстанс префаба. Клик по узлу включает его и переписывает данные")]
    public GameObject infoWindow;
    [Tooltip("Название узла — имя объекта, по которому кликнули")]
    public TMP_Text infoTitle;
    [Tooltip("Цена узла в XP")]
    public TMP_Text infoCost;
    [Tooltip("Что даёт узел: игры и дополнительные сложности")]
    public TMP_Text infoUnlocks;
    [Tooltip("Кнопка покупки; обработчик вешает код, назначать в инспекторе не нужно")]
    public Button infoBuy;

    private string selectedNode;
    private bool infoWired;

    private readonly Dictionary<string, bool> unlocked = new Dictionary<string, bool>();
    private readonly Dictionary<string, RectTransform> nodes = new Dictionary<string, RectTransform>();
    private readonly Dictionary<string, List<Image>> nodeImages = new Dictionary<string, List<Image>>();

    private bool built;

    private XPServices _xpServices;

    [Inject]
    private void Construct(XPServices xpServices)
    {
        _xpServices = xpServices;
    }


  private void OnEnable()
  {
    if (!built && config != null) Bind();
    else Refresh();
  }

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

      if (def.parents == null || def.parents.Length == 0) unlocked[def.id] = true;

      nodes[def.id] = child.GetComponent<RectTransform>();
      nodeImages[def.id] = new List<Image>(child.GetComponentsInChildren<Image>(true));

      Button button = child.GetComponent<Button>();
      if (button == null) button = child.gameObject.AddComponent<Button>();
      button.onClick.RemoveAllListeners();
      string captured = def.id;
      button.onClick.AddListener(delegate { OnNodeClicked(captured); });
    }

    WireInfoButton();
    Refresh();
  }

  // кнопка покупки одна на все узлы
  private void WireInfoButton()
  {
    if (infoWired) return;
    infoWired = true;

    if (infoBuy != null)
    {
      infoBuy.onClick.RemoveAllListeners();
      infoBuy.onClick.AddListener(delegate { BuySelected(selectedNode); });
    }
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
    ShowNodeInfo(id);
  }

  //карточка(описание) узла
  public void ShowNodeInfo(string id)
  {
    SkillTreeConfig.NodeDef def = config.Find(id);
    if (def == null) return;

    selectedNode = id;

    bool isUnlocked = IsUnlocked(id);
    bool parentsDone = ParentsDone(id);
    int cost = Mathf.Max(0, def.cost);

    if (infoTitle != null) infoTitle.text = id;

    if (infoCost != null)
    {
      if (isUnlocked) infoCost.text = "Изучено";
      else if (!parentsDone) infoCost.text = "Закрыто";
      else infoCost.text = cost + " XP";
    }

    if (infoUnlocks != null) infoUnlocks.text = UnlocksText(def);

    if (infoBuy != null)
    {
      bool canBuy = !isUnlocked && parentsDone && resourses != null && resourses.XP >= cost;
      infoBuy.interactable = canBuy;
    }

    if (infoWindow != null) infoWindow.SetActive(true);
  }

  private void BuySelected(string id)
  {
    PlaySound(uiClick);

    if (TryUnlock(id)) CloseNodeInfo();
  }

  public void CloseNodeInfo()
  {
    if (infoWindow != null) infoWindow.SetActive(false);
  }

  public bool TryUnlock(string id)
  {
    SkillTreeConfig.NodeDef def = config.Find(id);
    if (def == null || IsUnlocked(id)) return false;

    if (!ParentsDone(id))
    {
      PlaySound(mistake);
      return false;
    }

    int cost = Mathf.Max(0, def.cost);
    if (!_xpServices.TrySpendXP(cost))
    {
      PlaySound(mistake);
      return false;
    }

    unlocked[id] = true;

    if (host != null)
    {
      for (int i = 0; i < def.unlockGames.Count; i++) host.OpenGame(def.unlockGames[i]);
      if (def.extraDifficulties > 0) host.AddDifficulties(def.extraDifficulties);
    }

    PlaySound(correct);
    Refresh();
    return true;
  }

  private static string UnlocksText(SkillTreeConfig.NodeDef def)
  {
    List<string> parts = new List<string>();

    for (int i = 0; i < def.unlockGames.Count; i++)
    {
      MinigameConfig game = def.unlockGames[i];
      if (game != null) parts.Add(game.displayName);
    }

    if (def.extraDifficulties > 0) parts.Add("+" + def.extraDifficulties + " сложностей всем играм");

    return parts.Count > 0 ? string.Join("\n", parts) : "";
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
