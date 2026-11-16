using System;
using System.Collections.Generic;
using UnityEngine;

public class MinigameHost : MonoBehaviour
{
  [Header("Данные")]
  public MinigameDatabase database;

  [Header("Сцена")]
  public Transform minigameParent;
  public MinigameSelectionUI selectionUI;

  public int choiceCount = 3;
  public bool showSelectionOnStart = true;

  public event Action<MinigameResult> MinigameFinished;

  private readonly Dictionary<MinigameConfig, IMinigame> instances = new Dictionary<MinigameConfig, IMinigame>();
  private IMinigame currentGame;

  private void Start()
  {
    if (showSelectionOnStart) ShowSelection();
  }

  public void ShowSelection()
  {
    CloseCurrentGame();
    selectionUI.Show(BuildChoices(), OnChoicePicked);
  }

  // пока берём сложности первой игры каталога, рандом по всем играм позже
  public List<MinigameChoice> BuildChoices()
  {
    List<MinigameChoice> choices = new List<MinigameChoice>();
    MinigameConfig config = database.Get(0);
    if (config == null || config.presets.Count == 0) return choices;

    List<DifficultyPreset> pool = new List<DifficultyPreset>(config.presets);
    int count = Mathf.Min(choiceCount, pool.Count);

    for (int i = 0; i < count; i++)
    {
      int index = UnityEngine.Random.Range(0, pool.Count);
      choices.Add(new MinigameChoice(config, pool[index]));
      pool.RemoveAt(index);
    }

    return choices;
  }

  public void Play(MinigameConfig config, DifficultyPreset preset)
  {
    IMinigame game = GetOrCreate(config);
    if (game == null) return;

    CloseCurrentGame();
    currentGame = game;

    (game as MonoBehaviour).gameObject.SetActive(true);
    game.ApplyPreset(preset);
    selectionUI.Hide();
  }

  public void CloseCurrentGame()
  {
    if (currentGame == null) return;

    (currentGame as MonoBehaviour).gameObject.SetActive(false);
    currentGame = null;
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

  private void OnChoicePicked(MinigameChoice choice)
  {
    Play(choice.config, choice.preset);
  }

  private void OnMinigameFinished(MinigameResult result)
  {
    CloseCurrentGame();
    MinigameFinished?.Invoke(result);
    ShowSelection();
  }
}
