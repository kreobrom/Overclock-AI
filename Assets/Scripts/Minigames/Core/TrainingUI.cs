using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Окно тренировок: секция на каждую открытую игру со всеми её пресетами сложности.
// Закрытые игры/сложности показываются заблокированной карточкой (lockedCardPrefab —
// плейсхолдер, оформление меняется на префабе без правок кода).
// Победа даёт бонус к деньгам заказов на следующий день; значения — в bonusByPreset.
public class TrainingUI : MonoBehaviour
{
  public MinigameHost host;
  public GameObject windowRoot;
  public RectTransform content;
  public GameObject sectionPrefab;
  public GameObject cardPrefab;
  public GameObject lockedCardPrefab;
  [Tooltip("Бонус по индексу пресета сложности: 0.05 → ×1.05; складывается за все тренировки")]
  public float[] bonusByPreset = { 0.05f, 0.1f, 0.15f };

  private void OnEnable()
  {
    if (host != null) host.MinigameFinished += OnFinished;
  }

  private void OnDisable()
  {
    if (host != null) host.MinigameFinished -= OnFinished;
  }

  // хост завершил игру — перерисовываем открытое окно
  private void OnFinished(MinigameResult result)
  {
    if (host.IsTraining || windowRoot.activeSelf) Show();
  }

  public void Show()
  {
    if (host == null) return;

    host.CloseCurrentGame();
    windowRoot.SetActive(true);
    Clear(content);

    foreach (MinigameConfig config in host.OpenGames)
    {
      GameObject section = Instantiate(sectionPrefab, content);
      string sectionName = string.IsNullOrEmpty(config.sectionName) ? config.displayName : config.sectionName;
      SetText(section.transform, "Name", sectionName);

      Transform cards = FindDeep(section.transform, "Cards");
      if (cards == null) continue;

      for (int preset = 0; preset < config.PresetCount; preset++)
      {
        bool open = host.IsPresetOpen(config, preset);
        GameObject template = open ? cardPrefab : (lockedCardPrefab != null ? lockedCardPrefab : cardPrefab);
        GameObject card = Instantiate(template, cards, false);
        if (!open) continue;

        float bonus = preset < bonusByPreset.Length ? bonusByPreset[preset] : 0f;
        SetText(card.transform, "Name", config.GetCard(preset).presetName);
        SetText(card.transform, "Multiplier", "×" + (1f + bonus).ToString("0.##"));

        Button button = card.GetComponent<Button>();
        if (button == null) button = card.GetComponentInChildren<Button>();
        if (button == null) continue;

        MinigameChoice choice = new MinigameChoice(config, preset);
        float captured = bonus;
        button.onClick.AddListener(() =>
        {
          windowRoot.SetActive(false);
          host.PlayTraining(choice, captured);
        });
      }
    }
  }

  public void Hide()
  {
    windowRoot.SetActive(false);
  }

  private static void Clear(RectTransform root)
  {
    for (int i = root.childCount - 1; i >= 0; i--)
    {
      GameObject child = root.GetChild(i).gameObject;
      child.SetActive(false);
      Destroy(child);
    }
  }

  private static void SetText(Transform root, string name, string value)
  {
    Transform target = FindDeep(root, name);
    if (target != null && target.TryGetComponent(out TMP_Text text)) text.text = value;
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
