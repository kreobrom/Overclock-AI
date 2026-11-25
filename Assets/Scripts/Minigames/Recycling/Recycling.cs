using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Пятая мини-игра: платформа ловит падающие блоки, ПКМ продаёт стопку.
// Красная линия проходит по верхней кромке стопки: промах ниже неё сжигает всё непроданное.
public class Recycling : MonoBehaviour, IMinigame
{
  [Header("Поле")]
  public RectTransform playArea;
  public RectTransform platform;
  public RectTransform fallingRoot;
  public RectTransform stackRoot;
  public Image line;
  public Image flash;
  public Sprite blockSprite;
  public Color blockColor;
  public Color stackColor;
  public Color missedColor;
  public Vector2 blockSize = new Vector2(200f, 100f);

  [Header("Комбо-номера")]
  [Tooltip("Цвета блоков по номеру: блок с цифрой 1 — первый цвет, дальше по кругу. Промах сбрасывает счёт на 1")]
  public Color[] comboColors;
  public Color comboTextColor;
  public float comboFontSize = 46f;

  [Header("Попапы и вспышки")]
  public Color catchPopupColor;
  public Color catchFlashColor;
  public Color burnPopupColor;
  public Color burnFlashColor;
  public float platformWidth = 280f;
  public float platformHeight = 28f;
  public float platformY = 130f;
  public int maxStack = 6;
  public int[] saleValues = { 0, 5, 10, 15, 20, 30, 40 };

  [Header("Раунд")]
  public float roundTime = 60f;
  public int targetScore = 80;
  public float fallSpeed = 300f;

  [Header("Интерфейс")]
  public TMP_Text scoreField;
  public TMP_Text timeField;
  public TMP_Text stackField;
  public RectTransform popupRoot;

  [Header("Звуки")]
  public AudioSource audioSource;
  public AudioClip catchSound;
  public AudioClip sellSound;
  public AudioClip burnSound;
  public AudioClip winSound;
  public AudioClip loseSound;

  [Header("Сцена")]
  public bool autoStart;

  public event Action<MinigameResult> Finished;

  private class FallingBlock
  {
    public RectTransform rect;
    public Image image;
    public bool missed;
    public TMP_Text label;
    public int number;
  }

  private readonly List<FallingBlock> falling = new List<FallingBlock>();
  private readonly List<Image> stackBlocks = new List<Image>();

  private int score;
  private int stackCount;
  private float timeLeft;
  private float spawnTimer;
  private float spawnInterval;
  private bool playing;
  private bool dragging;
  private float dragOffset;
  private Coroutine flashRoutine;

  private void Start()
  {
    if (autoStart && !playing) StartRound();
  }

  private void Update()
  {
    if (!playing) return;

    if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) Sell();
    if (!playing) return;

    timeLeft -= Time.deltaTime;
    if (timeLeft <= 0f)
    {
      timeLeft = 0f;
      UpdateHud();
      Lose();
      return;
    }

    UpdateFalling();
    if (!playing) return;

    spawnTimer -= Time.deltaTime;
    if (spawnTimer <= 0f)
    {
      spawnTimer += Mathf.Max(0.2f, spawnInterval);
      SpawnBlock();
    }

    UpdateHud();
    RefreshComboNumbers();
  }

  // конфиг задаёт один раунд: цель, время и скорость падения
  public void ApplyPreset(RecyclingDifficulty preset)
  {
    if (preset == null) return;

    roundTime = preset.roundTime;
    targetScore = preset.targetScore;
    fallSpeed = preset.fallSpeed;

    StartRound();
  }

  public void StartRound()
  {
    StopAllCoroutines();
    flashRoutine = null;
    Canvas.ForceUpdateCanvases();
    ClearFalling();
    ClearStack();
    ClearPopups();

    if (flash != null) flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, 0f);
    if (platform != null) platform.anchoredPosition = new Vector2(0f, platformY);

    playing = true;
    dragging = false;
    dragOffset = 0f;
    score = 0;
    stackCount = 0;
    timeLeft = Mathf.Max(1f, roundTime);

    spawnInterval = Mathf.Max(0.25f, PlayHeight * 5f / 8f / Mathf.Max(1f, fallSpeed));
    spawnTimer = spawnInterval;

    UpdateLine();
    UpdateHud();
    SpawnBlock();
  }

  public void RequestAbort()
  {
    playing = false;
    dragging = false;
    Finished?.Invoke(MinigameResult.Aborted);
  }

  public void PlatformPointerDown(Vector2 screen)
  {
    if (!playing || playArea == null || platform == null) return;
    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(playArea, screen, null, out Vector2 local)) return;

    dragOffset = platform.anchoredPosition.x - local.x;
    dragging = true;
    MovePlatform(screen);
  }

  public void PlatformPointerDrag(Vector2 screen)
  {
    if (!playing || !dragging) return;

    MovePlatform(screen);
  }

  public void PlatformPointerUp()
  {
    dragging = false;
  }

  // ПКМ: продаём всё, что лежит на платформе
  public void Sell()
  {
    if (!playing || stackCount <= 0) return;

    int points = SaleValue(stackCount);
    score += points;
    stackCount = 0;
    ClearStack();
    UpdateLine();

    ShowPopup("+" + points, catchPopupColor);
    PlaySound(sellSound);
    StartFlash(catchFlashColor);
    UpdateHud();

    if (score >= targetScore) Win();
  }

  private void MovePlatform(Vector2 screen)
  {
    if (playArea == null || platform == null) return;
    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(playArea, screen, null, out Vector2 local)) return;

    float limit = Mathf.Max(0f, PlayWidth * 0.5f - platformWidth * 0.5f - 30f);
    float x = Mathf.Clamp(local.x + dragOffset, -limit, limit);

    platform.anchoredPosition = new Vector2(x, platformY);
  }

  private void UpdateFalling()
  {
    float lineY = LineY();

    for (int i = falling.Count - 1; i >= 0; i--)
    {
      FallingBlock block = falling[i];
      block.rect.anchoredPosition += Vector2.down * (fallSpeed * Time.deltaTime);

      if (!block.missed)
      {
        float bottom = block.rect.anchoredPosition.y - blockSize.y * 0.5f;

        if (bottom <= lineY)
        {
          if (Mathf.Abs(block.rect.anchoredPosition.x - platform.anchoredPosition.x) <= platformWidth * 0.5f)
          {
            Catch(block);
            falling.RemoveAt(i);
            if (!playing) return;
            continue;
          }

          Miss(block);
        }
      }

      if (block.rect.anchoredPosition.y + blockSize.y * 0.5f < 0f)
      {
        RemoveFalling(i);
      }
    }
  }

  private void Catch(FallingBlock block)
  {
    block.rect.gameObject.SetActive(false);
    Destroy(block.rect.gameObject);
    PlaySound(catchSound);

    stackCount = Mathf.Min(stackCount + 1, maxStack);
    AddStackBlock(block.number, block.image.color);
    UpdateLine();

    // седьмой блок продаётся автоматически
    if (stackCount >= maxStack) Sell();
  }

  private void Miss(FallingBlock block)
  {
    block.missed = true;
    block.image.color = missedColor;

    if (stackCount <= 0) return;

    stackCount = 0;
    ClearStack();
    UpdateLine();

    ShowPopup("СГОРЕЛО", burnPopupColor);
    PlaySound(burnSound);
    StartFlash(burnFlashColor);
    UpdateHud();
  }

  private void RemoveFalling(int index)
  {
    FallingBlock block = falling[index];
    block.rect.gameObject.SetActive(false);
    Destroy(block.rect.gameObject);
    falling.RemoveAt(index);
  }

  private void SpawnBlock()
  {
    if (!playing || fallingRoot == null) return;

    float width = PlayWidth;
    float margin = blockSize.x * 0.5f + 30f;
    float minX = -width * 0.5f + margin;
    float maxX = width * 0.5f - margin;
    if (maxX < minX) maxX = minX;

    GameObject go = new GameObject("Block", typeof(RectTransform), typeof(Image));
    go.transform.SetParent(fallingRoot, false);

    RectTransform rect = (RectTransform)go.transform;
    rect.anchorMin = new Vector2(0.5f, 0f);
    rect.anchorMax = new Vector2(0.5f, 0f);
    rect.pivot = new Vector2(0.5f, 0.5f);
    rect.sizeDelta = blockSize;
    rect.anchoredPosition = new Vector2(UnityEngine.Random.Range(minX, maxX), PlayHeight - PlayHeight / 16f);

    // предварительный номер: сколько блоков уже летит без промаха + текущая стопка
    int pending = 0;
    for (int i = 0; i < falling.Count; i++)
    {
      if (!falling[i].missed) pending++;
    }

    int number = stackCount + pending + 1;
    Color color = comboColors != null && comboColors.Length > 0
      ? comboColors[(number - 1) % comboColors.Length]
      : blockColor;

    Image image = go.GetComponent<Image>();
    image.sprite = blockSprite;
    image.color = color;
    image.preserveAspect = false;
    image.raycastTarget = false;

    TMP_Text label = CreateBlockLabel(rect, number);
    falling.Add(new FallingBlock { rect = rect, image = image, missed = false, label = label, number = number });
  }

  // честные номера: каждый летящий блок показывает свою реальную будущую ступень стопки.
  // поимка, продажа и сгорание мгновенно сдвигают номера и цвета у всех, кто ещё в воздухе
  private void RefreshComboNumbers()
  {
    int next = stackCount + 1;

    for (int i = 0; i < falling.Count; i++)
    {
      FallingBlock block = falling[i];
      if (block == null || block.missed || block.label == null) continue;

      Color color = comboColors != null && comboColors.Length > 0
        ? comboColors[(next - 1) % comboColors.Length]
        : blockColor;

      block.number = next;
      block.label.text = next.ToString();
      block.image.color = color;
      next++;
    }
  }

  // цифра серии на падающем блоке
  private TMP_Text CreateBlockLabel(RectTransform parent, int number)
  {
    GameObject go = new GameObject("Number", typeof(RectTransform));
    RectTransform rect = go.GetComponent<RectTransform>();
    rect.SetParent(parent, false);
    rect.anchorMin = Vector2.zero;
    rect.anchorMax = Vector2.one;
    rect.offsetMin = Vector2.zero;
    rect.offsetMax = Vector2.zero;

    TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
    text.font = TMP_Settings.defaultFontAsset;
    text.fontSize = comboFontSize;
    text.color = comboTextColor;
    text.alignment = TextAlignmentOptions.Center;
    text.fontStyle = FontStyles.Bold;
    text.text = number.ToString();
    text.raycastTarget = false;
    return text;
  }

  private void AddStackBlock(int number, Color color)
  {
    if (stackRoot == null) return;

    int index = stackBlocks.Count;

    GameObject go = new GameObject("StackBlock_" + index, typeof(RectTransform), typeof(Image));
    go.transform.SetParent(stackRoot, false);

    RectTransform rect = (RectTransform)go.transform;
    rect.anchorMin = new Vector2(0.5f, 0.5f);
    rect.anchorMax = new Vector2(0.5f, 0.5f);
    rect.pivot = new Vector2(0.5f, 0.5f);
    rect.sizeDelta = blockSize;
    rect.anchoredPosition = new Vector2(0f, platformHeight * 0.5f + index * blockSize.y + blockSize.y * 0.5f);

    Image image = go.GetComponent<Image>();
    image.sprite = blockSprite;
    image.color = color;
    image.preserveAspect = false;
    image.raycastTarget = false;

    CreateBlockLabel(rect, number);

    stackBlocks.Add(image);
  }

  private void ClearFalling()
  {
    for (int i = 0; i < falling.Count; i++)
    {
      if (falling[i].rect == null) continue;

      falling[i].rect.gameObject.SetActive(false);
      Destroy(falling[i].rect.gameObject);
    }

    falling.Clear();
  }

  private void ClearStack()
  {
    for (int i = 0; i < stackBlocks.Count; i++)
    {
      if (stackBlocks[i] == null) continue;

      stackBlocks[i].gameObject.SetActive(false);
      Destroy(stackBlocks[i].gameObject);
    }

    stackBlocks.Clear();
  }

  private void ClearPopups()
  {
    if (popupRoot == null) return;

    for (int i = popupRoot.childCount - 1; i >= 0; i--)
    {
      GameObject child = popupRoot.GetChild(i).gameObject;
      child.SetActive(false);
      Destroy(child);
    }
  }

  private void UpdateLine()
  {
    if (line == null) return;

    if (stackCount <= 0)
    {
      line.enabled = false;
      return;
    }

    line.enabled = true;
    line.rectTransform.sizeDelta = new Vector2(PlayWidth + 200f, 4f);
    line.rectTransform.anchoredPosition = new Vector2(0f, LineY());
  }

  private float LineY()
  {
    if (platform == null) return 0f;

    return platform.anchoredPosition.y + platformHeight * 0.5f + stackCount * blockSize.y;
  }

  private int SaleValue(int count)
  {
    if (saleValues == null || saleValues.Length == 0) return count;
    if (count <= 0) return 0;
    if (count >= saleValues.Length) return saleValues[saleValues.Length - 1];

    return saleValues[count];
  }

  private void UpdateHud()
  {
    if (scoreField != null) scoreField.text = "Очки " + score + " / " + targetScore;
    if (timeField != null) timeField.text = Mathf.CeilToInt(Mathf.Max(0f, timeLeft)) + " с";
    if (stackField != null)
      stackField.text = "На платформе " + stackCount + " / " + maxStack + "   ·   Продажа +" + SaleValue(stackCount);
  }

  private void Win()
  {
    if (!playing) return;

    playing = false;
    dragging = false;
    PlaySound(winSound);
    UpdateHud();
    Finished?.Invoke(MinigameResult.Win);
  }

  private void Lose()
  {
    if (!playing) return;

    playing = false;
    dragging = false;
    PlaySound(loseSound);
    Finished?.Invoke(MinigameResult.Lose);
  }

  private void ShowPopup(string text, Color color)
  {
    if (popupRoot == null) return;

    GameObject go = new GameObject("Popup", typeof(RectTransform));
    go.transform.SetParent(popupRoot, false);

    RectTransform rect = (RectTransform)go.transform;
    rect.anchorMin = new Vector2(1f, 0.5f);
    rect.anchorMax = new Vector2(1f, 0.5f);
    rect.pivot = new Vector2(1f, 0.5f);
    rect.anchoredPosition = new Vector2(-90f, 60f);
    rect.sizeDelta = new Vector2(460f, 90f);

    TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
    label.font = TMP_Settings.defaultFontAsset;
    label.fontSize = 54f;
    label.fontStyle = FontStyles.Bold;
    label.alignment = TextAlignmentOptions.Right;
    label.color = color;
    label.text = text;
    label.raycastTarget = false;

    StartCoroutine(PopupRoutine(rect, label, color));
  }

  private IEnumerator PopupRoutine(RectTransform rect, TMP_Text label, Color color)
  {
    Vector2 start = rect.anchoredPosition;
    const float duration = 0.9f;
    float time = 0f;

    while (time < duration && rect != null)
    {
      time += Time.deltaTime;
      float k = Mathf.Clamp01(time / duration);

      rect.anchoredPosition = start + Vector2.up * (80f * k);

      Color faded = color;
      faded.a = 1f - k;
      label.color = faded;

      yield return null;
    }

    if (rect != null) Destroy(rect.gameObject);
  }

  private void StartFlash(Color color)
  {
    if (flash == null) return;

    if (flashRoutine != null) StopCoroutine(flashRoutine);
    flashRoutine = StartCoroutine(FlashRoutine(color));
  }

  private IEnumerator FlashRoutine(Color color)
  {
    const float duration = 0.28f;
    float time = 0f;

    while (time < duration)
    {
      time += Time.deltaTime;
      float k = Mathf.Clamp01(time / duration);

      Color faded = color;
      faded.a = Mathf.Lerp(color.a, 0f, k);
      flash.color = faded;

      yield return null;
    }

    flash.color = new Color(color.r, color.g, color.b, 0f);
    flashRoutine = null;
  }

  private void PlaySound(AudioClip clip)
  {
    if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
  }

  private float PlayWidth => playArea != null && playArea.rect.width > 1f ? playArea.rect.width : 1920f;
  private float PlayHeight => playArea != null && playArea.rect.height > 1f ? playArea.rect.height : 1080f;
}
