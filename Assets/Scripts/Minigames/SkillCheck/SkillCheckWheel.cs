using UnityEngine;
using UnityEngine.UI;

public class SkillCheckWheel : MaskableGraphic
{
  private static readonly int[] Points = { 0, 1, 2, 3, 2, 1, 0 };

  // цвета зон: белая, жёлтая, зелёная, тёмно-зелёная и обратно; настраиваются в инспекторе
  public Color[] zoneColors;

  // ширина зон по часовой стрелке от верхней точки, в сумме 360
  private float[] spans = { 60f, 60f, 45f, 30f, 45f, 60f, 60f };

  public float offset;

  public void SetZones(float threePointAngle, float twoPointAngle, float onePointAngle)
  {
    threePointAngle = Mathf.Max(0f, threePointAngle);
    twoPointAngle = Mathf.Max(0f, twoPointAngle);
    onePointAngle = Mathf.Max(0f, onePointAngle);

    float colored = threePointAngle + (twoPointAngle + onePointAngle) * 2f;
    if (colored > 360f)
    {
      // вплотную к целому кругу: сжимаем пропорционально, иначе сектора налезут друг на друга
      float scale = 360f / colored;
      threePointAngle *= scale;
      twoPointAngle *= scale;
      onePointAngle *= scale;
      colored = 360f;
    }

    float white = Mathf.Max(0f, (360f - colored) * 0.5f);
    spans = new[] { white, onePointAngle, twoPointAngle, threePointAngle, twoPointAngle, onePointAngle, white };
    SetVerticesDirty();
  }

  public int PointsAt(float angle)
  {
    float local = Mathf.Repeat(angle - offset, 360f);
    float cursor = 0f;

    for (int i = 0; i < spans.Length; i++)
    {
      if (local < cursor + spans[i]) return Points[i % Points.Length];
      cursor += spans[i];
    }

    return 0;
  }

  public void Rotate(float degrees)
  {
    offset = degrees;
    SetVerticesDirty();
  }

  protected override void OnPopulateMesh(VertexHelper vh)
  {
    vh.Clear();

    if (zoneColors == null || zoneColors.Length == 0) return;

    float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
    Vector2 center = rectTransform.rect.center;
    float cursor = offset;

    for (int i = 0; i < spans.Length; i++)
    {
      AddSector(vh, center, radius, cursor, cursor + spans[i], zoneColors[i % zoneColors.Length]);
      cursor += spans[i];
    }
  }

  private static void AddSector(VertexHelper vh, Vector2 center, float radius, float from, float to, Color color)
  {
    int segments = Mathf.Max(2, Mathf.CeilToInt((to - from) / 5f));
    int first = vh.currentVertCount;

    UIVertex vertex = UIVertex.simpleVert;
    vertex.color = color;
    vertex.position = center;
    vh.AddVert(vertex);

    for (int i = 0; i <= segments; i++)
    {
      float angle = Mathf.Lerp(from, to, i / (float)segments) * Mathf.Deg2Rad;
      vertex.position = center + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * radius;
      vh.AddVert(vertex);
    }

    for (int i = 0; i < segments; i++) vh.AddTriangle(first, first + i + 1, first + i + 2);
  }
}
