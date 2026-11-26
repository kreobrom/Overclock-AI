using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Окно тренировок одной игры: сложности показываются карточками, заранее расставленными
// в сцене (ребёнок i контейнера cardsRoot = сложность i). Код ничего не создаёт —
// Show() только переписывает данные карточек: название пресета, условия и множитель бонуса,
// у закрытых сложностей включает оверлей Locked и глушит кнопку.
// Оформление задаётся на TrainingCard.prefab: дети Title, Preset, Reward и оверлей Locked.
// Победа даёт бонус к деньгам заказов на следующий день; значения — в bonusByPreset.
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

  // хост завершил игру — если окно ещё открыто, обновляем данные карточек
  private void OnFinished(MinigameResult result)
  {
    if (windowRoot != null && windowRoot.activeSelf) Show();
  }

  // открывает окно игры и переписывает данные карточек
  public void Show()
  {
    if (host == null || config == null) return;

    host.CloseCurrentGame();
    if (windowRoot != null) windowRoot.SetActive(true);

    if (!bound) Bind();

    for (int preset = 0; preset < cards.Count; preset++)
    {
      bool open = host.IsPresetOpen(config, preset);
      float bonus = preset < bonusByPreset.Length ? bonusByPreset[preset] : 0f;

      Refresh(cards[preset], preset, open, bonus);
    }
  }

  // привязка к расставленным в сцене карточкам: ребёнок i контейнера = сложность i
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

  private void Refresh(CardView card, int preset, bool open, float bonus)
  {
    MinigameCard data = config.GetCard(preset);

    if (card.title != null) card.title.text = data.presetName;
    if (card.preset != null) card.preset.text = data.rules;
    if (card.reward != null) card.reward.text = "×" + (1f + bonus).ToString("0.##");

    if (card.button == null) return;

    card.button.onClick.RemoveAllListeners();

    if (open)
    {
      card.button.interactable = true;
      if (card.locked != null) card.locked.SetActive(false);

      MinigameChoice choice = new MinigameChoice(config, preset);
      float captured = bonus;
      card.button.onClick.AddListener(() =>
      {
        if (windowRoot != null) windowRoot.SetActive(false);
        host.PlayTraining(choice, captured);
      });
    }
    else
    {
      card.button.interactable = false;
      if (card.locked != null) card.locked.SetActive(true);
    }
  }

  // ссылки на части карточки; ищутся по именам детей один раз при привязке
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
