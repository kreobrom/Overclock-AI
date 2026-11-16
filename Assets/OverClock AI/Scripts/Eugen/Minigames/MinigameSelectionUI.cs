using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Окно выбора задачи: карточки собираются в рантайме, поэтому новая сложность в конфиге сразу попадает в окно
public class MinigameSelectionUI : MonoBehaviour
{
  public GameObject windowRoot;
  public RectTransform cardsRoot;
  public TMP_Text titleText;

  public string title = "ВЫБЕРИ ЗАДАЧУ";
  public TMP_FontAsset font;

  [Header("Карточки")]
  public Vector2 cardSize = new Vector2(300f, 420f);
  public float cardSpacing = 40f;

  [Header("Цвета")]
  public Color cardColor = new Color(0.11f, 0.13f, 0.18f, 1f);
  public Color cardHighlight = new Color(0.18f, 0.23f, 0.32f, 1f);
  public Color cardPressed = new Color(0.09f, 0.35f, 0.7f, 1f);
  public Color gameNameColor = new Color(0.62f, 0.68f, 0.76f, 1f);
  public Color difficultyColor = new Color(0.95f, 0.96f, 0.98f, 1f);
  public Color accentColor = new Color(0.35f, 0.65f, 1f, 1f);
  public Color metaColor = new Color(0.72f, 0.76f, 0.82f, 1f);
  public Color rewardColor = new Color(0.55f, 0.85f, 0.62f, 1f);

  [Header("Шрифты")]
  public float gameFontSize = 18f;
  public float difficultyFontSize = 34f;
  public float fieldFontSize = 24f;
  public float metaFontSize = 18f;
  public float rewardFontSize = 17f;

  private Action<MinigameChoice> onPicked;

  public void Show(IList<MinigameChoice> choices, Action<MinigameChoice> picked)
  {
    onPicked = picked;
    windowRoot.SetActive(true);
    titleText.text = title;
    Rebuild(choices);
  }

  public void Hide()
  {
    onPicked = null;
    windowRoot.SetActive(false);
  }

  private void Rebuild(IList<MinigameChoice> choices)
  {
    // старые карточки прячем сразу, иначе они висят кадр рядом с новыми
    for (int i = cardsRoot.childCount - 1; i >= 0; i--)
    {
      GameObject card = cardsRoot.GetChild(i).gameObject;
      card.SetActive(false);
      Destroy(card);
    }

    HorizontalLayoutGroup layout = cardsRoot.GetComponent<HorizontalLayoutGroup>();
    layout.spacing = cardSpacing;
    layout.childAlignment = TextAnchor.MiddleCenter;
    layout.childControlWidth = false;
    layout.childControlHeight = false;
    layout.childForceExpandWidth = false;
    layout.childForceExpandHeight = false;

    for (int i = 0; i < choices.Count; i++)
    {
      CreateCard(choices[i], i);
    }
  }

  private void CreateCard(MinigameChoice choice, int index)
  {
    GameObject card = new GameObject("Card_" + index, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
    card.transform.SetParent(cardsRoot, false);

    RectTransform rect = card.GetComponent<RectTransform>();
    rect.sizeDelta = cardSize;

    LayoutElement element = card.GetComponent<LayoutElement>();
    element.preferredWidth = cardSize.x;
    element.preferredHeight = cardSize.y;

    Image background = card.GetComponent<Image>();
    Button button = card.GetComponent<Button>();
    button.targetGraphic = background;

    ColorBlock colors = button.colors;
    colors.normalColor = cardColor;
    colors.highlightedColor = cardHighlight;
    colors.selectedColor = cardHighlight;
    colors.pressedColor = cardPressed;
    colors.disabledColor = cardColor;
    colors.fadeDuration = 0.08f;
    button.colors = colors;

    TMP_Text gameName = CreateText(card.transform, "GameName", 22f, 24f, gameFontSize, gameNameColor);
    gameName.text = choice.config.displayName.ToUpper();

    TMP_Text difficulty = CreateText(card.transform, "Difficulty", 86f, 64f, difficultyFontSize, difficultyColor);
    difficulty.fontStyle = FontStyles.Bold;
    difficulty.text = choice.preset.displayName;

    TMP_Text field = CreateText(card.transform, "Field", 178f, 40f, fieldFontSize, accentColor);
    field.text = choice.preset.columns + " × " + choice.preset.rows;

    TMP_Text rules = CreateText(card.transform, "Rules", 236f, 60f, metaFontSize, metaColor);
    rules.text = Mathf.RoundToInt(choice.preset.roundTime) + " с   ·   штраф " + Mathf.RoundToInt(choice.preset.wrongPenalty);

    TMP_Text reward = CreateText(card.transform, "Reward", 296f, 28f, rewardFontSize, rewardColor);
    reward.text = "+" + choice.preset.moneyReward + " монет   ·   +" + choice.preset.experienceReward + " XP";

    TMP_Text hint = CreateText(card.transform, "Hint", cardSize.y - 54f, 26f, 16f, metaColor);
    hint.text = "НАЧАТЬ";

    CreateStripe(card.transform);

    button.onClick.AddListener(delegate { onPicked(choice); });
  }

  private void CreateStripe(Transform parent)
  {
    GameObject stripe = new GameObject("Accent", typeof(RectTransform), typeof(Image));
    stripe.transform.SetParent(parent, false);

    RectTransform rect = stripe.GetComponent<RectTransform>();
    rect.anchorMin = new Vector2(0f, 1f);
    rect.anchorMax = new Vector2(1f, 1f);
    rect.pivot = new Vector2(0.5f, 1f);
    rect.offsetMin = new Vector2(24f, 0f);
    rect.offsetMax = new Vector2(-24f, 0f);
    rect.sizeDelta = new Vector2(rect.sizeDelta.x, 3f);
    rect.anchoredPosition = new Vector2(0f, -64f);

    Image image = stripe.GetComponent<Image>();
    image.color = accentColor;
    image.raycastTarget = false;
  }

  private TMP_Text CreateText(Transform parent, string name, float top, float height, float fontSize, Color color)
  {
    GameObject go = new GameObject(name, typeof(RectTransform));
    go.transform.SetParent(parent, false);

    RectTransform rect = go.GetComponent<RectTransform>();
    rect.anchorMin = new Vector2(0f, 1f);
    rect.anchorMax = new Vector2(1f, 1f);
    rect.pivot = new Vector2(0.5f, 1f);
    rect.offsetMin = new Vector2(18f, 0f);
    rect.offsetMax = new Vector2(-18f, 0f);
    rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
    rect.anchoredPosition = new Vector2(0f, -top);

    TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
    text.font = font != null ? font : TMP_Settings.defaultFontAsset;
    text.fontSize = fontSize;
    text.color = color;
    text.alignment = TextAlignmentOptions.Center;
    text.raycastTarget = false;

    return text;
  }
}
