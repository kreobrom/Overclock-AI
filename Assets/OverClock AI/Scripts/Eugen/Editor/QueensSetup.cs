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

public static class QueensSetup
{
  private const string PrefabPath = "Assets/OverClock AI/Prefabs/Eugen/Queens.prefab";
  private const string ScenePath = "Assets/OverClock AI/Scenes/QueensScene.unity";
  private const string SpriteFolder = "Assets/OverClock AI/Sprites/Queens";

  // поднимай, когда меняешь сборщик: тогда сцена и префаб пересоберутся сами
  private const int BuildVersion = 5;
  private const string BuildVersionKey = "Queens.BuildVersion";

  [MenuItem("Overclock/Собрать сцену королев")]
  public static void Build()
  {
    if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

    EnsureFolder("Assets/OverClock AI", "Sprites");
    EnsureFolder("Assets/OverClock AI/Sprites", "Queens");

    Sprite cell = CreateRoundedSprite(SpriteFolder + "/Cell.png", 128, 22f);
    Sprite board = CreateRoundedSprite(SpriteFolder + "/Board.png", 512, 36f);
    Sprite marker = CreateDiscSprite(SpriteFolder + "/Marker.png");
    Sprite cross = CreateCrossSprite(SpriteFolder + "/Cross.png");

    Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
    Queens game = BuildView(cell, board, marker, cross);

    GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(game.gameObject, PrefabPath, InteractionMode.AutomatedAction);
    // связанный объект остался бы в сцене вместе с инстансом из BuildScene
    Object.DestroyImmediate(game.gameObject);

    GameObject view = BuildScene(scene);

    EditorSceneManager.SaveScene(scene, ScenePath);
    AddToBuildSettings();

    Selection.activeGameObject = view;
    EditorPrefs.SetInt(BuildVersionKey, BuildVersion);
    Debug.Log("Королевы собраны: " + PrefabPath + ", " + ScenePath);
  }

  public static bool NeedsBuild()
  {
    if (!SceneExists()) return true;
    if (!PrefabIsCurrent()) return true;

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

    Queens game = prefab.GetComponent<Queens>();
    return game != null && game.boardRoot != null && game.cellSprite != null && game.hintLabel != null && game.resetButton != null && game.boardRoot.GetComponent<QueensBoardInput>() != null;
  }

  private static Queens BuildView(Sprite cell, Sprite board, Sprite marker, Sprite cross)
  {
    GameObject root = new GameObject("Queens");
    Queens game = root.AddComponent<Queens>();

    GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform));
    canvasGo.transform.SetParent(root.transform, false);

    Canvas canvas = canvasGo.AddComponent<Canvas>();
    canvas.renderMode = RenderMode.ScreenSpaceOverlay;

    CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
    scaler.referenceResolution = new Vector2(1920f, 1080f);
    scaler.matchWidthOrHeight = 0.5f;

    canvasGo.AddComponent<GraphicRaycaster>();

    Image background = CreateImage("Background", canvasGo.transform, new Color(0.05f, 0.06f, 0.09f));
    Stretch(background.rectTransform);

    TextMeshProUGUI title = CreateText("Title", canvasGo.transform, "КОРОЛЕВЫ", 52f, Color.white);
    title.fontStyle = FontStyles.Bold;
    title.alignment = TextAlignmentOptions.Left;
    Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -56f), new Vector2(900f, 64f));

    TextMeshProUGUI hint = CreateText("Hint", canvasGo.transform, "по метке в каждой строке, столбце и цветной области — метки не касаются даже углами\nтап — крестик, второй тап — метка · зажми и веди мышью · метка зачёркивает ряд, столбец, цвет и соседей", 22f, new Color(0.62f, 0.66f, 0.74f));
    hint.alignment = TextAlignmentOptions.TopLeft;
    Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(82f, -122f), new Vector2(1500f, 62f));

    TextMeshProUGUI levelField = CreateText("Level", canvasGo.transform, "УРОВЕНЬ 1", 40f, new Color(0.95f, 0.96f, 0.98f));
    levelField.alignment = TextAlignmentOptions.Right;
    Place(levelField.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -56f), new Vector2(600f, 52f));

    TextMeshProUGUI marksField = CreateText("Marks", canvasGo.transform, "МЕТКИ 0 / 10", 34f, new Color(0.36f, 0.84f, 0.9f));
    marksField.alignment = TextAlignmentOptions.Right;
    Place(marksField.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -112f), new Vector2(600f, 46f));

    Image hintImage = CreateImage("HintButton", canvasGo.transform, new Color(0.18f, 0.34f, 0.5f));
    Place(hintImage.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -170f), new Vector2(300f, 56f));
    hintImage.raycastTarget = true;

    Button hintButton = hintImage.gameObject.AddComponent<Button>();
    hintButton.targetGraphic = hintImage;
    UnityEventTools.AddPersistentListener(hintButton.onClick, game.Hint);

    TextMeshProUGUI hintLabel = CreateText("Label", hintImage.transform, "ПОДСКАЗКА 3", 28f, Color.white);
    hintLabel.fontStyle = FontStyles.Bold;
    Stretch(hintLabel.rectTransform);

    Image resetImage = CreateImage("ResetButton", canvasGo.transform, new Color(0.34f, 0.2f, 0.24f));
    Place(resetImage.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -236f), new Vector2(300f, 56f));
    resetImage.raycastTarget = true;

    Button resetButton = resetImage.gameObject.AddComponent<Button>();
    resetButton.targetGraphic = resetImage;
    UnityEventTools.AddPersistentListener(resetButton.onClick, game.ResetBoard);

    TextMeshProUGUI resetLabel = CreateText("Label", resetImage.transform, "СБРОС", 28f, Color.white);
    resetLabel.fontStyle = FontStyles.Bold;
    Stretch(resetLabel.rectTransform);

    RectTransform boardArea = CreateRect("BoardArea", canvasGo.transform);
    Place(boardArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(724f, 724f));

    Image backdrop = CreateImage("Backdrop", boardArea, Color.white, board);
    Stretch(backdrop.rectTransform);

    RectTransform boardRoot = CreateRect("Board", boardArea);
    Stretch(boardRoot, 12f, 12f, 12f, 12f);

    Image boardHit = boardRoot.gameObject.AddComponent<Image>();
    boardHit.color = new Color(0f, 0f, 0f, 0f);
    boardHit.raycastTarget = true;

    QueensBoardInput boardInput = boardRoot.gameObject.AddComponent<QueensBoardInput>();
    boardInput.game = game;

    RectTransform resultRoot = CreateRect("Result", canvasGo.transform);
    Stretch(resultRoot);
    Image resultBackground = resultRoot.gameObject.AddComponent<Image>();
    resultBackground.color = new Color(0.02f, 0.02f, 0.03f, 0.88f);
    resultBackground.raycastTarget = true;

    TextMeshProUGUI resultField = CreateText("ResultText", resultRoot, "РЕШЕНО", 96f, Color.white);
    Place(resultField.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1000f, 160f));

    Image nextImage = CreateImage("NextButton", resultRoot, new Color(0.2f, 0.6f, 0.95f));
    Place(nextImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(280f, 80f));
    nextImage.raycastTarget = true;

    Button nextButton = nextImage.gameObject.AddComponent<Button>();
    nextButton.targetGraphic = nextImage;
    UnityEventTools.AddPersistentListener(nextButton.onClick, game.NextLevel);

    TextMeshProUGUI nextLabel = CreateText("Label", nextImage.transform, "ДАЛЬШЕ", 34f, Color.white);
    nextLabel.fontStyle = FontStyles.Bold;
    Stretch(nextLabel.rectTransform);

    resultRoot.gameObject.SetActive(false);

    game.boardRoot = boardRoot;
    game.cellSprite = cell;
    game.markerSprite = marker;
    game.crossSprite = cross;
    game.levelField = levelField;
    game.marksField = marksField;
    game.hintButton = hintButton;
    game.hintLabel = hintLabel;
    game.resetButton = resetButton;
    game.resultRoot = resultRoot.gameObject;
    game.resultField = resultField;
    game.startSize = 6;
    game.maxSize = 10;
    game.hintsPerLevel = 3;
    game.boardSize = 700f;
    game.gap = 6f;
    game.autoStart = true;

    return game;
  }

  private static GameObject BuildScene(Scene scene)
  {
    GameObject cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
    cameraGo.tag = "MainCamera";
    cameraGo.transform.position = new Vector3(0f, 1f, -10f);

    Camera camera = cameraGo.GetComponent<Camera>();
    camera.clearFlags = CameraClearFlags.SolidColor;
    camera.backgroundColor = new Color(0.05f, 0.06f, 0.09f);

    GameObject eventSystemGo = new GameObject("EventSystem", typeof(EventSystem));
    InputSystemUIInputModule module = ObjectFactory.AddComponent<InputSystemUIInputModule>(eventSystemGo);
    module.AssignDefaultActions();

    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
    GameObject view = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);

    EditorSceneManager.MarkSceneDirty(scene);
    return view;
  }

  private static void AddToBuildSettings()
  {
    List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
    if (scenes.Exists(scene => scene.path == ScenePath)) return;

    scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
    EditorBuildSettings.scenes = scenes.ToArray();
  }

  private static Sprite CreateRoundedSprite(string path, int size, float radius)
  {
    Color32[] pixels = new Color32[size * size];
    float half = size * 0.5f;
    float inner = half - radius;

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float dx = Mathf.Abs(x + 0.5f - half) - inner;
        float dy = Mathf.Abs(y + 0.5f - half) - inner;
        float outside = Mathf.Sqrt(Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f));
        float distance = Mathf.Min(Mathf.Max(dx, dy), 0f) + outside - radius;

        pixels[y * size + x] = White(Mathf.Clamp01(0.5f - distance));
      }
    }

    return WriteSprite(path, size, pixels);
  }

  private static Sprite CreateDiscSprite(string path)
  {
    const int size = 256;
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

    return WriteSprite(path, size, pixels);
  }

  private static Sprite CreateCrossSprite(string path)
  {
    const int size = 256;
    Color32[] pixels = new Color32[size * size];
    float half = size * 0.12f;
    float from = size * 0.24f;
    float to = size * 0.76f;

    for (int y = 0; y < size; y++)
    {
      for (int x = 0; x < size; x++)
      {
        float px = x + 0.5f;
        float py = y + 0.5f;
        float distance = Mathf.Min(
          SegmentDistance(px, py, from, from, to, to),
          SegmentDistance(px, py, from, to, to, from));

        pixels[y * size + x] = White(Mathf.Clamp01(half - distance + 0.5f));
      }
    }

    return WriteSprite(path, size, pixels);
  }

  private static float SegmentDistance(float px, float py, float ax, float ay, float bx, float by)
  {
    float abx = bx - ax;
    float aby = by - ay;
    float t = Mathf.Clamp01(((px - ax) * abx + (py - ay) * aby) / (abx * abx + aby * aby));
    float dx = px - (ax + abx * t);
    float dy = py - (ay + aby * t);

    return Mathf.Sqrt(dx * dx + dy * dy);
  }

  private static Sprite WriteSprite(string path, int size, Color32[] pixels)
  {
    Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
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
    importer.SaveAndReimport();

    return AssetDatabase.LoadAssetAtPath<Sprite>(path);
  }

  private static Color32 White(float alpha)
  {
    return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
  }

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
    image.preserveAspect = true;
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
    label.raycastTarget = false;
    label.text = text;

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

  private static void EnsureFolder(string parent, string name)
  {
    if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
  }
}

// сцену собираем сами после компиляции: MCP-мост к редактору может быть недоступен
[InitializeOnLoad]
public static class QueensAutoSetup
{
  static QueensAutoSetup()
  {
    if (QueensSetup.NeedsBuild()) EditorApplication.update += BuildSceneOnce;
  }

  private static void BuildSceneOnce()
  {
    if (Application.isPlaying) return;
    EditorApplication.update -= BuildSceneOnce;
    if (!QueensSetup.NeedsBuild()) return;

    Debug.Log("Королевы: сцена устарела, собираю автоматически");
    QueensSetup.Build();
  }
}
