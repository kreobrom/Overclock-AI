using System;
using System.Collections.Generic;

// Уровень не должен требовать угадывания: перебираем раскладки областей и берём только те,
// которые солвер (одиночки, указания, подсчёт полос) проходит от пустого поля до конца.
public static class QueensGenerator
{
  private const int Attempts = 3000;

  public struct Level
  {
    public int[] regions;
    public int[] solution;
    public bool proven;
  }

  public static Level Generate(int size, Random random)
  {
    Level best = default(Level);
    int bestPlaced = -1;

    for (int attempt = 0; attempt < Attempts; attempt++)
    {
      int[] solution = FindSolution(size, random);
      if (solution == null) continue;

      int[] regions = GrowRegions(size, random, solution, TargetSizes(size, random));
      if (regions == null) continue;

      Solver solver = new Solver(size, regions);
      int placed = solver.Solve(MaxTechnique(size));

      if (placed <= bestPlaced) continue;

      bestPlaced = placed;
      best.regions = regions;
      best.solution = solver.Proven ? solver.Crowns : Cells(size, solution);
      best.proven = solver.Proven;

      if (solver.Proven) break;
    }

    return best;
  }

  private static int[] Cells(int size, int[] columns)
  {
    int[] cells = new int[size];

    for (int row = 0; row < size; row++) cells[row] = row * size + columns[row];

    return cells;
  }

  private static int MaxTechnique(int size)
  {
    return size <= 8 ? 2 : 3;
  }

  // разброс размеров областей: крошечные дают первые вынужденные ходы, крупные держат остальные
  private static double TinyShare(int size)
  {
    if (size <= 6) return 0.45;
    if (size == 7) return 0.55;
    if (size == 8) return 0.65;

    return 0.75;
  }

  private static int[] TargetSizes(int size, Random random)
  {
    int[] sizes = new int[size];
    double[] weights = new double[size];

    for (int i = 0; i < size; i++)
    {
      sizes[i] = 1;
      weights[i] = random.NextDouble() < TinyShare(size) ? 0.04 : 0.5 + random.NextDouble();
    }

    double total = 0;
    for (int i = 0; i < size; i++) total += weights[i];

    for (int cell = size; cell < size * size; cell++)
    {
      double roll = random.NextDouble() * total;
      int pick = 0;

      while (pick < size - 1 && roll > weights[pick]) { roll -= weights[pick]; pick++; }

      sizes[pick]++;
    }

    return sizes;
  }

  // расстановка без касаний: столбцы соседних строк отличаются минимум на два
  private static int[] FindSolution(int size, Random random)
  {
    int[] columns = new int[size];
    bool[] used = new bool[size];

    return Solve(size, random, columns, used, 0) ? columns : null;
  }

  private static bool Solve(int size, Random random, int[] columns, bool[] used, int row)
  {
    if (row == size) return true;

    int[] order = new int[size];
    for (int i = 0; i < size; i++) order[i] = i;

    for (int i = size - 1; i > 0; i--)
    {
      int j = random.Next(i + 1);
      int swap = order[i];
      order[i] = order[j];
      order[j] = swap;
    }

    for (int i = 0; i < size; i++)
    {
      int col = order[i];
      if (used[col]) continue;
      if (row > 0 && Math.Abs(columns[row - 1] - col) < 2) continue;

      columns[row] = col;
      used[col] = true;
      if (Solve(size, random, columns, used, row + 1)) return true;
      used[col] = false;
    }

    return false;
  }

  // области растут от клеток решения, поэтому каждая содержит ровно одну верную клетку
  private static int[] GrowRegions(int size, Random random, int[] solution, int[] target)
  {
    int[] regions = new int[size * size];
    int[] sizes = new int[size];

    for (int i = 0; i < regions.Length; i++) regions[i] = -1;

    for (int row = 0; row < size; row++)
    {
      regions[row * size + solution[row]] = row;
      sizes[row] = 1;
    }

    int free = regions.Length - size;

    while (free > 0)
    {
      int region = -1;
      List<int> cells = null;
      double bestRatio = double.MaxValue;

      for (int i = 0; i < size; i++)
      {
        if (sizes[i] >= target[i]) continue;
        if (sizes[i] / (double)target[i] > bestRatio) continue;

        List<int> frontier = Frontier(size, regions, i);
        if (frontier.Count == 0) continue;

        region = i;
        cells = frontier;
        bestRatio = sizes[i] / (double)target[i];
      }

      if (cells == null) return null;

      int cell = cells[random.Next(cells.Count)];
      regions[cell] = region;
      sizes[region]++;
      free--;
    }

    return regions;
  }

  private static List<int> Frontier(int size, int[] regions, int region)
  {
    List<int> cells = new List<int>();

    for (int i = 0; i < regions.Length; i++)
    {
      if (regions[i] != -1) continue;
      if (Contact(size, regions, i, region) > 0) cells.Add(i);
    }

    return cells;
  }

  private static int Contact(int size, int[] regions, int cell, int region)
  {
    int row = cell / size;
    int col = cell % size;
    int count = 0;

    if (row > 0 && regions[cell - size] == region) count++;
    if (row < size - 1 && regions[cell + size] == region) count++;
    if (col > 0 && regions[cell - 1] == region) count++;
    if (col < size - 1 && regions[cell + 1] == region) count++;

    return count;
  }

  // всё, что человек делает глазами: одиночка в линии/области, указание и подсчёт полос
  private sealed class Solver
  {
    private readonly int size;
    private readonly int[] regions;
    private readonly bool[] open;
    private readonly int[] crowns;
    private int placed;

    public Solver(int size, int[] regions)
    {
      this.size = size;
      this.regions = regions;
      open = new bool[size * size];
      crowns = new int[size];
    }

    public bool Proven => placed == size;

    public int[] Crowns => crowns;

    public int Solve(int maxTechnique)
    {
      for (int i = 0; i < open.Length; i++) open[i] = true;

      bool progress = true;

      while (progress && placed < size)
      {
        progress = false;

        for (int line = 0; line < size && !progress; line++)
        {
          if (Single(idx => idx / size == line)) { progress = true; break; }
          if (Single(idx => idx % size == line)) { progress = true; break; }
          if (Single(idx => regions[idx] == line)) { progress = true; break; }
        }
        if (progress) continue;

        for (int region = 0; region < size && !progress; region++)
          if (PointRegion(region)) progress = true;
        if (progress) continue;

        for (int line = 0; line < size && !progress; line++)
          if (PointLine(line, true) || PointLine(line, false)) progress = true;
        if (progress) continue;

        for (int k = 2; k <= maxTechnique && !progress; k++)
          if (CountLines(k, true) || CountLines(k, false)) progress = true;
      }

      return placed;
    }

    private bool Single(Func<int, bool> predicate)
    {
      int count = 0;
      int last = -1;

      for (int i = 0; i < open.Length; i++)
      {
        if (!open[i] || !predicate(i)) continue;

        count++;
        last = i;
        if (count > 1) return false;
      }

      if (count != 1) return false;

      Place(last);
      return true;
    }

    private void Place(int cell)
    {
      int row = cell / size;
      int col = cell % size;
      int region = regions[cell];

      crowns[row] = cell;
      placed++;

      for (int c = 0; c < size; c++) open[row * size + c] = false;
      for (int r = 0; r < size; r++) open[r * size + col] = false;
      for (int i = 0; i < open.Length; i++) if (regions[i] == region) open[i] = false;

      for (int r = row - 1; r <= row + 1; r++)
      {
        for (int c = col - 1; c <= col + 1; c++)
        {
          if (r < 0 || r >= size || c < 0 || c >= size) continue;

          open[r * size + c] = false;
        }
      }
    }

    // все открытые клетки области лежат в одном ряду/столбце
    private bool PointRegion(int region)
    {
      int minRow = size;
      int maxRow = -1;
      int minCol = size;
      int maxCol = -1;
      int count = 0;

      for (int i = 0; i < open.Length; i++)
      {
        if (regions[i] != region || !open[i]) continue;

        count++;
        minRow = Math.Min(minRow, i / size);
        maxRow = Math.Max(maxRow, i / size);
        minCol = Math.Min(minCol, i % size);
        maxCol = Math.Max(maxCol, i % size);
      }

      if (count == 0) return false;

      bool changed = false;

      if (minRow == maxRow)
      {
        for (int c = 0; c < size; c++)
        {
          int cell = minRow * size + c;
          if (regions[cell] == region || !open[cell]) continue;

          open[cell] = false;
          changed = true;
        }
      }
      else if (minCol == maxCol)
      {
        for (int r = 0; r < size; r++)
        {
          int cell = r * size + minCol;
          if (regions[cell] == region || !open[cell]) continue;

          open[cell] = false;
          changed = true;
        }
      }

      return changed;
    }

    // все открытые клетки линии лежат в одной области
    private bool PointLine(int line, bool isRow)
    {
      int region = -1;
      int count = 0;

      for (int i = 0; i < size; i++)
      {
        int cell = isRow ? line * size + i : i * size + line;
        if (!open[cell]) continue;

        if (region == -1) region = regions[cell];
        else if (region != regions[cell]) return false;

        count++;
      }

      if (count == 0) return false;

      bool changed = false;

      for (int i = 0; i < open.Length; i++)
      {
        if (regions[i] != region || !open[i]) continue;
        if (isRow ? i / size == line : i % size == line) continue;

        open[i] = false;
        changed = true;
      }

      return changed;
    }

    private bool CountLines(int k, bool isRow)
    {
      return Combinations(new int[k], 0, 0, k, isRow);
    }

    private bool Combinations(int[] combo, int start, int depth, int k, bool isRow)
    {
      if (depth == k) return ApplyCount(combo, isRow);

      for (int i = start; i < size; i++)
      {
        combo[depth] = i;
        if (Combinations(combo, i + 1, depth + 1, k, isRow)) return true;
      }

      return false;
    }

    // k линий, в которых встречается ровно k областей: короны этих областей стоят только в этих линиях
    private bool ApplyCount(int[] lines, bool isRow)
    {
      bool[] inSet = new bool[size];
      bool[] regionSet = new bool[size];
      int regionCount = 0;

      for (int i = 0; i < lines.Length; i++)
      {
        bool any = false;

        for (int j = 0; j < size; j++) if (open[isRow ? lines[i] * size + j : j * size + lines[i]]) any = true;
        // линия уже с короной — подсчёт по открытым клеткам был бы неверным
        if (!any) return false;

        inSet[lines[i]] = true;
      }

      for (int i = 0; i < open.Length; i++)
      {
        if (!open[i]) continue;
        if (!inSet[isRow ? i / size : i % size]) continue;

        int region = regions[i];
        if (regionSet[region]) continue;

        regionSet[region] = true;
        regionCount++;
      }

      if (regionCount != lines.Length) return false;

      bool changed = false;

      for (int i = 0; i < open.Length; i++)
      {
        if (!open[i] || !regionSet[regions[i]]) continue;
        if (inSet[isRow ? i / size : i % size]) continue;

        open[i] = false;
        changed = true;
      }

      return changed;
    }
  }
}
