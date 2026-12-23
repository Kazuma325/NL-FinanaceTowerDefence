using System.Collections.Generic;
using UnityEngine;

public static class Pathfinding
{
    // 1. 8方向（上下左右＋斜め4方向）
    private static readonly Vector2Int[] Directions =
    {
    Vector2Int.up,
    Vector2Int.down,
    Vector2Int.left,
    Vector2Int.right,
    new Vector2Int(1, 1),   // 右上
    new Vector2Int(1, -1),  // 右下
    new Vector2Int(-1, 1),  // 左上
    new Vector2Int(-1, -1)  // 左下
};

    // グリッド上で startCell から goalCell への経路を計算（見つからなければ null）
    public static List<Vector2Int> FindPath(
        Vector2Int startCell,
        Vector2Int goalCell,
        MapGridManager grid,
        int allowPassFacilityId = -1)
    {
        if (grid == null) return null;

        var openSet = new List<Vector2Int> { startCell };
        var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        var gScore = new Dictionary<Vector2Int, int> { [startCell] = 0 };
        var fScore = new Dictionary<Vector2Int, int> { [startCell] = Heuristic(startCell, goalCell) };
        var closedSet = new HashSet<Vector2Int>();

        while (openSet.Count > 0)
        {
            // fScore 最小のノードを選択
            int bestIndex = 0;
            int bestF = fScore.TryGetValue(openSet[0], out int f0) ? f0 : int.MaxValue;
            for (int i = 1; i < openSet.Count; i++)
            {
                int f = fScore.TryGetValue(openSet[i], out int fv) ? fv : int.MaxValue;
                if (f < bestF)
                {
                    bestF = f;
                    bestIndex = i;
                }
            }

            Vector2Int current = openSet[bestIndex];
            if (current == goalCell)
            {
                return ReconstructPath(cameFrom, current);
            }

            openSet.RemoveAt(bestIndex);
            closedSet.Add(current);

            foreach (var dir in Directions)
            {
                Vector2Int neighbor = current + dir;
                if (!grid.IsInsideGrid(neighbor) || closedSet.Contains(neighbor))
                    continue;

                bool isDiagonal = dir.x != 0 && dir.y != 0;

                // コーナーカット（壁の角を斜めにすり抜ける挙動）を防止
                if (isDiagonal)
                {
                    bool sideXWalkable = grid.IsCellWalkable(new Vector2Int(current.x + dir.x, current.y));
                    bool sideYWalkable = grid.IsCellWalkable(new Vector2Int(current.x, current.y + dir.y));
                    if (!sideXWalkable || !sideYWalkable) continue;
                }

                bool walkable = grid.IsCellWalkable(neighbor) || neighbor == goalCell;
                if (!walkable && allowPassFacilityId >= 0)
                {
                    if (grid.TryGetFacilityIdAt(neighbor, out int occId) && occId == allowPassFacilityId)
                    {
                        walkable = true;
                    }
                }
                if (!walkable) continue;

                // 斜めならコスト14、縦横ならコスト10
                int stepCost = isDiagonal ? 14 : 10;
                int tentativeG = gScore[current] + stepCost;
                if (!gScore.TryGetValue(neighbor, out int prevG) || tentativeG < prevG)
                {
                    cameFrom[neighbor] = current;
                    gScore[neighbor] = tentativeG;
                    fScore[neighbor] = tentativeG + Heuristic(neighbor, goalCell);
                    if (!openSet.Contains(neighbor))
                    {
                        openSet.Add(neighbor);
                    }
                }
            }
        }

        return null; // 経路が完全に塞がれている
    }

    // ヒューリスティック：オクタイル距離（8方向移動に最適）
    private static int Heuristic(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        int min = Mathf.Min(dx, dy);
        int max = Mathf.Max(dx, dy);
        return 14 * min + 10 * (max - min);
    }

    private static List<Vector2Int> ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current)
    {
        var path = new List<Vector2Int> { current };
        while (cameFrom.ContainsKey(current))
        {
            current = cameFrom[current];
            path.Add(current);
        }
        path.Reverse();
        return path;
    }
}