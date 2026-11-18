using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Мини-игра «Сикаку»: поле делится на прямоугольники, в каждом ровно одно число,
// площадь прямоугольника равна этому числу. Раунд — одно поле, без таймера.
// Управление мышью: зажал ЛКМ и протянул прямоугольник. Пока прямоугольник валиден,
// он показывается полупрозрачным; после отпускания становится матовым.
// Клик по готовому прямоугольнику убирает его.
public class Shikaku : MonoBehaviour, IMinigame
{
  [Header("Поле")]
  [Range(2, 12)] public int columns = 6;
  [Range(2, 12)] public int rows = 6;
  public RectTransform boardRoot;
  public RectTransform cellsRoot;
  public RectTransform regionsRoot;
  public RectTransform previewRoot;
  public RectTransform numbersRoot;
  public Sprite tileSprite;
  public Vector2 maxBoardSize = new Vector2(700f, 700f);
  public float gap = 8f;

  [Header("Интерфейс")]
  public TMP_Text infoField;
  public Button exitButton;
  [Tooltip("Размер цифр. 0 — подобрать автоматически под клетку.")]
  public float numberFontSize = 0f;

  [Header("Цвета")]
  public Color tileColor = new Color(0.99f, 0.99f, 0.975f, 1f);
  public Color numberColor = new Color(0.17f, 0.16f, 0.14f, 1f);
  public Color previewColor = new Color(0.35f, 0.32f, 0.27f, 0.25f);
  public Color[] palette =
  {
    new Color(0.97f, 0.78f, 0.80f),
    new Color(0.98f, 0.83f, 0.65f),
    new Color(0.72f, 0.80f, 0.95f),
    new Color(0.73f, 0.87f, 0.66f),
    new Color(0.97f, 0.87f, 0.49f),
    new Color(0.80f, 0.72f, 0.91f),
    new Color(0.59f, 0.84f, 0.84f),
    new Color(0.96f, 0.71f, 0.63f),
  };

  [Header("Сцена")]
  public bool autoStart;

  public event Action<MinigameResult> Finished;

  private sealed class PlacedRegion
  {
    public RectInt rect;
    public GameObject root;
    public int[] cells;
  }

  private const int MinSize = 2;
  private const int MaxSize = 12;

  private float cellSize;
  private float boardWidth;
  private float boardHeight;

  private bool playing;
  private bool dragging;
  private bool pointerOnRegion;
  private bool pointerMoved;
  private int startCell = -1;

  private bool[] covered;
  private int coveredCount;
  private int[] clueAt;
  private int[] clueValue;
  private PlacedRegion[] regionAt;
  private List<PlacedRegion> regions;
  private List<RectInt> solution;
  private Image preview;

  private System.Random random;
  private string difficultyName = "";
  private int lastColor = -1;

  private void Start()
  {
    // хост запускает игру через ApplyPreset до Start, повторно стартовать не нужно
    if (autoStart && !playing) StartRound();
  }

  public void ApplyPreset(ShikakuDifficulty preset)
  {
    if (preset == null)
    {
      StartRound();
      return;
    }

    columns = Mathf.Clamp(preset.columns, MinSize, MaxSize);
    rows = Mathf.Clamp(preset.rows, MinSize, MaxSize);
    difficultyName = preset.displayName;

    StartRound();
  }

  public void StartRound()
  {
    playing = true;
    dragging = false;
    pointerOnRegion = false;
    startCell = -1;
    random = new System.Random(UnityEngine.Random.Range(1, int.MaxValue));

    BuildBoard();
    UpdateInfo();
  }

  public void RequestAbort()
  {
    playing = false;
    Finished?.Invoke(MinigameResult.Aborted);
  }

  private void UpdateInfo()
  {
    if (infoField == null) return;

    string size = columns + " × " + rows;
    infoField.text = string.IsNullOrEmpty(difficultyName) ? size : difficultyName + " · " + size;
  }

  #region Сборка поля

  private void BuildBoard()
  {
    if (boardRoot == null)
    {
      Debug.LogError("Сикаку: не задан boardRoot", this);
      return;
    }

    columns = Mathf.Clamp(columns, MinSize, MaxSize);
    rows = Mathf.Clamp(rows, MinSize, MaxSize);

    EnsureRoots();
    EnsureInput();

    ClearRoot(cellsRoot);
    ClearRoot(regionsRoot);
    ClearRoot(previewRoot);
    ClearRoot(numbersRoot);
    preview = null;

    ComputeLayout();
    boardRoot.sizeDelta = new Vector2(boardWidth, boardHeight);

    int total = columns * rows;

    covered = new bool[total];
    coveredCount = 0;
    clueAt = new int[total];
    clueValue = new int[total];
    regionAt = new PlacedRegion[total];
    regions = new List<PlacedRegion>();

    for (int i = 0; i < total; i++) clueAt[i] = -1;

    List<RectInt> layout = ShikakuGenerator.Generate(columns, rows, random);
    solution = layout;

    BuildCells();

    for (int i = 0; i < layout.Count; i++)
    {
      RectInt rect = layout[i];

      int col = rect.x + random.Next(rect.width);
      int row = rect.y + random.Next(rect.height);
      int cell = row * columns + col;

      clueAt[cell] = i;
      clueValue[i] = rect.width * rect.height;
      CreateNumber(col, row, clueValue[i]);
    }

    CreatePreview();
  }

  private void EnsureRoots()
  {
    cellsRoot = EnsureChild("Cells", cellsRoot);
    regionsRoot = EnsureChild("Regions", regionsRoot);
    previewRoot = EnsureChild("Preview", previewRoot);
    numbersRoot = EnsureChild("Numbers", numbersRoot);

    // порядок слоёв: клетки → готовые прямоугольники → превью → цифры
    cellsRoot.SetSiblingIndex(0);
    regionsRoot.SetSiblingIndex(1);
    previewRoot.SetSiblingIndex(2);
    numbersRoot.SetSiblingIndex(3);
  }

  private RectTransform EnsureChild(string name, RectTransform root)
  {
    if (root != null) return root;

    GameObject go = new GameObject(name, typeof(RectTransform));
    go.transform.SetParent(boardRoot, false);

    RectTransform rect = (RectTransform)go.transform;
    rect.anchorMin = Vector2.zero;
    rect.anchorMax = Vector2.one;
    rect.offsetMin = Vector2.zero;
    rect.offsetMax = Vector2.zero;

    return rect;
  }

  private void EnsureInput()
  {
    if (boardRoot.GetComponent<Graphic>() == null)
    {
      Image hit = boardRoot.gameObject.AddComponent<Image>();
      hit.color = new Color(1f, 1f, 1f, 0f);
      hit.raycastTarget = true;
    }

    ShikakuBoardInput input = boardRoot.GetComponent<ShikakuBoardInput>();
    if (input == null) input = boardRoot.gameObject.AddComponent<ShikakuBoardInput>();

    input.game = this;
  }

  private void ComputeLayout()
  {
    float byWidth = (maxBoardSize.x - gap * (columns - 1)) / columns;
    float byHeight = (maxBoardSize.y - gap * (rows - 1)) / rows;

    cellSize = Mathf.Max(8f, Mathf.Min(byWidth, byHeight));
    boardWidth = columns * cellSize + (columns - 1) * gap;
    boardHeight = rows * cellSize + (rows - 1) * gap;
  }

  private void BuildCells()
  {
    for (int row = 0; row < rows; row++)
    {
      for (int col = 0; col < columns; col++)
      {
        RectTransform rect = CreateRect("Cell_" + col + "_" + row, cellsRoot);
        rect.sizeDelta = new Vector2(cellSize, cellSize);
        rect.anchoredPosition = CellPosition(col, row);

        Image tile = rect.gameObject.AddComponent<Image>();
        tile.sprite = tileSprite;
        tile.type = Image.Type.Sliced;
        tile.color = tileColor;
        tile.raycastTarget = false;

        AddShadow(rect.gameObject, new Color(0f, 0f, 0f, 0.15f), new Vector2(0f, -4f));
      }
    }
  }

  private void CreateNumber(int col, int row, int value)
  {
    GameObject go = new GameObject("Number", typeof(RectTransform));
    go.transform.SetParent(numbersRoot, false);

    RectTransform rect = (RectTransform)go.transform;
    rect.anchorMin = new Vector2(0.5f, 0.5f);
    rect.anchorMax = new Vector2(0.5f, 0.5f);
    rect.pivot = new Vector2(0.5f, 0.5f);
    rect.sizeDelta = new Vector2(cellSize, cellSize);
    rect.anchoredPosition = CellPosition(col, row);

    TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
    text.font = TMP_Settings.defaultFontAsset;
    text.fontSize = numberFontSize > 0f ? numberFontSize : Mathf.RoundToInt(cellSize * 0.42f);
    text.color = numberColor;
    text.alignment = TextAlignmentOptions.Center;
    text.text = value.ToString();
    text.raycastTarget = false;
  }

  private void CreatePreview()
  {
    GameObject go = new GameObject("PreviewArea", typeof(RectTransform), typeof(Image));
    go.transform.SetParent(previewRoot, false);

    RectTransform rect = (RectTransform)go.transform;
    rect.anchorMin = new Vector2(0.5f, 0.5f);
    rect.anchorMax = new Vector2(0.5f, 0.5f);
    rect.pivot = new Vector2(0.5f, 0.5f);

    preview = go.GetComponent<Image>();
    preview.sprite = tileSprite;
    preview.type = Image.Type.Sliced;
    preview.color = previewColor;
    preview.raycastTarget = false;
    preview.enabled = false;
  }

  private void AddShadow(GameObject target, Color color, Vector2 distance)
  {
    Shadow shadow = target.AddComponent<Shadow>();
    shadow.effectColor = color;
    shadow.effectDistance = distance;
    shadow.useGraphicAlpha = true;
  }

  private static void ClearRoot(Transform root)
  {
    if (root == null) return;

    for (int i = root.childCount - 1; i >= 0; i--)
    {
      GameObject child = root.GetChild(i).gameObject;
      child.SetActive(false);

      if (Application.isPlaying) Destroy(child);
      else DestroyImmediate(child);
    }
  }

  private Vector2 CellPosition(int col, int row)
  {
    float step = cellSize + gap;

    return new Vector2(
      -boardWidth * 0.5f + cellSize * 0.5f + col * step,
      boardHeight * 0.5f - cellSize * 0.5f - row * step);
  }

  private void ApplyRect(RectTransform rect, RectInt area)
  {
    float step = cellSize + gap;
    float left = -boardWidth * 0.5f + area.x * step;
    float top = boardHeight * 0.5f - area.y * step;
    float width = area.width * cellSize + (area.width - 1) * gap;
    float height = area.height * cellSize + (area.height - 1) * gap;

    rect.sizeDelta = new Vector2(width, height);
    rect.anchoredPosition = new Vector2(left + width * 0.5f, top - height * 0.5f);
  }

  #endregion

  #region Мышь

  public void PointerDown(Vector2 screen)
  {
    if (!playing) return;

    startCell = CellAt(screen);
    pointerOnRegion = startCell >= 0 && covered[startCell];
    pointerMoved = false;
    dragging = false;
    HidePreview();
  }

  public void PointerDrag(Vector2 screen)
  {
    if (!playing || startCell < 0)
    {
      HidePreview();
      return;
    }

    int cell = CellAt(screen);
    if (cell < 0)
    {
      HidePreview();
      return;
    }

    // пока курсор не ушёл с первой клетки, это ещё тап, а не протяжка
    if (cell != startCell) pointerMoved = true;
    if (pointerOnRegion)
    {
      HidePreview();
      return;
    }

    if (!dragging && cell != startCell) dragging = true;
    if (!dragging)
    {
      HidePreview();
      return;
    }

    ShowPreview(RectBetween(startCell, cell));
  }

  public void PointerUp(Vector2 screen)
  {
    if (!playing || startCell < 0)
    {
      ResetPointer();
      return;
    }

    int cell = CellAt(screen);

    if (dragging)
    {
      if (!pointerOnRegion && cell >= 0) TryPlace(RectBetween(startCell, cell));
    }
    else if (pointerOnRegion)
    {
      // протяжка, начатая на готовом прямоугольнике, ничего не удаляет — только короткий тап
      if (!pointerMoved) RemoveRegion(startCell);
    }
    else
    {
      TryPlace(new RectInt(startCell % columns, startCell / columns, 1, 1));
    }

    ResetPointer();
  }

  private void ResetPointer()
  {
    startCell = -1;
    dragging = false;
    pointerOnRegion = false;
    pointerMoved = false;
    HidePreview();
  }

  private int CellAt(Vector2 screen)
  {
    if (boardRoot == null) return -1;
    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRoot, screen, null, out Vector2 local)) return -1;

    float step = cellSize + gap;
    float halfWidth = boardWidth * 0.5f;
    float halfHeight = boardHeight * 0.5f;

    float x = local.x + halfWidth;
    float y = halfHeight - local.y;

    if (x < 0f || y < 0f || x >= boardWidth || y >= boardHeight) return -1;

    int col = Mathf.FloorToInt(x / step);
    int row = Mathf.FloorToInt(y / step);

    if (col < 0 || col >= columns || row < 0 || row >= rows) return -1;

    // курсор в зазоре между клетками — попадания нет
    if (x - col * step > cellSize || y - row * step > cellSize) return -1;

    return row * columns + col;
  }

  private RectInt RectBetween(int first, int second)
  {
    int firstCol = first % columns;
    int firstRow = first / columns;
    int secondCol = second % columns;
    int secondRow = second / columns;

    int minCol = Mathf.Min(firstCol, secondCol);
    int maxCol = Mathf.Max(firstCol, secondCol);
    int minRow = Mathf.Min(firstRow, secondRow);
    int maxRow = Mathf.Max(firstRow, secondRow);

    return new RectInt(minCol, minRow, maxCol - minCol + 1, maxRow - minRow + 1);
  }

  private void ShowPreview(RectInt area)
  {
    if (preview == null) return;

    if (!CanPreview(area))
    {
      preview.enabled = false;
      return;
    }

    ApplyRect(preview.rectTransform, area);
    preview.color = previewColor;
    preview.enabled = true;
  }

  // Пока тянем, прямоугольник виден, даже если площадь пока не совпала.
  // Не закрашиваем только те области, где чисел несколько или уже стоят готовые прямоугольники.
  private bool CanPreview(RectInt area)
  {
    if (area.width <= 0 || area.height <= 0) return false;
    if (area.x < 0 || area.y < 0) return false;
    if (area.x + area.width > columns || area.y + area.height > rows) return false;

    int clues = 0;

    for (int row = area.y; row < area.y + area.height; row++)
    {
      for (int col = area.x; col < area.x + area.width; col++)
      {
        int cell = row * columns + col;

        if (covered[cell]) return false;

        if (clueAt[cell] < 0) continue;

        clues++;
        if (clues > 1) return false;
      }
    }

    return true;
  }

  private void HidePreview()
  {
    if (preview != null) preview.enabled = false;
  }

  #endregion

  #region Правила

  private bool IsValid(RectInt area, out int clueIndex)
  {
    clueIndex = -1;

    if (area.width <= 0 || area.height <= 0) return false;
    if (area.x < 0 || area.y < 0) return false;
    if (area.x + area.width > columns || area.y + area.height > rows) return false;

    int clues = 0;

    for (int row = area.y; row < area.y + area.height; row++)
    {
      for (int col = area.x; col < area.x + area.width; col++)
      {
        int cell = row * columns + col;

        if (covered[cell]) return false;

        if (clueAt[cell] < 0) continue;

        clues++;
        clueIndex = clueAt[cell];

        // в прямоугольнике может быть только одно число
        if (clues > 1) return false;
      }
    }

    if (clues != 1) return false;

    return clueValue[clueIndex] == area.width * area.height;
  }

  private bool TryPlace(RectInt area)
  {
    if (!IsValid(area, out int _)) return false;

    Color color = PickColor();

    PlacedRegion region = new PlacedRegion();
    region.rect = area;
    region.cells = new int[area.width * area.height];
    region.root = CreateRegion(area, color);

    int index = 0;

    for (int row = area.y; row < area.y + area.height; row++)
    {
      for (int col = area.x; col < area.x + area.width; col++)
      {
        int cell = row * columns + col;

        covered[cell] = true;
        regionAt[cell] = region;
        region.cells[index++] = cell;
      }
    }

    coveredCount += region.cells.Length;
    regions.Add(region);

    if (coveredCount >= covered.Length) Win();

    return true;
  }

  private GameObject CreateRegion(RectInt area, Color color)
  {
    GameObject go = new GameObject("Region", typeof(RectTransform), typeof(Image));
    go.transform.SetParent(regionsRoot, false);

    RectTransform rect = (RectTransform)go.transform;
    rect.anchorMin = new Vector2(0.5f, 0.5f);
    rect.anchorMax = new Vector2(0.5f, 0.5f);
    rect.pivot = new Vector2(0.5f, 0.5f);
    ApplyRect(rect, area);

    Image body = go.GetComponent<Image>();
    body.sprite = tileSprite;
    body.type = Image.Type.Sliced;
    body.color = color;
    body.raycastTarget = false;

    AddShadow(go, new Color(0f, 0f, 0f, 0.18f), new Vector2(0f, -3f));

    return go;
  }

  private Color PickColor()
  {
    if (palette == null || palette.Length == 0) return new Color(0.82f, 0.82f, 0.82f);

    int index = random.Next(palette.Length);

    if (palette.Length > 1 && index == lastColor) index = (index + 1) % palette.Length;

    lastColor = index;
    return palette[index];
  }

  private void RemoveRegion(int cell)
  {
    PlacedRegion region = regionAt[cell];
    if (region == null) return;

    for (int i = 0; i < region.cells.Length; i++)
    {
      int index = region.cells[i];
      covered[index] = false;
      regionAt[index] = null;
    }

    coveredCount -= region.cells.Length;
    regions.Remove(region);

    if (region.root != null)
    {
      region.root.SetActive(false);
      Destroy(region.root);
    }
  }

  private void Win()
  {
    if (!playing) return;

    playing = false;
    HidePreview();
    Finished?.Invoke(MinigameResult.Win);
  }

  #endregion

  private void OnValidate()
  {
    columns = Mathf.Clamp(columns, MinSize, MaxSize);
    rows = Mathf.Clamp(rows, MinSize, MaxSize);
  }

  private static RectTransform CreateRect(string name, Transform parent)
  {
    GameObject go = new GameObject(name, typeof(RectTransform));
    go.transform.SetParent(parent, false);

    RectTransform rect = (RectTransform)go.transform;
    rect.anchorMin = new Vector2(0.5f, 0.5f);
    rect.anchorMax = new Vector2(0.5f, 0.5f);
    rect.pivot = new Vector2(0.5f, 0.5f);

    return rect;
  }
}
