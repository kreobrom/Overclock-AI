using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class RecyclingSetup
{
  private const string PrefabPath = "Assets/OverClock AI/Prefabs/Eugen/Recycling.prefab";
  private const string ScenePath = "Assets/OverClock AI/Scenes/RecyclingScene.unity";
  private const string ConfigPath = "Assets/OverClock AI/Configs/Minigames/Recycling.asset";
  private const string DatabasePath = "Assets/OverClock AI/Configs/MinigameDatabase.asset";
  private const string SpriteFolder = "Assets/OverClock AI/Sprites/Recycling";

  // поднимай, когда меняешь сборщик: тогда сцена и префаб пересоберутся сами
  private const int BuildVersion = 4;
  private const string BuildVersionKey = "Recycling.BuildVersion";

  private const float PlatformWidth = 280f;
  private const float PlatformHeight = 28f;
  private const float PlatformY = 130f;
  private const float BlockWidth = 200f;
  private const float BlockHeight = 100f;

  private static readonly Color BackgroundColor = new Color(0.04f, 0.06f, 0.09f, 1f);
  private static readonly Color PaperColor = new Color(0.9f, 0.94f, 1f, 1f);
  private static readonly Color MutedColor = new Color(0.55f, 0.62f, 0.72f, 1f);
  private static readonly Color AccentColor = new Color(0.36f, 0.86f, 0.56f, 1f);

  [MenuItem("Overclock/Собрать сцену переработки")]
  public static void Build()
  {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

    EnsureFolder("Assets/OverClock AI", "Sprites");
    EnsureFolder("Assets/OverClock AI/Sprites", "Recycling");
    EnsureFolder("Assets/OverClock AI/Configs", "Minigames");

    Sprite block = CreateBlockSprite(SpriteFolder + "/Block.png");
    Sprite platform = CreateRoundedSolidSprite(SpriteFolder + "/Platform.png", 512, 64, 30f);
    Sprite wheel = CreateDiscSprite(SpriteFolder + "/Wheel.png");

    Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    Recycling game = BuildView(block, platform, wheel);

    GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(game.gameObject, PrefabPath, InteractionMode.AutomatedAction);
    // связанный объект остался бы в сцене вместе с инстансом из BuildScene
    Object.DestroyImmediate(game.gameObject);

    GameObject view = BuildScene(scene);
    CreateConfig(prefab);
    AddToDatabase();

    EditorSceneManager.SaveScene(scene, ScenePath);
    AddToBuildSettings();

    Selection.activeGameObject = view;
    EditorPrefs.SetInt(BuildVersionKey, BuildVersion);
    Debug.Log("Переработка собрана: " + PrefabPath + ", " + ScenePath + ", " + ConfigPath);
  }

  public static bool NeedsBuild()
  {
    if (!SceneExists()) return true;
    if (!PrefabIsCurrent()) return true;
    if (AssetDatabase.LoadAssetAtPath<RecyclingConfig>(ConfigPath) == null) return true;
    if (!DatabaseHasConfig()) return true;

    return EditorPrefs.GetInt(BuildVersionKey, 0) < BuildVersion;
  }

  public static bool SceneExists()
  {
    return File.Exists(ScenePath);
  }

  public static bool PrefabIsCurrent()
  {
    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
    if (prefab == null) return false;

    Recycling game = prefab.GetComponent<Recycling>();
    return game != null
        && game.playArea != null
        && game.platform != null
        && game.fallingRoot != null
        && game.stackRoot != null
        && game.line != null
        && game.flash != null
        && game.blockSprite != null
        && game.platform.GetComponent<RecyclingPlatformInput>() != null;
  }

  private static bool DatabaseHasConfig()
  {
    MinigameDatabase database = AssetDatabase.LoadAssetAtPath<MinigameDatabase>(DatabasePath);
    RecyclingConfig config = AssetDatabase.LoadAssetAtPath<RecyclingConfig>(ConfigPath);

    if (database == null || config == null) return false;
    if (database.configs == null) return false;

    return database.configs.Contains(config);
  }

  private static Recycling BuildView(Sprite blockSprite, Sprite platformSprite, Sprite wheelSprite)
  {
    GameObject root = new GameObject("Recycling");
    Recycling game = root.AddComponent<Recycling>();

    AudioSource audioSource = root.AddComponent<AudioSource>();
    audioSource.playOnAwake = false;
    audioSource.spatialBlend = 0f;

    GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
    canvasGo.transform.SetParent(root.transform, false);

    Canvas canvas = canvasGo.AddComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;

    CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(1920f, 1080f);
    scaler.matchWidthOrHeight = 0.5f;

    canvasGo.AddComponent<GraphicRaycaster>();

    Image background = CreateImage("Background", canvasGo.transform, BackgroundColor);
    Stretch(background.rectTransform);

    RectTransform playArea = CreateRect("PlayArea", canvasGo.transform);
    Stretch(playArea);

    Image ground = CreateImage("Ground", playArea, new Color(0.4f, 0.46f, 0.56f, 0.75f));
    Place(ground.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1920f, 3f));

    RectTransform fallingRoot = CreateRect("Falling", playArea);
    Stretch(fallingRoot);

    Image platformImage = CreateImage("Platform", playArea, new Color(0.08f, 0.09f, 0.12f), platformSprite);
    Place(platformImage.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, PlatformY), new Vector2(PlatformWidth, PlatformHeight));
    platformImage.raycastTarget = true;

    RecyclingPlatformInput platformInput = platformImage.gameObject.AddComponent<RecyclingPlatformInput>();
    platformInput.game = game;

    CreateWheel("WheelLeft", platformImage.rectTransform, wheelSprite, new Vector2(-PlatformWidth * 0.38f, -PlatformHeight * 0.9f));
    CreateWheel("WheelRight", platformImage.rectTransform, wheelSprite, new Vector2(PlatformWidth * 0.38f, -PlatformHeight * 0.9f));

    RectTransform stackRoot = CreateRect("Stack", platformImage.rectTransform);
    stackRoot.anchorMin = new Vector2(0.5f, 0.5f);
    stackRoot.anchorMax = new Vector2(0.5f, 0.5f);
    stackRoot.pivot = new Vector2(0.5f, 0.5f);
    stackRoot.anchoredPosition = Vector2.zero;
    stackRoot.sizeDelta = Vector2.zero;

    // линия рисуется поверх падающих блоков, как на схеме
    Image line = CreateImage("Line", playArea, new Color(1f, 0.22f, 0.22f, 0.9f));
    Place(line.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1920f, 4f));
    line.enabled = false;

    Image flash = CreateImage("Flash", canvasGo.transform, new Color(0.3f, 1f, 0.45f, 0f));
    Stretch(flash.rectTransform);

    TextMeshProUGUI title = CreateText("Title", canvasGo.transform, "ПЕРЕРАБОТКА", 44f, PaperColor);
    title.fontStyle = FontStyles.Bold;
    title.alignment = TextAlignmentOptions.Left;
    Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -48f), new Vector2(800f, 60f));

    TextMeshProUGUI score = CreateText("Score", canvasGo.transform, "ОЧКИ 0 / 80", 40f, PaperColor);
    score.fontStyle = FontStyles.Bold;
    Place(score.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(700f, 60f));

    TextMeshProUGUI time = CreateText("Time", canvasGo.transform, "60 С", 40f, AccentColor);
    time.fontStyle = FontStyles.Bold;
    time.alignment = TextAlignmentOptions.Right;
    Place(time.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -48f), new Vector2(400f, 60f));

    TextMeshProUGUI stack = CreateText("StackInfo", canvasGo.transform, "НА ПЛАТФОРМЕ 0 / 7   ·   ПРОДАЖА +0", 26f, MutedColor);
    Place(stack.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(1000f, 40f));

    TextMeshProUGUI hint = CreateText("Hint", canvasGo.transform, "ЛКМ — тяни платформу   ·   ПКМ — продать всё", 24f, MutedColor);
    Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(1100f, 40f));

    Image exitImage = CreateImage("ExitButton", canvasGo.transform, new Color(0.16f, 0.2f, 0.28f));
    Place(exitImage.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-80f, 46f), new Vector2(220f, 60f));
    exitImage.raycastTarget = true;

    Button exitButton = exitImage.gameObject.AddComponent<Button>();
    exitButton.targetGraphic = exitImage;
    UnityEventTools.AddPersistentListener(exitButton.onClick, game.RequestAbort);

    TextMeshProUGUI exitLabel = CreateText("Label", exitImage.transform, "ВЫЙТИ", 26f, PaperColor);
    Stretch(exitLabel.rectTransform);

    RectTransform popupRoot = CreateRect("Popups", canvasGo.transform);
    Stretch(popupRoot);

    RectTransform resultRoot = CreateRect("Result", canvasGo.transform);
    Stretch(resultRoot);

    Image resultBackground = resultRoot.gameObject.AddComponent<Image>();
    resultBackground.color = new Color(0.01f, 0.02f, 0.03f, 0.88f);
    resultBackground.raycastTarget = true;

    TextMeshProUGUI resultField = CreateText("ResultText", resultRoot, "ПОБЕДА", 64f, PaperColor);
    Place(resultField.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1200f, 320f));

    Image restartImage = CreateImage("RestartButton", resultRoot, new Color(0.2f, 0.55f, 0.9f));
    Place(restartImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-190f, -180f), new Vector2(320f, 76f));
    restartImage.raycastTarget = true;

    Button restartButton = restartImage.gameObject.AddComponent<Button>();
    restartButton.targetGraphic = restartImage;
    UnityEventTools.AddPersistentListener(restartButton.onClick, game.StartRound);

    TextMeshProUGUI restartLabel = CreateText("Label", restartImage.transform, "ЗАНОВО", 30f, PaperColor);
    Stretch(restartLabel.rectTransform);

    Image resultExitImage = CreateImage("ResultExitButton", resultRoot, new Color(0.28f, 0.16f, 0.2f));
    Place(resultExitImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(190f, -180f), new Vector2(320f, 76f));
    resultExitImage.raycastTarget = true;

    Button resultExitButton = resultExitImage.gameObject.AddComponent<Button>();
    resultExitButton.targetGraphic = resultExitImage;
    UnityEventTools.AddPersistentListener(resultExitButton.onClick, game.RequestAbort);

    TextMeshProUGUI resultExitLabel = CreateText("Label", resultExitImage.transform, "ВЫЙТИ", 30f, PaperColor);
    Stretch(resultExitLabel.rectTransform);

    resultRoot.gameObject.SetActive(false);

    game.playArea = playArea;
    game.platform = platformImage.rectTransform;
    game.fallingRoot = fallingRoot;
    game.stackRoot = stackRoot;
    game.line = line;
    game.flash = flash;
    game.blockSprite = blockSprite;
    game.blockColor = AccentColor;
    game.stackColor = new Color(0.9f, 0.95f, 1f, 1f);
    game.missedColor = new Color(0.95f, 0.3f, 0.3f, 1f);
    game.blockSize = new Vector2(BlockWidth, BlockHeight);
    game.platformWidth = PlatformWidth;
    game.platformHeight = PlatformHeight;
    game.platformY = PlatformY;
    game.maxStack = 7;
    game.saleValues = new[] { 0, 1, 2, 6, 10, 15, 22, 30 };
    game.roundTime = 60f;
    game.targetScore = 80;
    game.fallSpeed = 300f;
    game.moneyReward = 80;
    game.experienceReward = 10;
    game.scoreField = score;
    game.timeField = time;
    game.stackField = stack;
    game.resultRoot = resultRoot.gameObject;
    game.resultField = resultField;
    game.restartButton = restartButton;
    game.exitButton = exitButton;
    game.popupRoot = popupRoot;
    game.audioSource = audioSource;
    game.autoStart = true;

    return game;
  }

  private static void CreateWheel(string name, Transform parent, Sprite sprite, Vector2 position)
  {
    Image wheel = CreateImage(name, parent, new Color(0.62f, 0.68f, 0.78f), sprite);
    Place(wheel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(30f, 30f));
  }

  private static GameObject BuildScene(Scene scene)
  {
    GameObject cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
    cameraGo.tag = "MainCamera";
    cameraGo.transform.position = new Vector3(0f, 1f, -10f);

    Camera camera = cameraGo.GetComponent<Camera>();
    camera.clearFlags = CameraClearFlags.SolidColor;
    camera.backgroundColor = BackgroundColor;

    GameObject eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
    InputSystemUIInputModule module = ObjectFactory.AddComponent<InputSystemUIInputModule>(eventSystemGo);
    module.AssignDefaultActions();

    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
    GameObject view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);

    EditorSceneManager.MarkSceneDirty(scene);
    return view;
  }

  private static void CreateConfig(GameObject prefab)
  {
    RecyclingConfig config = AssetDatabase.LoadAssetAtPath<RecyclingConfig>(ConfigPath);

    if (config == null)
    {
      config = ScriptableObject.CreateInstance<RecyclingConfig>();
      AssetDatabase.CreateAsset(config, ConfigPath);
    }

    config.id = "recycling";
    config.displayName = "Переработка";
    config.description = "Двигай платформу мышью, лови падающие блоки и продавай стопку правой кнопкой. Промах ниже красной линии сжигает всё непроданное.";
    config.prefab = prefab;
    config.order = 4;

    // сложности отличаются только целью по очкам и скоростью падения
    config.presets = new List<RecyclingDifficulty>
    {
      new RecyclingDifficulty
      {
        id = "easy",
        displayName = "Легко",
        roundTime = 60f,
        targetScore = 50,
        fallSpeed = 240f,
        moneyReward = 80,
        experienceReward = 10,
      },
      new RecyclingDifficulty
      {
        id = "normal",
        displayName = "Средне",
        roundTime = 60f,
        targetScore = 80,
        fallSpeed = 300f,
        moneyReward = 130,
        experienceReward = 18,
      },
      new RecyclingDifficulty
      {
        id = "hard",
        displayName = "Сложно",
        roundTime = 60f,
        targetScore = 110,
        fallSpeed = 380f,
        moneyReward = 190,
        experienceReward = 28,
      },
      new RecyclingDifficulty
      {
        id = "extreme",
        displayName = "Экстрим",
        roundTime = 60f,
        targetScore = 150,
        fallSpeed = 460f,
        moneyReward = 260,
        experienceReward = 42,
      },
      new RecyclingDifficulty
      {
        id = "impossible",
        displayName = "Невозможно",
        roundTime = 60f,
        targetScore = 200,
        fallSpeed = 560f,
        moneyReward = 340,
        experienceReward = 60,
      },
    };

    EditorUtility.SetDirty(config);
    AssetDatabase.SaveAssets();
  }

  private static void AddToDatabase()
  {
    MinigameDatabase database = AssetDatabase.LoadAssetAtPath<MinigameDatabase>(DatabasePath);
    RecyclingConfig config = AssetDatabase.LoadAssetAtPath<RecyclingConfig>(ConfigPath);

    if (database == null)
    {
      Debug.LogWarning("Переработка: не найден каталог мини-игр " + DatabasePath);
      return;
    }

    if (config == null) return;
    if (database.configs == null) database.configs = new List<MinigameConfig>();
    if (database.configs.Contains(config)) return;

    database.configs.Add(config);
    EditorUtility.SetDirty(database);
    AssetDatabase.SaveAssets();
  }

  private static void AddToBuildSettings()
  {
    List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
    if (scenes.Exists(scene => scene.path == ScenePath)) return;

    scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
    EditorBuildSettings.scenes = scenes.ToArray();
    AssetDatabase.SaveAssets();
  }

  #region Спрайты

  private static Sprite CreateBlockSprite(string path)
  {
    const int width = 256;
    const int height = 128;
    const float radius = 22f;
    const float border = 7f;

    Color32[] pixels = new Color32[width * height];

    for (int y = 0; y < height; y++)
    {
      for (int x = 0; x < width; x++)
      {
        float distance = RoundedDistance(x, y, width, height, radius);
        float inside = Mathf.Clamp01(0.5f - distance);
        float inner = Mathf.Clamp01(0.5f + distance + border);
        float borderMask = inside * inner;
        float fillMask = inside * (1f - inner);

        pixels[y * width + x] = White(Mathf.Max(borderMask, fillMask * 0.16f));
      }
    }

    return WriteSprite(path, width, height, pixels, Vector4.zero);
  }

  private static Sprite CreateRoundedSolidSprite(string path, int width, int height, float radius)
  {
    Color32[] pixels = new Color32[width * height];

    for (int y = 0; y < height; y++)
    {
      for (int x = 0; x < width; x++)
      {
        float distance = RoundedDistance(x, y, width, height, radius);
        pixels[y * width + x] = White(Mathf.Clamp01(0.5f - distance));
      }
    }

    return WriteSprite(path, width, height, pixels, Vector4.zero);
  }

  private static Sprite CreateDiscSprite(string path)
  {
    const int size = 128;
    Color32[] pixels = new Color32[size * size];
    float center = size * 0.5f;
    float radius = center - 1f;

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float dx = x + 0.5f - center;
        float dy = y + 0.5f - center;
        float distance = Mathf.Sqrt(dx * dx + dy * dy);

        pixels[y * size + x] = White(Mathf.Clamp01(radius - distance + 0.5f));
      }
    }

    return WriteSprite(path, size, size, pixels, Vector4.zero);
  }

  private static float RoundedDistance(float x, float y, int width, int height, float radius)
  {
    float halfWidth = width * 0.5f;
    float halfHeight = height * 0.5f;
    float dx = Mathf.Abs(x + 0.5f - halfWidth) - (halfWidth - radius);
    float dy = Mathf.Abs(y + 0.5f - halfHeight) - (halfHeight - radius);
    float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));

    return Mathf.Min(Mathf.Max(dx, dy), 0f) + outside - radius;
  }

  private static Sprite WriteSprite(string path, int width, int height, Color32[] pixels, Vector4 border)
  {
    Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
    texture.SetPixels32(pixels);
    texture.Apply();

    File.WriteAllBytes(path, texture.EncodeToPNG());
    Object.DestroyImmediate(texture);

    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

    TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
    importer.textureType = TextureImporterType.Sprite;
    importer.spriteImportMode = SpriteImportMode.Single;
    importer.alphaIsTransparency = true;
    importer.mipmapEnabled = false;
    importer.textureCompression = TextureImporterCompression.Uncompressed;
    importer.filterMode = FilterMode.Bilinear;
    importer.wrapMode = TextureWrapMode.Clamp;

    TextureImporterSettings settings = new TextureImporterSettings();
    importer.ReadTextureSettings(settings);
    settings.spriteBorder = border;
    settings.spriteMeshType = SpriteMeshType.FullRect;
    importer.SetTextureSettings(settings);
    importer.SaveAndReimport();

    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
  }

  private static Color32 White(float alpha)
  {
    return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
  }

  #endregion

  #region UI

  private static RectTransform CreateRect(string name, Transform parent)
  {
    GameObject go = new GameObject(name, typeof(RectTransform));
    go.transform.SetParent(parent, false);

    return (RectTransform)go.transform;
  }

  private static Image CreateImage(string name, Transform parent, Color color, Sprite sprite = null)
  {
    RectTransform rect = CreateRect(name, parent);

    Image image = rect.gameObject.AddComponent<Image>();
    image.color = color;
    image.sprite = sprite;
    image.preserveAspect = false;
    image.raycastTarget = false;

    return image;
  }

  private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color)
  {
    RectTransform rect = CreateRect(name, parent);

    TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
    label.font = TMP_Settings.defaultFontAsset;
    label.fontSize = size;
    label.color = color;
    label.alignment = TextAlignmentOptions.Center;
    label.text = text;
    label.raycastTarget = false;

    return label;
  }

  private static void Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
  {
    rect.anchorMin = Vector2.zero;
    rect.anchorMax = Vector2.one;
    rect.offsetMin = new Vector2(left, bottom);
    rect.offsetMax = new Vector2(-right, -top);
  }

  private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
  {
    rect.anchorMin = anchor;
    rect.anchorMax = anchor;
    rect.pivot = pivot;
    rect.anchoredPosition = position;
    rect.sizeDelta = size;
  }

  #endregion

  private static void EnsureFolder(string parent, string name)
  {
    if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
  }
}

// сцену собираем сами после компиляции: не зависим от доступности MCP-моста
[InitializeOnLoad]
public static class RecyclingAutoSetup
{
  static RecyclingAutoSetup()
  {
    if (RecyclingSetup.NeedsBuild()) EditorApplication.update += BuildSceneOnce;
  }

  private static void BuildSceneOnce()
  {
    if (Application.isPlaying) return;
    EditorApplication.update -= BuildSceneOnce;
    if (!RecyclingSetup.NeedsBuild()) return;

    Debug.Log("Переработка: сцена устарела, собираю автоматически");
    RecyclingSetup.Build();
  }
}
