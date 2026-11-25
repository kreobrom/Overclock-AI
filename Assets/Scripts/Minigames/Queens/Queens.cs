using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Queens : MonoBehaviour, IMinigame
{
  [Header("Поле")]
  public RectTransform boardRoot;
  public Sprite cellSprite;
  public Sprite markerSprite;
  public Sprite crossSprite;
  // белая подложка фишки; спрайт назначается на префабе
  public Sprite chipSprite;
  public float boardSize = 700f;
  public float gap = 6f;

  [Header("Сложность")]
  public int startSize = 6;

  [Header("Интерфейс")]
  public TMP_Text marksField;

  [Header("Сцена")]
  public bool autoStart;

  [Header("Звук")]
  public AudioSource sfx;
  public AudioClip correct1;
  public AudioClip correct2;
  public AudioClip correct3;
  public AudioClip mistake;

  public event Action<MinigameResult> Finished;

  public Color[] palette;

  private int[] regions;
  private int[] colorOrder;
  private bool[] crowns;
  private bool[] marked;
  private int[] regionCrowns;
  private int[] rowCrowns;
  private int[] colCrowns;
  private Image[] markers;
  private Image[] crosses;
  private Image[] chips;
  private int crownsCount;
  private int size;
  private bool playing;

  private int pressCell = -1;
  private Vector2 lastScreen;
  private bool dragging;
  private int combo;

  private void Start()
  {
    if (autoStart && !playing) StartRound();
  }

  // конфиг задаёт один раунд: размер доски
  public void ApplyPreset(QueensDifficulty preset)
  {
    startSize = preset.boardSize;

    StartRound();
  }

  // починка сервера: размер поля; таймаута нет — думать можно сколько угодно
  public void StartRepair(int fieldSize)
  {
    startSize = fieldSize;

    StartRound();
  }

  public void StartRound()
  {
    size = startSize;
    playing = true;
    crownsCount = 0;
    combo = 0;
    pressCell = -1;
    dragging = false;

    GenerateLevel(new System.Random(UnityEngine.Random.Range(1, int.MaxValue)));
    BuildBoard();
    UpdateHud();
  }

  public void PointerDown(Vector2 screen)
  {
    if (!playing) return;

    pressCell = CellAt(screen);
    lastScreen = screen;
    dragging = false;
  }

  public void PointerDrag(Vector2 screen)
  {
    if (!playing || pressCell < 0) return;

    if (!dragging)
    {
      dragging = true;
      MarkCell(pressCell);
    }

    lastScreen = screen;
  }

  public void PointerUp(Vector2 screen)
  {
    if (!playing || pressCell < 0) return;

    if (!dragging) CycleCell(pressCell);

    pressCell = -1;
    dragging = false;
  }

  private void CycleCell(int index)
  {
    bool placedCrown = false;

    if (crowns[index])
    {
      RemoveCrown(index);
    }
    else if (marked[index])
    {
      marked[index] = false;
      SetCrown(index);
      placedCrown = true;
    }
    else
    {
      marked[index] = true;
      RefreshCell(index);
    }

    UpdateHud();
    bool clean = RefreshConflicts();

    if (placedCrown)
    {
      if (IsCrownBad(index)) PlayMistake();
      else PlayCorrect();
    }

    if (clean) Finish();
  }

  // лестница комбо: 1 → 2 → 3 ступень, ошибка сбрасывает на первую
  private void PlayCorrect()
  {
    if (sfx == null) return;

    AudioClip clip = combo <= 0 ? correct1 : (combo == 1 ? correct2 : correct3);
    combo = Mathf.Min(combo + 1, 2);

    if (clip != null) sfx.PlayOneShot(clip);
  }

  private void PlayMistake()
  {
    combo = 0;

    if (sfx != null && mistake != null) sfx.PlayOneShot(mistake);
  }

  // свежие счётчики лежат в rowCrowns/colCrowns/regionCrowns после RefreshConflicts
  private bool IsCrownBad(int index)
  {
    return rowCrowns[index / size] > 1
        || colCrowns[index % size] > 1
        || regionCrowns[regions[index]] > 1
        || HasNeighbour(index);
  }

  private void SetCrown(int index)
  {
    crowns[index] = true;
    crownsCount++;
    markers[index].enabled = true;

    marked[index] = false;
    RefreshCell(index);
  }

  private void RemoveCrown(int index)
  {
    crowns[index] = false;
    crownsCount--;
    markers[index].enabled = false;

    RefreshCell(index);
  }

  private void MarkCell(int index)
  {
    if (crowns[index] || marked[index]) return;

    marked[index] = true;
    RefreshCell(index);
  }

  private void RefreshCell(int index)
  {
    crosses[index].enabled = !crowns[index] && marked[index];
    chips[index].enabled = crowns[index];
  }

  private bool RefreshConflicts()
  {
    for (int i = 0; i < size; i++)
    {
      regionCrowns[i] = 0;
      rowCrowns[i] = 0;
      colCrowns[i] = 0;
    }

    for (int i = 0; i < crowns.Length; i++)
    {
      if (!crowns[i]) continue;

      regionCrowns[regions[i]]++;
      rowCrowns[i / size]++;
      colCrowns[i % size]++;
    }

    bool clean = crownsCount == size;

    for (int i = 0; i < crowns.Length; i++)
    {
      if (!crowns[i]) continue;

      bool bad = rowCrowns[i / size] > 1 || colCrowns[i % size] > 1 || regionCrowns[regions[i]] > 1 || HasNeighbour(i);
      if (bad) clean = false;
    }

    return clean;
  }

  private bool HasNeighbour(int cell)
  {
    int row = cell / size;
    int col = cell % size;

    for (int r = row - 1; r <= row + 1; r++)
    {
      for (int c = col - 1; c <= col + 1; c++)
      {
        if (r < 0 || r >= size || c < 0 || c >= size) continue;

        int other = r * size + c;
        if (other != cell && crowns[other]) return true;
      }
    }

    return false;
  }

  private void Finish()
  {
    playing = false;
    UpdateHud();

    Finished?.Invoke(MinigameResult.Win);
  }

  private void UpdateHud()
  {
    if (marksField != null) marksField.text = "МЕТКИ " + crownsCount + " / " + size;
  }

  private int CellAt(Vector2 screen)
  {
    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRoot, screen, null, out Vector2 local)) return -1;

    float step = (boardSize - gap * (size - 1)) / size + gap;
    float cell = step - gap;
    float half = boardSize * 0.5f;

    float x = local.x + half;
    float y = half - local.y;

    if (x < 0f || y < 0f || x > boardSize || y > boardSize) return -1;

    int col = Mathf.FloorToInt(x / step);
    int row = Mathf.FloorToInt(y / step);
    if (col < 0 || col >= size || row < 0 || row >= size) return -1;

    // курсор в зазоре между клетками — попадания нет
    if (x - col * step > cell || y - row * step > cell) return -1;

    return row * size + col;
  }

  private void GenerateLevel(System.Random random)
  {
    int count = size * size;

    crowns = new bool[count];
    marked = new bool[count];
    regionCrowns = new int[size];
    rowCrowns = new int[size];
    colCrowns = new int[size];

    QueensGenerator.Level generated = QueensGenerator.Generate(size, random);

    regions = generated.regions;

    ShuffleColors(random);
  }

  private void ShuffleColors(System.Random random)
  {
    colorOrder = new int[size];
    for (int i = 0; i < size; i++) colorOrder[i] = i;

    for (int i = size - 1; i > 0; i--)
    {
      int j = random.Next(i + 1);
      int swap = colorOrder[i];
      colorOrder[i] = colorOrder[j];
      colorOrder[j] = swap;
    }
  }

  private Color RegionColor(int region)
  {
    int color = colorOrder[region];

    if (color < palette.Length) return palette[color];

    return Color.HSVToRGB(color * 0.6180339f % 1f, 0.32f, 0.86f);
  }

  private void BuildBoard()
  {
    ClearBoard();

    float cell = (boardSize - gap * (size - 1)) / size;
    float step = cell + gap;
    float origin = boardSize * 0.5f;

    int count = size * size;
    markers = new Image[count];
    crosses = new Image[count];
    chips = new Image[count];

    for (int row = 0; row < size; row++)
    {
      for (int col = 0; col < size; col++)
      {
        int index = row * size + col;
        float x = -origin + cell * 0.5f + col * step;
        float y = origin - cell * 0.5f - row * step;

        BuildCell(index, row, col, new Vector2(x, y), cell);
      }
    }
  }

  private void BuildCell(int index, int row, int col, Vector2 position, float cell)
  {
    RectTransform rect = CreateRect("Cell_" + row + "_" + col, boardRoot);
    rect.anchorMin = new Vector2(0.5f, 0.5f);
    rect.anchorMax = new Vector2(0.5f, 0.5f);
    rect.pivot = new Vector2(0.5f, 0.5f);
    rect.sizeDelta = Vector2.one * cell;
    rect.anchoredPosition = position;

    Image background = rect.gameObject.AddComponent<Image>();
    background.sprite = cellSprite;
    background.color = RegionColor(regions[index]);
    background.raycastTarget = false;

    Image chip = CreateImage("Chip", rect, chipSprite, cell * 0.82f);
    chip.enabled = false;

    Image marker = CreateImage("Marker", rect, markerSprite, cell * 0.62f);
    marker.enabled = false;

    Image cross = CreateImage("Cross", rect, crossSprite, cell * 0.56f);
    cross.enabled = false;

    markers[index] = marker;
    crosses[index] = cross;
    chips[index] = chip;
  }

  private void ClearBoard()
  {
    for (int i = boardRoot.childCount - 1; i >= 0; i--)
    {
      GameObject child = boardRoot.GetChild(i).gameObject;
      child.SetActive(false);
      Destroy(child);
    }
  }

  private static RectTransform CreateRect(string name, Transform parent)
  {
    GameObject go = new GameObject(name, typeof(RectTransform));
    go.transform.SetParent(parent, false);

    return (RectTransform)go.transform;
  }

  private static Image CreateImage(string name, Transform parent, Sprite sprite, float size)
  {
    RectTransform rect = CreateRect(name, parent);
    rect.anchorMin = new Vector2(0.5f, 0.5f);
    rect.anchorMax = new Vector2(0.5f, 0.5f);
    rect.pivot = new Vector2(0.5f, 0.5f);
    rect.anchoredPosition = Vector2.zero;
    rect.sizeDelta = Vector2.one * size;

    Image image = rect.gameObject.AddComponent<Image>();
    image.sprite = sprite;
    image.raycastTarget = false;

    return image;
  }
}
