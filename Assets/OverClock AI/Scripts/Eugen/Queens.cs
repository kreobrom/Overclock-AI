using System;
using System.Collections.Generic;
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
  public float boardSize = 700f;
  public float gap = 6f;

  [Header("Сложность")]
  public int startSize = 6;
  public int maxSize = 10;
  public int hintsPerLevel = 3;

  [Header("Интерфейс")]
  public TMP_Text levelField;
  public TMP_Text marksField;
  public Button hintButton;
  public TMP_Text hintLabel;
  public Button resetButton;
  public GameObject resultRoot;
  public TMP_Text resultField;

  [Header("Сцена")]
  public bool autoStart;

  public event Action<MinigameResult> Finished;

  private static readonly Color[] Palette =
  {
    new Color(0.32f, 0.73f, 0.71f),
    new Color(0.93f, 0.46f, 0.62f),
    new Color(0.63f, 0.43f, 0.29f),
    new Color(0.56f, 0.45f, 0.79f),
    new Color(0.95f, 0.79f, 0.32f),
    new Color(0.62f, 0.81f, 0.46f),
    new Color(0.36f, 0.51f, 0.72f),
    new Color(0.98f, 0.66f, 0.42f),
    new Color(0.60f, 0.76f, 0.88f),
    new Color(0.95f, 0.63f, 0.71f),
  };

  private static readonly Color WrongColor = new Color(0.93f, 0.29f, 0.29f);

  private int[] regions;
  private int[] colorOrder;
  private int[] solution;
  private bool[] crowns;
  private bool[] marked;
  private int[] autoCross;
  private int[] regionCrowns;
  private int[] rowCrowns;
  private int[] colCrowns;
  private Image[] markers;
  private Image[] crosses;
  private int crownsCount;
  private int hintsLeft;
  private int level;
  private int size;
  private bool playing;

  private int pressCell = -1;
  private Vector2 lastScreen;
  private bool dragging;

  private void Start()
  {
    if (autoStart && !playing) StartRound();
  }

  // конфиг задаёт один раунд: размер доски и запас подсказок
  public void ApplyPreset(QueensDifficulty preset)
  {
    startSize = preset.boardSize;
    maxSize = preset.boardSize;
    hintsPerLevel = preset.hints;

    StartRound();
  }

  public void StartRound()
  {
    level = 1;
    NewLevel();
  }

  public void NextLevel()
  {
    level++;
    NewLevel();
  }

  private void NewLevel()
  {
    // вход мягкий: два уровня на каждый размер, дальше доска растёт до максимума
    size = Mathf.Min(startSize + (level - 1) / 2, maxSize);
    playing = true;
    crownsCount = 0;
    hintsLeft = hintsPerLevel;
    pressCell = -1;
    dragging = false;

    if (resultRoot != null) resultRoot.SetActive(false);

    GenerateLevel(new System.Random(UnityEngine.Random.Range(1, int.MaxValue)));
    BuildBoard();
    RefreshConflicts();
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

    // пока курсор не ушёл с первой клетки, это ещё тап, а не протяжка
    if (!dragging)
    {
      dragging = true;
      MarkCell(pressCell);
    }

    MarkLine(lastScreen, screen);
    lastScreen = screen;
  }

  public void PointerUp(Vector2 screen)
  {
    if (!playing || pressCell < 0) return;

    if (!dragging) CycleCell(pressCell);

    pressCell = -1;
    dragging = false;
  }

  // кадры приходят редко, поэтому идём по отрезку и метим все клетки на пути
  private void MarkLine(Vector2 from, Vector2 to)
  {
    int steps = Mathf.CeilToInt(Vector2.Distance(from, to) / 8f);

    for (int i = 1; i <= steps; i++)
    {
      Vector2 point = Vector2.Lerp(from, to, i / (float)steps);

      int cell = CellAt(point);
      if (cell >= 0) MarkCell(cell);
    }
  }

  private void CycleCell(int index)
  {
    if (crowns[index])
    {
      RemoveCrown(index);
    }
    else if (marked[index] || autoCross[index] > 0)
    {
      marked[index] = false;
      SetCrown(index);
    }
    else
    {
      marked[index] = true;
      RefreshCell(index);
    }

    UpdateHud();
    if (RefreshConflicts()) Finish();
  }

  private void SetCrown(int index)
  {
    crowns[index] = true;
    crownsCount++;
    markers[index].enabled = true;

    marked[index] = false;
    ApplyCross(index, 1);
    RefreshCell(index);
  }

  private void RemoveCrown(int index)
  {
    crowns[index] = false;
    crownsCount--;
    markers[index].enabled = false;

    ApplyCross(index, -1);
    RefreshCell(index);
  }

  // после фишки крестим её ряд, столбец, всю цветную область и соседей
  private void ApplyCross(int index, int delta)
  {
    int row = index / size;
    int col = index % size;
    int region = regions[index];

    for (int i = 0; i < crowns.Length; i++)
      if (regions[i] == region) CrossCell(i, delta);

    for (int c = 0; c < size; c++) CrossCell(row * size + c, delta);
    for (int r = 0; r < size; r++) CrossCell(r * size + col, delta);

    for (int r = row - 1; r <= row + 1; r++)
    {
      for (int c = col - 1; c <= col + 1; c++)
      {
        if (r < 0 || r >= size || c < 0 || c >= size) continue;

        CrossCell(r * size + c, delta);
      }
    }
  }

  // счётчик нужен, чтобы снятие фишки убирало только её крестики, а пометки игрока оставались
  private void CrossCell(int index, int delta)
  {
    autoCross[index] += delta;
    RefreshCell(index);
  }

  private void MarkCell(int index)
  {
    if (crowns[index] || marked[index] || autoCross[index] > 0) return;

    marked[index] = true;
    RefreshCell(index);
  }

  private void RefreshCell(int index)
  {
    crosses[index].enabled = !crowns[index] && (autoCross[index] > 0 || marked[index]);
  }

  // подсказка берёт клетку готового решения — остальное от неё зачёркивается само
  public void Hint()
  {
    if (!playing || hintsLeft <= 0) return;

    List<int> free = new List<int>();
    List<int> quiet = new List<int>();

    for (int row = 0; row < size; row++)
    {
      int cell = solution[row];
      if (crowns[cell]) continue;

      free.Add(cell);

      bool clean = rowCrowns[row] == 0 && colCrowns[cell % size] == 0 && regionCrowns[regions[cell]] == 0;
      if (clean) quiet.Add(cell);
    }

    if (free.Count == 0) return;

    List<int> pool = quiet.Count > 0 ? quiet : free;
    int target = pool[UnityEngine.Random.Range(0, pool.Count)];

    hintsLeft--;
    SetCrown(target);

    UpdateHud();
    if (RefreshConflicts()) Finish();
  }

  public void ResetBoard()
  {
    if (!playing) return;

    for (int i = 0; i < crowns.Length; i++)
    {
      crowns[i] = false;
      marked[i] = false;
      autoCross[i] = 0;
      markers[i].enabled = false;
      crosses[i].enabled = false;
    }

    crownsCount = 0;

    UpdateHud();
    RefreshConflicts();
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
      markers[i].color = bad ? WrongColor : Color.white;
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

    if (resultRoot != null) resultRoot.SetActive(true);
    if (resultField != null) resultField.text = "РЕШЕНО";

    Finished?.Invoke(MinigameResult.Win);
  }

  private void UpdateHud()
  {
    if (levelField != null) levelField.text = "УРОВЕНЬ " + level;
    if (marksField != null) marksField.text = "МЕТКИ " + crownsCount + " / " + size;
    if (hintLabel != null) hintLabel.text = "ПОДСКАЗКА " + hintsLeft;
    if (hintButton != null) hintButton.interactable = playing && hintsLeft > 0;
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
    autoCross = new int[count];
    regionCrowns = new int[size];
    rowCrowns = new int[size];
    colCrowns = new int[size];

    QueensGenerator.Level generated = QueensGenerator.Generate(size, random);

    regions = generated.regions;
    solution = generated.solution;

    if (!generated.proven) Debug.LogWarning("Королевы: уровень " + level + " собран без доказанной логики");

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

    if (color < Palette.Length) return Palette[color];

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

    // клики ловит прозрачная подложка доски, поэтому клетки не должны их перехватывать
    Image background = rect.gameObject.AddComponent<Image>();
    background.sprite = cellSprite;
    background.color = RegionColor(regions[index]);
    background.raycastTarget = false;

    Image marker = CreateImage("Marker", rect, markerSprite, cell * 0.62f);
    marker.enabled = false;

    Image cross = CreateImage("Cross", rect, crossSprite, cell * 0.56f);
    cross.enabled = false;

    markers[index] = marker;
    crosses[index] = cross;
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
