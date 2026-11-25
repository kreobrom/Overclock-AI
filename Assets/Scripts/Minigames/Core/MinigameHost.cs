using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class MinigameHost : MonoBehaviour
{
  [Header("Данные")]
  public MinigameDatabase database;

  [Header("Награда")]
  public MinigameRewardScreen rewardScreenPrefab;
  public Resourses resourses;

  [Header("Звук")]
  public AudioSource sfx;
  public AudioClip uiClick;
  public AudioClip mistake;
  public AudioClip win;
  public AudioClip lose;

  [Header("Сцена")]
  public Transform minigameParent;
  public MinigameSelectionUI selectionUI;

  public int choiceCount = 3;
  public bool showSelectionOnStart = true;

  [Header("Доступность")]
  [Tooltip("Игры, открытые с самого начала. Пустой список = доступны все игры и все сложности")]
  public List<MinigameConfig> initialGames = new List<MinigameConfig>();
  [Tooltip("Сколько пресетов сложности доступно изначально (остальные открывают узлы дерева)")]
  public int initialDifficulties = 2;

  public event Action<MinigameResult> MinigameFinished;

  // монеты и опыт для начисления; фреймворк сам экономику не знает
  public event Action<int, int> RewardsClaimed;

  private readonly Dictionary<MinigameConfig, IMinigame> instances = new Dictionary<MinigameConfig, IMinigame>();
  private readonly HashSet<MinigameConfig> openGames = new HashSet<MinigameConfig>();
  private readonly Dictionary<MinigameConfig, int> difficultyLevels = new Dictionary<MinigameConfig, int>();
  private bool gated;
  private int bonusDifficulties;
  private IMinigame currentGame;
  private MinigameChoice currentChoice;
  private MinigameRewardScreen rewardScreen;
  private int pendingMoney;
  private int pendingExperience;

  // тренировка: бесплатных наград нет, победа копит бонус к деньгам заказов на следующий день
  private bool training;
  private float choiceBonus;
  private float bonusSum;
  private int bonusDay = -1;

  // данные для окна тренировок
  public IEnumerable<MinigameConfig> OpenGames
  {
    get
    {
      if (!gated) return database.configs.Where(config => config != null).OrderBy(config => config.order);
      return openGames.OrderBy(config => config.order);
    }
  }

  public bool IsTraining => training;

  public bool IsPresetOpen(MinigameConfig config, int preset)
  {
    if (!gated) return true;
    return difficultyLevels.TryGetValue(config, out int level) && preset < level;
  }

  private void Awake()
  {
    gated = initialGames != null && initialGames.Count > 0;
    if (gated)
    {
      for (int i = 0; i < initialGames.Count; i++) OpenGame(initialGames[i]);
    }

    Debug.Log("[MinigameHost] gated: " + gated + " | игр открыто: " + openGames.Count + " | сложностей: " + initialDifficulties);
  }

  // открывает мини-игру в окне задач (вызывается узлами дерева)
  public void OpenGame(MinigameConfig config)
  {
    if (config == null || openGames.Contains(config)) return;

    openGames.Add(config);
    difficultyLevels[config] = Mathf.Min(initialDifficulties + bonusDifficulties, config.PresetCount);
  }

  // добавляет сложностей всем уже открытым играм (вызывается узлами дерева)
  public void AddDifficulties(int count)
  {
    if (count <= 0 || !gated) return;

    bonusDifficulties += count;

    foreach (MinigameConfig config in openGames)
    {
      difficultyLevels[config] = Mathf.Min(initialDifficulties + bonusDifficulties, config.PresetCount);
    }
  }

  private void Start()
  {
    if (showSelectionOnStart) ShowSelection();
  }

    public void ShowSelection()
    {
        CloseCurrentGame();

        // Вызываем окно, передавая ему данные, собранные из базы
        selectionUI.Show(BuildPayload(), OnChoicePicked);
    }

    // Собираем данные для UI, переводя их в формат сервера
    private SelectionPayload BuildPayload()
    {
        SelectionPayload payload = new SelectionPayload();
        payload.title = "ВЫБЕРИ ЗАДАЧУ";
        payload.cards = new List<SelectionCardData>();

        List<MinigameChoice> choices = BuildChoices();

        // Запоминаем, какой выбор скрывается за какой карточкой
        // Так как ID в SelectionCardData — это строка, используем индекс
        currentChoicesMap.Clear();

        for (int i = 0; i < choices.Count; i++)
        {
            MinigameChoice choice = choices[i];
            MinigameCard cardData = choice.config.GetCard(choice.presetIndex);

            SelectionCardData data = new SelectionCardData();
            data.id = i.ToString(); // Сохраняем индекс выбора
            data.title = choice.config.displayName;
            data.presetName = cardData.presetName;
            data.field = cardData.field;
            data.rules = cardData.rules;
            data.reward = "+" + cardData.moneyReward + " монет · +" + cardData.experienceReward + " XP";
            data.hint = "НАЧАТЬ";

            data.description = choice.config.description;

            payload.cards.Add(data);
            currentChoicesMap[data.id] = choice; // Запоминаем связь
        }

        return payload;
    }

    // Словарь для связи ID карточки и реального выбора игры
    private Dictionary<string, MinigameChoice> currentChoicesMap = new Dictionary<string, MinigameChoice>();

    // Вызывается, когда игрок кликнул по карточке
    private void OnChoicePicked(SelectionCardData data)
    {
        if (currentChoicesMap.TryGetValue(data.id, out MinigameChoice choice))
        {
            PlaySound(uiClick);
            Play(choice);
        }
    }

    // пул сложностей всех игр каталога, из него случайно добираем карточки
    public List<MinigameChoice> BuildChoices()
  {
    List<MinigameChoice> pool = CollectChoices();
    List<MinigameChoice> choices = new List<MinigameChoice>();
    int count = Mathf.Min(choiceCount, pool.Count);

    for (int i = 0; i < count; i++)
    {
      int index = UnityEngine.Random.Range(0, pool.Count);
      choices.Add(pool[index]);
      pool.RemoveAt(index);
    }

    return choices;
  }

  public void Play(MinigameChoice choice)
  {
    // старт мини-игры стоит 1 очко действий
    if (resourses != null && !resourses.SpendActionPoints(1))
    {
      PlaySound(mistake);
      return;
    }

    IMinigame game = GetOrCreate(choice.config);
    if (game == null) return;

    CloseCurrentGame();
    currentGame = game;
    currentChoice = choice;

    (game as MonoBehaviour).gameObject.SetActive(true);
    choice.config.ApplyTo(game, choice.presetIndex);
    selectionUI.Hide();
  }

  // тренировка: 1 очко действий при входе, экрана награды нет — бонус учитывается в ShowReward
  public void PlayTraining(MinigameChoice choice, float bonus)
  {
    if (resourses == null || !resourses.SpendActionPoints(1))
    {
      PlaySound(mistake);
      return;
    }

    IMinigame game = GetOrCreate(choice.config);
    if (game == null) return;

    CloseCurrentGame();
    currentGame = game;
    currentChoice = choice;
    training = true;
    choiceBonus = bonus;

    (game as MonoBehaviour).gameObject.SetActive(true);
    choice.config.ApplyTo(game, choice.presetIndex);
  }

  public void CloseCurrentGame()
  {
    if (currentGame == null) return;

    (currentGame as MonoBehaviour).gameObject.SetActive(false);
    currentGame = null;
  }

  // пул сложностей открытых игр; в режиме ограничений чужие игры и лишние сложности не попадают
  private List<MinigameChoice> CollectChoices()
  {
    List<MinigameChoice> pool = new List<MinigameChoice>();

    for (int i = 0; i < database.configs.Count; i++)
    {
      MinigameConfig config = database.configs[i];
      if (config == null || config.prefab == null) continue;

      if (gated && !openGames.Contains(config)) continue;

      int level = gated && difficultyLevels.TryGetValue(config, out int value)
        ? Mathf.Min(value, config.PresetCount)
        : config.PresetCount;

      for (int preset = 0; preset < level; preset++) pool.Add(new MinigameChoice(config, preset));
    }

    return pool;
  }

  private IMinigame GetOrCreate(MinigameConfig config)
  {
    IMinigame cached;
    if (instances.TryGetValue(config, out cached)) return cached;

    GameObject instance = Instantiate(config.prefab, minigameParent);
    instance.name = config.prefab.name;

    IMinigame game = FindMinigame(instance);
    if (game == null)
    {
      Debug.LogError("В префабе " + config.prefab.name + " нет компонента IMinigame", config);
      Destroy(instance);
      return null;
    }

    game.Finished += OnMinigameFinished;
    instance.SetActive(false);

    instances[config] = game;
    return game;
  }

  private static IMinigame FindMinigame(GameObject root)
  {
    MonoBehaviour[] behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);

    foreach (MonoBehaviour behaviour in behaviours)
    {
      IMinigame game = behaviour as IMinigame;
      if (game != null) return game;
    }

    return null;
  }

  private void OnMinigameFinished(MinigameResult result)
  {
    CloseCurrentGame();

    if (training)
    {
      if (result == MinigameResult.Win)
      {
        bonusSum += choiceBonus;
        if (resourses != null) bonusDay = resourses.Day + 1;
        PlaySound(win);
      }
      else if (result == MinigameResult.Lose)
      {
        PlaySound(lose);
      }

      MinigameFinished?.Invoke(result);
      training = false;
      return;
    }

    MinigameFinished?.Invoke(result);

    if (result == MinigameResult.Aborted)
    {
      ShowSelection();
      return;
    }

    if (rewardScreenPrefab == null)
    {
      Debug.LogWarning("MinigameHost: rewardScreenPrefab не назначен — экран награды пропущен");
      ShowSelection();
      return;
    }

    ShowReward(result);
  }

  private void ShowReward(MinigameResult result)
  {
    if (rewardScreen == null)
    {
      GameObject instance = Instantiate(rewardScreenPrefab.gameObject, transform);
      instance.name = rewardScreenPrefab.name;
      rewardScreen = instance.GetComponent<MinigameRewardScreen>();
      if (rewardScreen == null)
      {
        Debug.LogError("В префабе " + rewardScreenPrefab.name + " нет компонента MinigameRewardScreen", this);
        Destroy(instance);
        ShowSelection();
        return;
      }
    }

    pendingMoney = 0;
    pendingExperience = 0;

    if (result == MinigameResult.Win && currentChoice.config != null)
    {
      MinigameCard card = currentChoice.config.GetCard(currentChoice.presetIndex);

      // заказ сначала приводит пользователей (в пределах мощности серверов),
      // и награда растёт от нового значения
      int users = 0;
      if (resourses != null && currentChoice.config.users > 0)
      {
        resourses.Users = Mathf.Min(resourses.Users + currentChoice.config.users, resourses.MaxUsers);
        users = resourses.Users;
      }

      // множитель пользователей: MuMoney = (U/100)^0.7, MuXp = (U/100)^0.5
      float muMoney = Mathf.Pow(users / 100f, 0.7f);
      float muXp = Mathf.Pow(users / 100f, 0.5f);

      // бонус тренировок действует весь следующий игровой день
      float trainingBonus = resourses != null && resourses.Day == bonusDay ? bonusSum : 0f;

      pendingMoney = Mathf.RoundToInt(card.moneyReward * muMoney * (1f + trainingBonus));
      pendingExperience = Mathf.RoundToInt(card.experienceReward * muXp);
    }

    if (result == MinigameResult.Win) PlaySound(win);
    else PlaySound(lose);

    rewardScreen.Show(result, pendingMoney, pendingExperience, OnRewardClaimed);
  }

  private void PlaySound(AudioClip clip)
  {
    if (sfx != null && clip != null) sfx.PlayOneShot(clip);
  }

  private void OnRewardClaimed()
  {
    rewardScreen.Hide();

    if (RewardsClaimed != null && (pendingMoney != 0 || pendingExperience != 0))
      RewardsClaimed.Invoke(pendingMoney, pendingExperience);

    pendingMoney = 0;
    pendingExperience = 0;

    ShowSelection();
  }
}
