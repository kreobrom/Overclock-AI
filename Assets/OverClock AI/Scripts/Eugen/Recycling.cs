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
  public Color blockColor = new Color(0.36f, 0.86f, 0.56f, 1f);
  public Color stackColor = new Color(0.9f, 0.95f, 1f, 1f);
  public Color missedColor = new Color(0.9f, 0.3f, 0.3f, 1f);
  public Vector2 blockSize = new Vector2(200f, 100f);
  public float platformWidth = 280f;
  public float platformHeight = 28f;
  public float platformY = 130f;
  public int maxStack = 7;
  public int[] saleValues = { 0, 1, 2, 6, 10, 15, 22, 30 };

  [Header("Раунд")]
  public float roundTime = 60f;
  public int targetScore = 80;
  public float fallSpeed = 300f;
  public int moneyReward;
  public int experienceReward;

  [Header("Интерфейс")]
  public TMP_Text scoreField;
  public TMP_Text timeField;
  public TMP_Text stackField;
  public GameObject resultRoot;
  public TMP_Text resultField;
  public Button restartButton;
  public Button exitButton;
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
  }

  private readonly List<FallingBlock> falling = new List<FallingBlock>();
  private readonly List<Image> stackBlocks = new List<Image>();

  private int score;
  private int stackCount;
  private int rewardMoney;
  private int rewardExperience;
  private float timeLeft;
  private float spawnTimer;
  private float spawnInterval;
  private bool playing;
  private bool dragging;
  private bool rewarded;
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
  }

  // конфиг задаёт один раунд: цель, время и скорость падения
  public void ApplyPreset(RecyclingDifficulty preset)
  {
    if (preset == null) return;

    roundTime = preset.roundTime;
    targetScore = preset.targetScore;
    fallSpeed = preset.fallSpeed;
    moneyReward = preset.moneyReward;
    experienceReward = preset.experienceReward;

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

    if (resultRoot != null) resultRoot.SetActive(false);
    if (flash != null) flash.color = new Color(flash.color.r, flash.color.g, flash.color.b, 0f);
    if (platform != null) platform.anchoredPosition = new Vector2(0f, platformY);

    playing = true;
    dragging = false;
    dragOffset = 0f;
    rewarded = false;
    score = 0;
    stackCount = 0;
    rewardMoney = moneyReward;
    rewardExperience = experienceReward;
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

    ShowPopup("+" + points, new Color(0.45f, 1f, 0.58f, 1f));
    PlaySound(sellSound);
    StartFlash(new Color(0.3f, 1f, 0.45f, 0.14f));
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
    AddStackBlock();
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

    ShowPopup("СГОРЕЛО", new Color(1f, 0.36f, 0.36f, 1f));
    PlaySound(burnSound);
    StartFlash(new Color(1f, 0.2f, 0.2f, 0.16f));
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

    Image image = go.GetComponent<Image>();
    image.sprite = blockSprite;
    image.color = blockColor;
    image.preserveAspect = false;
    image.raycastTarget = false;

    falling.Add(new FallingBlock { rect = rect, image = image, missed = false });
  }

  private void AddStackBlock()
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
    image.color = stackColor;
    image.preserveAspect = false;
    image.raycastTarget = false;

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
    if (scoreField != null) scoreField.text = "ОЧКИ " + score + " / " + targetScore;
    if (timeField != null) timeField.text = Mathf.CeilToInt(Mathf.Max(0f, timeLeft)) + " С";
    if (stackField != null)
      stackField.text = "НА ПЛАТФОРМЕ " + stackCount + " / " + maxStack + "   ·   ПРОДАЖА +" + SaleValue(stackCount);
  }

  private void Win()
  {
    if (!playing) return;

    playing = false;
    dragging = false;
    Award();
    ShowResult(true);
    PlaySound(winSound);
    UpdateHud();
    Finished?.Invoke(MinigameResult.Win);
  }

  private void Lose()
  {
    if (!playing) return;

    playing = false;
    dragging = false;
    ShowResult(false);
    PlaySound(loseSound);
    Finished?.Invoke(MinigameResult.Lose);
  }

  private void ShowResult(bool win)
  {
    if (resultRoot == null) return;

    resultRoot.SetActive(true);
    if (resultField == null) return;

    string text = win ? "ПОБЕДА" : "ВРЕМЯ ВЫШЛО";
    text += "\n" + score + " / " + targetScore + " ОЧКОВ";

    if (win && (rewardMoney > 0 || rewardExperience > 0))
      text += "\n+" + rewardMoney + " МОНЕТ   ·   +" + rewardExperience + " XP";

    resultField.text = text;
  }

  // награда из пресета выдаётся один раз за победу
  private void Award()
  {
    if (rewarded) return;
    rewarded = true;

    if (rewardMoney <= 0 && rewardExperience <= 0) return;

    Resourses resources = UnityEngine.Object.FindAnyObjectByType<Resourses>(FindObjectsInactive.Include);
    if (resources == null) return;

    resources.Money += rewardMoney;
    resources.XP += rewardExperience;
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
