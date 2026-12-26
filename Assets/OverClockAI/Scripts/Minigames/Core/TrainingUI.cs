using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TrainingUI : MonoBehaviour
{
  public MinigameHost host;

  [Header("Окно этой игры")]
  [Tooltip("Окно игры (например WindowWords); Show() включает его сам")]
  public GameObject windowRoot;
  [Tooltip("Конфиг игры, чьи сложности показываем в этом окне")]
  public MinigameConfig config;
  [Tooltip("Контейнер с расставленными в сцене карточками сложностей")]
  public RectTransform cardsRoot;

  [Tooltip("Бонус по индексу пресета сложности: 0.05 → ×1.05; складывается за все тренировки")]
  public float[] bonusByPreset = { 0.05f, 0.1f, 0.15f };

  private readonly List<CardView> cards = new List<CardView>();
  private bool bound;

  private void OnEnable()
  {
    if (host != null) host.MinigameFinished += OnFinished;
  }

  private void OnDisable()
  {
    if (host != null) host.MinigameFinished -= OnFinished;
  }

  private void OnFinished(MinigameResult result)
  {
    if (windowRoot != null && windowRoot.activeSelf) Show();
  }

  public void Show()
  {
    if (host == null || config == null) return;

    host.CloseCurrentGame();
    if (windowRoot != null) windowRoot.SetActive(true);

    if (!bound) Bind();

    // в последний день недели тренировка не запускается
    bool lastDay = IsLastDay();

    for (int preset = 0; preset < cards.Count; preset++)
    {
      bool open = host.IsPresetOpen(config, preset);
      float bonus = preset < bonusByPreset.Length ? bonusByPreset[preset] : 0f;

      Refresh(cards[preset], preset, open, lastDay, bonus);
    }
  }

  private bool IsLastDay()
  {
    Resourses res = host != null ? host.resourses : null;
    return res != null && res.Day >= res.DaysPerWeek;
  }

  private void Bind()
  {
    bound = true;
    cards.Clear();

    if (cardsRoot == null)
    {
      Debug.LogWarning("TrainingUI: cardsRoot не назначен — карточки сложностей не заполняются", this);
      return;
    }

    for (int i = 0; i < cardsRoot.childCount; i++)
      cards.Add(new CardView(cardsRoot.GetChild(i).gameObject));
  }

  private void Refresh(CardView card, int preset, bool open, bool lastDay, float bonus)
  {
    MinigameCard data = config.GetCard(preset);

    if (card.title != null) card.title.text = data.presetName;
    if (card.preset != null) card.preset.text = data.rules;
    if (card.reward != null) card.reward.text = "×" + (1f + bonus).ToString("0.##");

    if (card.button == null) return;

    card.button.onClick.RemoveAllListeners();

    bool playable = open && !lastDay;
    card.button.interactable = playable;
    if (card.locked != null) card.locked.SetActive(!open);

    if (!playable) return;

    MinigameChoice choice = new MinigameChoice(config, preset);
    float captured = bonus;
    card.button.onClick.AddListener(() =>
    {
      if (windowRoot != null) windowRoot.SetActive(false);
      host.PlayTraining(choice, captured);
    });
  }

  // ссылки на части карточки (ищутся по именам дочерних объектов)
  private class CardView
  {
    public readonly GameObject root;
    public readonly Button button;
    public readonly TMP_Text title;
    public readonly TMP_Text preset;
    public readonly TMP_Text reward;
    public readonly GameObject locked;

    public CardView(GameObject instance)
    {
      root = instance;

      button = instance.GetComponent<Button>();
      if (button == null) button = instance.GetComponentInChildren<Button>(true);

      title = FindText(instance.transform, "Title");
      preset = FindText(instance.transform, "Preset");
      reward = FindText(instance.transform, "Reward");

      Transform overlay = FindDeep(instance.transform, "Locked");
      locked = overlay != null ? overlay.gameObject : null;
    }

    private static TMP_Text FindText(Transform root, string name)
    {
      Transform target = FindDeep(root, name);
      return target != null && target.TryGetComponent(out TMP_Text text) ? text : null;
    }

    private static Transform FindDeep(Transform root, string name)
    {
      for (int i = 0; i < root.childCount; i++)
      {
        Transform child = root.GetChild(i);
        if (child.name == name) return child;

        Transform found = FindDeep(child, name);
        if (found != null) return found;
      }
      return null;
    }
  }
}
