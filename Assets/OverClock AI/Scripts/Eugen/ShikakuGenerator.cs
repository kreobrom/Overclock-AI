using System;
using System.Collections.Generic;
using UnityEngine;

// Поле всегда собирается из прямоугольников, поэтому решение существует по построению.
// Уникальность не гарантируем: для мини-игры достаточно любого валидного разбиения.
public static class ShikakuGenerator
{
  private const float CellsPerRegion = 3.4f;
  private const int MaxRegions = 36;
  private const int SplitGuard = 600;

  public static List<RectInt> Generate(int columns, int rows, System.Random random)
  {
    columns = Mathf.Max(2, columns);
    rows = Mathf.Max(2, rows);

    int total = columns * rows;
    int target = Mathf.Clamp(Mathf.RoundToInt(total / CellsPerRegion), 2, Mathf.Min(total, MaxRegions));

    List<RectInt> regions = new List<RectInt>(target);
    regions.Add(new RectInt(0, 0, columns, rows));

    int guard = 0;

    while (regions.Count < target && guard++ < SplitGuard)
    {
      int index = PickRegion(regions, random);
      if (index < 0) break;

      RectInt source = regions[index];
      RectInt first;
      RectInt second;

      if (!TrySplit(source, random, out first, out second)) continue;

      regions[index] = first;
      regions.Add(second);
    }

    return regions;
  }

  // Крупные куски режем чаще, но иногда берём случайный — иначе поле получается слишком регулярным.
  private static int PickRegion(List<RectInt> regions, System.Random random)
  {
    int best = -1;
    int bestArea = 0;

    List<int> splittable = new List<int>();

    for (int i = 0; i < regions.Count; i++)
    {
      int area = regions[i].width * regions[i].height;
      if (area <= 1) continue;

      splittable.Add(i);

      if (area > bestArea)
      {
        bestArea = area;
        best = i;
      }
    }

    if (splittable.Count == 0) return -1;
    if (best >= 0 && random.NextDouble() < 0.65) return best;

    return splittable[random.Next(splittable.Count)];
  }

  private static bool TrySplit(RectInt rect, System.Random random, out RectInt first, out RectInt second)
  {
    bool canVertical = rect.width > 1;
    bool canHorizontal = rect.height > 1;

    if (!canVertical && !canHorizontal)
    {
      first = rect;
      second = default(RectInt);
      return false;
    }

    bool vertical;

    if (canVertical && canHorizontal)
    {
      // длинную сторону делим чаще, чтобы не плодить вытянутые полоски
      float chance = rect.width >= rect.height ? 0.68f : 0.32f;
      vertical = random.NextDouble() < chance;
    }
    else
    {
      vertical = canVertical;
    }

    if (vertical)
    {
      int cut = random.Next(1, rect.width);
      first = new RectInt(rect.x, rect.y, cut, rect.height);
      second = new RectInt(rect.x + cut, rect.y, rect.width - cut, rect.height);
    }
    else
    {
      int cut = random.Next(1, rect.height);
      first = new RectInt(rect.x, rect.y, rect.width, cut);
      second = new RectInt(rect.x, rect.y + cut, rect.width, rect.height - cut);
    }

    return true;
  }
}
