using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[System.Serializable]
public class WordTable
{
  public int N;
  public int M;
  public WordCol[] wordCol;

  public WordTable()
  {
    wordCol = new WordCol[1];
    wordCol[0] = new WordCol();
    N = 1; M = 1;
  }
  public WordTable(int n, int m)
  {
    wordCol = new WordCol[n];
    for (int i = 0; i < n; i++)
    {
      wordCol[i] = new WordCol(m);
    }
    N = n; M = m;
  }

  public TMP_Text GetField(int i, int j)
  {
    return wordCol[i].GetField(j);
  }

  public void SetField(int i, int j, TMP_Text text)
  {
    wordCol[i].SetField(j, text);
  }
  public void SetFieldContext(int i, int j, string text)
  {
    wordCol[i].SetFieldContext(j, text);
  }

  public void SetFieldColor(int i, int j, Color color)
  {
    wordCol[i].SetFieldColor(j, color);
  }
}

[System.Serializable]
public class WordCol
{
  public TMP_Text[] col;
  public WordCol()
  {
    col = new TMP_Text[1];
  }
  public WordCol(int m)
  {
    col = new TMP_Text[m];
  }

  public TMP_Text GetField(int index)
  {
    return col[index];
  }

  public void SetField(int index, TMP_Text field)
  {
    col[index] = field;
  }

  public void SetFieldContext(int index, string context)
  {
    col[index].text = context;
  }

  public void SetFieldColor(int index, Color color)
  {
    col[index].color = color;
  }
}

// <summary> Мини-игра «найди два постоянных числа». Размер поля (columns × rows), размер и шрифт клеток задаются в инспекторе, сетка пересобирается сама — в редакторе при изменении значений и в рантайме при старте. Управление только мышью: клик по клетке переключает её состояние серый → синий → красный → серый, кнопка «Проверить» сверяет синюю и красную клетки с эталонными числами.

public class Words : MonoBehaviour, IMinigame
{
  public enum CellState
  {
    Idle = 0,
    First = 1,
    Second = 2
  }

  [Header("Поле")]
  [Tooltip("Сколько столбцов в сетке")]
  [Min(1)] public int columns = 9;
  [Tooltip("Сколько строк в сетке")]
  [Min(1)] public int rows = 8;
  [Tooltip("Контейнер сетки. Если пусто — найдётся существующий GridLayoutGroup или будет создан новый.")]
  public RectTransform gridRoot;
  [Tooltip("Базовый размер клетки")]
  public Vector2 cellSize = new Vector2(100f, 76f);
  [Tooltip("Отступ между клетками")]
  public Vector2 cellSpacing = new Vector2(10f, 10f);
  [Tooltip("Размер шрифта клетки. 0 — подобрать автоматически под высоту клетки.")]
  public float cellFontSize = 30f;
  [Tooltip("Шрифт клеток. Если пусто — берётся шрифт TMP по умолчанию.")]
  public TMP_FontAsset cellFont;
  [Tooltip("Уменьшать клетки, чтобы поле влезало в Max Field Size")]
  public bool autoFit = true;
  [Tooltip("Максимальный размер поля на экране (в единицах Canvas)")]
  public Vector2 maxFieldSize = new Vector2(1500f, 700f);
  [Tooltip("Смещение центра поля относительно центра Canvas")]
  public Vector2 gridOffset = new Vector2(0f, -15f);

  [Header("Сложность")]
  [Tooltip("Сколько секунд длится раунд")]
  public float roundTime = 30f;
  [Tooltip("Сколько секунд снимается за неверную проверку")]
  public float wrongPenalty = 5f;
  [Tooltip("Как часто перегенерируются все клетки, кроме эталонных")]
  public float refreshInterval = 0.6f;

  [Header("Эталонные числа")]
  public TMP_Text firstWord;
  public int FI;
  public int FJ;
  public TMP_Text secondWord;
  public int SI;
  public int SJ;

  [Header("Интерфейс")]
  public TMP_Text TimerField;
  public Button checkButton;
  [Tooltip("Текущее время раунда (заполняется само)")]
  public float timer = 30f;

  [Header("Цвета клеток")]
  public Color idleColor = new Color(0.72f, 0.72f, 0.72f, 1f);
  public Color firstColor = new Color(0.25f, 0.6f, 1f, 1f);
  public Color secondColor = new Color(1f, 0.35f, 0.35f, 1f);

  public UnityEvent WinStuffs = new UnityEvent();
  public UnityEvent LoseStuffs = new UnityEvent();

  /// <summary>Хост получает это событие, когда раунд закончился.</summary>
  public event Action<MinigameResult> Finished;

  public List<string> Numbers { get; set; }
  public bool endGame;
  public bool newWords;

  [HideInInspector] public WordTable textTable;

  // Что реально собрано сейчас — чтобы не пересобирать сетку без нужды.
  [SerializeField, HideInInspector] private int builtColumns;
  [SerializeField, HideInInspector] private int builtRows;
  [SerializeField, HideInInspector] private Vector2 builtCellSize;
  [SerializeField, HideInInspector] private Vector2 builtCellSpacing;
  [SerializeField, HideInInspector] private float builtCellFontSize;
  [SerializeField, HideInInspector] private bool builtAutoFit;
  [SerializeField, HideInInspector] private Vector2 builtMaxFieldSize;
  [SerializeField, HideInInspector] private Vector2 builtGridOffset;

  private CellState[,] states;
  private Coroutine timerRoutine;
  private Coroutine flashRoutine;
  private Coroutine shuffleRoutine;
  private Color timerBaseColor = Color.white;

  /// <summary>Сколько сейчас выбрано клеток (0..2).</summary>
  public int SelectedCount
  {
    get
    {
      int count = 0;
      EnsureStates();
      for (int i = 0; i < columns; i++)
      {
        for (int j = 0; j < rows; j++)
        {
          if (states[i, j] != CellState.Idle) count++;
        }
      }
      return count;
    }
  }

  private void Awake()
  {
    timerBaseColor = TimerField.color;

    Numbers = new List<string>();
    GenerateWords();

    EnsureField();
    EnsureStates();
    ConnectCells();
  }

  public void ApplyPreset(DifficultyPreset preset)
  {
    columns = preset.columns;
    rows = preset.rows;
    roundTime = preset.roundTime;
    wrongPenalty = preset.wrongPenalty;
    refreshInterval = preset.refreshInterval;

    EnsureField();
    ConnectCells();
    StartRound();
  }

  public void RequestAbort()
  {
    endGame = true;
    Finished?.Invoke(MinigameResult.Aborted);
  }

  private void StartRound()
  {
    endGame = false;
    newWords = true;
    timer = roundTime;

    ResetFieldColors();
    StartGame();
    UpdateTimerText();
    StartTimer();
    StartShuffle();
  }

  #region Сборка поля

  /// <summary>Нужно ли пересобрать сетку под текущие настройки инспектора.</summary>
  public bool NeedsRebuild()
  {
    if (columns < 1 || rows < 1) return false;

    if (gridRoot == null) gridRoot = FindGridRoot();
    if (gridRoot == null) return true;

    if (builtColumns != columns || builtRows != rows) return true;
    if (builtCellSize != cellSize || builtCellSpacing != cellSpacing) return true;
    if (!Mathf.Approximately(builtCellFontSize, cellFontSize)) return true;
    if (builtAutoFit != autoFit || builtMaxFieldSize != maxFieldSize) return true;
    if (builtGridOffset != gridOffset) return true;

    if (textTable == null || textTable.N != columns || textTable.M != rows) return true;
    if (gridRoot.childCount != columns * rows) return true;

    GridLayoutGroup layout = gridRoot.GetComponent<GridLayoutGroup>();
    if (layout == null) return true;

    Vector2 effectiveCell;
    Vector2 effectiveSpacing;
    ComputeEffectiveLayout(out effectiveCell, out effectiveSpacing);
    if (layout.constraintCount != columns) return true;
    if (layout.cellSize != effectiveCell || layout.spacing != effectiveSpacing) return true;

    return false;
  }

  /// <summary>Считает реальный размер клетки и отступа с учётом Auto Fit.</summary>
  private void ComputeEffectiveLayout(out Vector2 effectiveCell, out Vector2 effectiveSpacing)
  {
    effectiveCell = cellSize;
    effectiveSpacing = cellSpacing;

    if (!autoFit) return;

    float totalW = columns * cellSize.x + Mathf.Max(0, columns - 1) * cellSpacing.x;
    float totalH = rows * cellSize.y + Mathf.Max(0, rows - 1) * cellSpacing.y;
    float scale = 1f;
    if (totalW > maxFieldSize.x) scale = Mathf.Min(scale, maxFieldSize.x / totalW);
    if (totalH > maxFieldSize.y) scale = Mathf.Min(scale, maxFieldSize.y / totalH);

    effectiveCell = cellSize * scale;
    effectiveSpacing = cellSpacing * scale;
  }

  private void EnsureField()
  {
    if (gridRoot == null) gridRoot = FindGridRoot();
    if (NeedsRebuild()) RebuildField();
  }

  /// <summary>
  /// Приводит поле к настройкам инспектора: обновляет GridLayoutGroup, размер
  /// контейнера и, если изменилось число клеток, пересоздаёт их.
  /// Клетки, у которых размер поля совпал, не пересоздаются — меняется только
  /// шрифт и раскладка.
  /// </summary>
  [ContextMenu("Перестроить поле")]
  public void RebuildField()
  {
    columns = Mathf.Max(1, columns);
    rows = Mathf.Max(1, rows);

    if (gridRoot == null) gridRoot = FindGridRoot();

    GridLayoutGroup layout = gridRoot.GetComponent<GridLayoutGroup>();
    if (layout == null) layout = gridRoot.gameObject.AddComponent<GridLayoutGroup>();

#if UNITY_EDITOR
    if (!Application.isPlaying)
    {
      UnityEditor.Undo.RecordObject(layout, "Перестроить поле");
      UnityEditor.Undo.RecordObject(gridRoot, "Перестроить поле");
    }
#endif

    Vector2 effectiveCell;
    Vector2 effectiveSpacing;
    ComputeEffectiveLayout(out effectiveCell, out effectiveSpacing);

    float fontScale = cellSize.x > 0.01f ? Mathf.Clamp01(effectiveCell.x / cellSize.x) : 1f;

    layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
    layout.constraintCount = columns;
    layout.cellSize = effectiveCell;
    layout.spacing = effectiveSpacing;
    layout.childAlignment = TextAnchor.UpperCenter;

    // Контейнер держим по центру Canvas, чтобы поле любого размера стояло ровно.
    gridRoot.anchorMin = new Vector2(0.5f, 0.5f);
    gridRoot.anchorMax = new Vector2(0.5f, 0.5f);
    gridRoot.pivot = new Vector2(0.5f, 0.5f);
    gridRoot.anchoredPosition = gridOffset;

    bool sizeDriven = gridRoot.GetComponent<ContentSizeFitter>() != null;
    if (!sizeDriven)
    {
      gridRoot.sizeDelta = new Vector2(
          columns * effectiveCell.x + Mathf.Max(0, columns - 1) * effectiveSpacing.x,
          rows * effectiveCell.y + Mathf.Max(0, rows - 1) * effectiveSpacing.y);
    }

#if UNITY_EDITOR
    if (!Application.isPlaying) RecordEditorChange(layout);
#endif

    TMP_FontAsset font = cellFont != null ? cellFont : TMP_Settings.defaultFontAsset;
    float baseFontSize = cellFontSize > 0f ? cellFontSize * fontScale : effectiveCell.y * 0.4f;
    // Числа четырёхсимвольные — не даём шрифту вылезать за ширину клетки.
    float fontSize = Mathf.Max(6f, Mathf.Min(baseFontSize, effectiveCell.x * 0.45f));

    bool sizeMatches = textTable != null
        && textTable.N == columns
        && textTable.M == rows
        && gridRoot.childCount == columns * rows;

    if (sizeMatches)
    {
      // Клетки уже есть — просто обновляем шрифт, ничего не удаляя.
      for (int i = 0; i < columns; i++)
      {
        for (int j = 0; j < rows; j++)
        {
          TMP_Text field = textTable.GetField(i, j);
          if (field == null) continue;
          if (cellFont != null) field.font = font;
          field.fontSize = fontSize;
        }
      }
    }
    else
    {
      for (int k = gridRoot.childCount - 1; k >= 0; k--)
      {
        DestroyObject(gridRoot.GetChild(k).gameObject);
      }

      textTable = new WordTable(columns, rows);

      for (int j = 0; j < rows; j++)
      {
        for (int i = 0; i < columns; i++)
        {
          GameObject cellGO = new GameObject("Cell_" + i + "_" + j, typeof(RectTransform), typeof(Image), typeof(WordCell));
          cellGO.transform.SetParent(gridRoot, false);

          Image hitArea = cellGO.GetComponent<Image>();
          hitArea.color = new Color(1f, 1f, 1f, 0f);
          hitArea.raycastTarget = true;

          WordCell cell = cellGO.GetComponent<WordCell>();
          cell.game = this;
          cell.column = i;
          cell.row = j;

          GameObject textGO = new GameObject("Text", typeof(RectTransform));
          textGO.transform.SetParent(cellGO.transform, false);
          RectTransform textRT = textGO.GetComponent<RectTransform>();
          textRT.anchorMin = Vector2.zero;
          textRT.anchorMax = Vector2.one;
          textRT.offsetMin = Vector2.zero;
          textRT.offsetMax = Vector2.zero;

          TextMeshProUGUI cellText = textGO.AddComponent<TextMeshProUGUI>();
          cellText.font = font;
          cellText.fontSize = fontSize;
          cellText.color = idleColor;
          cellText.alignment = TextAlignmentOptions.Center;
          cellText.raycastTarget = false;
          cellText.text = "0000";

          textTable.SetField(i, j, cellText);
        }
      }
    }

    builtColumns = columns;
    builtRows = rows;
    builtCellSize = cellSize;
    builtCellSpacing = cellSpacing;
    builtCellFontSize = cellFontSize;
    builtAutoFit = autoFit;
    builtMaxFieldSize = maxFieldSize;
    builtGridOffset = gridOffset;

    EnsureStates();

#if UNITY_EDITOR
    if (!Application.isPlaying)
    {
      RecordEditorChange(gridRoot);
      RecordEditorChange(this);
      UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }
#endif
  }

  private RectTransform FindGridRoot()
  {
    GridLayoutGroup existing = GetComponentInChildren<GridLayoutGroup>(true);
    if (existing != null)
    {
      gridRoot = existing.transform as RectTransform;
      return gridRoot;
    }

    Canvas canvas = GetComponentInChildren<Canvas>(true);
    Transform parent = canvas != null ? canvas.transform : transform;

    GameObject gridGO = new GameObject("Grid", typeof(RectTransform), typeof(GridLayoutGroup));
    gridGO.transform.SetParent(parent, false);

    RectTransform rt = gridGO.GetComponent<RectTransform>();
    rt.anchorMin = new Vector2(0.5f, 0.5f);
    rt.anchorMax = new Vector2(0.5f, 0.5f);
    rt.pivot = new Vector2(0.5f, 0.5f);
    rt.anchoredPosition = Vector2.zero;

    gridRoot = rt;
    return gridRoot;
  }

  private static void DestroyObject(GameObject target)
  {
    if (target == null) return;
    if (Application.isPlaying)
    {
      // Destroy идёт до конца кадра, а GridLayoutGroup успевает разложить старые клетки рядом с новыми
      target.SetActive(false);
      Destroy(target);
    }
#if UNITY_EDITOR
    else UnityEditor.Undo.DestroyObjectImmediate(target);
#else
    else DestroyImmediate(target);
#endif
  }

#if UNITY_EDITOR
  /// <summary>
  /// Помечает изменения как override у префаба и как dirty у сцены, иначе
  /// Unity может откатить значения (например, Constraint Count) к префабным.
  /// </summary>
  private void RecordEditorChange(UnityEngine.Object target)
  {
    if (target == null) return;
    UnityEditor.EditorUtility.SetDirty(target);
    if (UnityEditor.PrefabUtility.IsPartOfPrefabInstance(target))
    {
      UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(target);
    }
  }
#endif

#if UNITY_EDITOR
  private void OnValidate()
  {
    if (Application.isPlaying) return;
    QueueEditorRebuild();
  }

  private void OnDisable()
  {
    UnityEditor.EditorApplication.update -= EditorRebuildIfNeeded;
  }

  /// <summary>
  /// Сразу в OnValidate нельзя создавать и удалять объекты, поэтому пересборка
  /// откладывается на один тик редактора.
  /// </summary>
  private void QueueEditorRebuild()
  {
    UnityEditor.EditorApplication.update -= EditorRebuildIfNeeded;
    UnityEditor.EditorApplication.update += EditorRebuildIfNeeded;
  }

  private void EditorRebuildIfNeeded()
  {
    UnityEditor.EditorApplication.update -= EditorRebuildIfNeeded;

    if (this == null) return;
    if (Application.isPlaying) return;
    // у префаб-ассета нет своей сцены, а SetParent в него Unity запрещает
    if (!gameObject.scene.IsValid()) return;
    if (!NeedsRebuild()) return;

    RebuildField();
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
  }
#endif

  #endregion

  #region Подготовка поля

  private void EnsureStates()
  {
    if (states == null || states.GetLength(0) != columns || states.GetLength(1) != rows)
    {
      states = new CellState[columns, rows];
    }
  }

  /// <summary>
  /// Подписывает каждую клетку на обработчик клика. Если на клетке ещё нет
  /// компонента WordCell, он добавляется на лету.
  /// </summary>
  private void ConnectCells()
  {
    if (textTable == null) return;

    for (int i = 0; i < columns; i++)
    {
      for (int j = 0; j < rows; j++)
      {
        TMP_Text field = textTable.GetField(i, j);
        if (field == null) continue;

        WordCell cell = field.GetComponentInParent<WordCell>();
        if (cell == null)
        {
          cell = field.gameObject.AddComponent<WordCell>();
          field.raycastTarget = true;
        }

        cell.game = this;
        cell.column = i;
        cell.row = j;
      }
    }
  }

  private void GenerateWords()
  {
    // Основание системы счисления
    int baseNum = 16;
    // Длина числа
    int length = 4;

    int maxNumber = (int)Math.Pow(baseNum, length) - 1;

    for (int i = 0; i <= maxNumber; i++)
    {
      string hexNumber = Convert.ToString(i, baseNum).ToUpper();
      hexNumber = hexNumber.PadLeft(length, '0');
      Numbers.Add(hexNumber);
    }
  }

  private void RandomizeWords()
  {
    for (int i = 0; i < columns; i++)
    {
      for (int j = 0; j < rows; j++)
      {
        if (i == FI && j == FJ) continue;
        if (i == SI && j == SJ) continue;

        textTable.SetFieldContext(i, j, Numbers[UnityEngine.Random.Range(0, Numbers.Count)]);
      }
    }
  }

  private void StartGame()
  {
    if (!newWords) return;

    FI = UnityEngine.Random.Range(0, columns);
    FJ = UnityEngine.Random.Range(0, rows);
    do
    {
      SI = UnityEngine.Random.Range(0, columns);
      SJ = UnityEngine.Random.Range(0, rows);
    } while (SI == FI && SJ == FJ);

    firstWord.text = Numbers[UnityEngine.Random.Range(0, Numbers.Count)];
    do
    {
      secondWord.text = Numbers[UnityEngine.Random.Range(0, Numbers.Count)];
    } while (firstWord.text == secondWord.text);

    textTable.SetFieldContext(FI, FJ, firstWord.text);
    textTable.SetFieldContext(SI, SJ, secondWord.text);
    newWords = false;
  }

  #endregion

  #region Мышь

  /// <summary>Вызывается компонентом WordCell при клике по клетке поля.</summary>
  public void OnCellClicked(int i, int j)
  {
    if (endGame) return;
    if (!InBounds(i, j)) return;

    switch (states[i, j])
    {
      case CellState.Idle:
        if (!HasState(CellState.First))
        {
          SetState(i, j, CellState.First);
        }
        else if (!HasState(CellState.Second))
        {
          SetState(i, j, CellState.Second);
        }
        else
        {
          // Оба цвета уже стоят — начинаем выбор заново с этой клетки.
          ClearSelection();
          SetState(i, j, CellState.First);
        }
        break;

      case CellState.First:
        // Второй клик по синей клетке — она становится красной.
        ClearStates(CellState.Second);
        SetState(i, j, CellState.Second);
        break;

      case CellState.Second:
        // Третий клик — клетка снова серая.
        SetState(i, j, CellState.Idle);
        break;
    }
  }

  private bool InBounds(int i, int j)
  {
    return i >= 0 && i < columns && j >= 0 && j < rows;
  }

  private bool HasState(CellState state)
  {
    return FindState(state).x >= 0;
  }

  private Vector2Int FindState(CellState state)
  {
    EnsureStates();
    for (int i = 0; i < columns; i++)
    {
      for (int j = 0; j < rows; j++)
      {
        if (states[i, j] == state) return new Vector2Int(i, j);
      }
    }
    return new Vector2Int(-1, -1);
  }

  private void SetState(int i, int j, CellState state)
  {
    if (!InBounds(i, j)) return;

    EnsureStates();
    states[i, j] = state;
    textTable.SetFieldColor(i, j, ColorOf(state));

    if (checkButton != null) checkButton.interactable = HasState(CellState.First) && HasState(CellState.Second);
  }

  private Color ColorOf(CellState state)
  {
    switch (state)
    {
      case CellState.First: return firstColor;
      case CellState.Second: return secondColor;
      default: return idleColor;
    }
  }

  private void ClearStates(CellState state)
  {
    EnsureStates();
    for (int i = 0; i < columns; i++)
    {
      for (int j = 0; j < rows; j++)
      {
        if (states[i, j] == state) SetState(i, j, CellState.Idle);
      }
    }
  }

  public void ClearSelection()
  {
    ResetFieldColors();
  }

  private void ResetFieldColors()
  {
    for (int i = 0; i < columns; i++)
    {
      for (int j = 0; j < rows; j++)
      {
        SetState(i, j, CellState.Idle);
      }
    }
  }

  #endregion

  #region Проверка и таймер

  /// <summary>Кнопка «Проверить».</summary>
  public void CheckAnswer()
  {
    if (endGame) return;
    if (!HasState(CellState.First) || !HasState(CellState.Second)) return;

    Vector2Int first = FindState(CellState.First);
    Vector2Int second = FindState(CellState.Second);

    bool firstOk = firstWord.text == textTable.GetField(first.x, first.y).text;
    bool secondOk = secondWord.text == textTable.GetField(second.x, second.y).text;

    if (firstOk && secondOk)
    {
      endGame = true;
      if (checkButton != null) checkButton.interactable = false;
      WinStuffs.Invoke();
      Debug.Log("Win");
      Finished?.Invoke(MinigameResult.Win);
      return;
    }

    // Неверно: штраф по времени и сброс выбора, раунд остаётся тем же.
    timer -= wrongPenalty;
    if (timer < 0f) timer = 0f;
    UpdateTimerText();
    FlashTimer();
    ClearSelection();

    if (timer <= 0f)
    {
      LoseGame();
    }
  }

  public void StartAgain()
  {
    StartRound();
  }

  private void StartTimer()
  {
    if (timerRoutine != null) StopCoroutine(timerRoutine);
    timerRoutine = StartCoroutine(TimerRoutine());
  }

  private IEnumerator TimerRoutine()
  {
    while (!endGame && timer > 0f)
    {
      yield return new WaitForSeconds(1f);
      if (endGame) break;

      timer -= 1f;
      if (timer <= 0f)
      {
        timer = 0f;
        UpdateTimerText();
        LoseGame();
        break;
      }
      UpdateTimerText();
    }
    timerRoutine = null;
  }

  private void UpdateTimerText()
  {
    if (TimerField != null) TimerField.text = Mathf.CeilToInt(Mathf.Max(0f, timer)).ToString();
  }

  private void FlashTimer()
  {
    if (TimerField == null) return;
    if (flashRoutine != null) StopCoroutine(flashRoutine);
    flashRoutine = StartCoroutine(FlashTimerRoutine());
  }

  private IEnumerator FlashTimerRoutine()
  {
    TimerField.color = secondColor;
    yield return new WaitForSeconds(0.35f);
    TimerField.color = timerBaseColor;
    flashRoutine = null;
  }

  private void LoseGame()
  {
    if (endGame) return;
    endGame = true;
    if (checkButton != null) checkButton.interactable = false;
    if (timerRoutine != null)
    {
      StopCoroutine(timerRoutine);
      timerRoutine = null;
    }
    LoseStuffs.Invoke();
    Debug.LogWarning("Game Over");
    Finished?.Invoke(MinigameResult.Lose);
  }

  private void StartShuffle()
  {
    if (shuffleRoutine != null) StopCoroutine(shuffleRoutine);
    shuffleRoutine = StartCoroutine(ShuffleLoop());
  }

  private IEnumerator ShuffleLoop()
  {
    while (true)
    {
      yield return new WaitForSeconds(refreshInterval);

      if (endGame) continue;

      RandomizeWords();
    }
  }

  #endregion
}
