using System.Collections.Generic;
using UnityEngine;

public class MapGridManager : MonoBehaviour
{
    public static MapGridManager Instance { get; private set; }

    [Header("Grid Settings")]
    [SerializeField] private int width = 20;
    [SerializeField] private int height = 14;
    [SerializeField] private float cellSize = 1.0f;
    [SerializeField] private Vector2 origin = new Vector2(-10f, -7f);

    // 占有中のセル（グリッド座標 -> 施設ID）
    private readonly Dictionary<Vector2Int, int> _occupiedCells = new Dictionary<Vector2Int, int>();

    public int Width => width;
    public int Height => height;
    public float CellSize => cellSize;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public bool IsInsideGrid(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < width && cell.y >= 0 && cell.y < height;
    }

    public Vector2Int WorldToCell(Vector2 worldPos)
    {
        int x = Mathf.FloorToInt((worldPos.x - origin.x) / cellSize);
        int y = Mathf.FloorToInt((worldPos.y - origin.y) / cellSize);
        return new Vector2Int(x, y);
    }

    public Vector2 CellToWorldCenter(Vector2Int cell)
    {
        return new Vector2(
            origin.x + (cell.x + 0.5f) * cellSize,
            origin.y + (cell.y + 0.5f) * cellSize
        );
    }

    public bool IsCellOccupied(Vector2Int cell)
    {
        return _occupiedCells.ContainsKey(cell);
    }

    // 建設可能かどうかの判定
    public bool CanPlaceAt(Vector2Int cell)
    {
        return CanPlaceAt(cell, Vector2Int.one);
    }

    // 複数セルがすべて範囲内＆空きか判定
    public bool CanPlaceAt(Vector2Int originCell, Vector2Int size)
    {
        for (int dx = 0; dx < size.x; dx++)
        {
            for (int dy = 0; dy < size.y; dy++)
            {
                Vector2Int cell = new Vector2Int(originCell.x + dx, originCell.y + dy);
                if (!IsInsideGrid(cell) || IsCellOccupied(cell))
                {
                    return false;
                }
            }
        }
        return true;
    }

    // 将来のPathfinding（A*）用：通行可能か判定
    public bool IsCellWalkable(Vector2Int cell)
    {
        if (!IsInsideGrid(cell)) return false;
        return !_occupiedCells.ContainsKey(cell);
    }

    public bool TryOccupyCell(Vector2Int cell, int facilityId)
    {
        return TryOccupyCells(cell, Vector2Int.one, facilityId);
    }

    // 複数セルをまとめて占有
    public bool TryOccupyCells(Vector2Int originCell, Vector2Int size, int facilityId)
    {
        if (!CanPlaceAt(originCell, size)) return false;

        for (int dx = 0; dx < size.x; dx++)
        {
            for (int dy = 0; dy < size.y; dy++)
            {
                _occupiedCells[new Vector2Int(originCell.x + dx, originCell.y + dy)] = facilityId;
            }
        }
        return true;
    }

    public void ReleaseCell(Vector2Int cell)
    {
        _occupiedCells.Remove(cell);
    }

    // 撤去・破壊時：該当施設IDが占有している「すべてのセル」を解放
    public void ReleaseByFacilityId(int facilityId)
    {
        var keysToRemove = new List<Vector2Int>();
        foreach (var kv in _occupiedCells)
        {
            if (kv.Value == facilityId)
            {
                keysToRemove.Add(kv.Key);
            }
        }
        foreach (var key in keysToRemove)
        {
            _occupiedCells.Remove(key);
        }
    }

    // 占有エリアの「中央」のワールド座標を返す（2×2ならセル境界のど真ん中になる）
    public Vector2 CellAreaToWorldCenter(Vector2Int originCell, Vector2Int size)
    {
        return new Vector2(
            origin.x + (originCell.x + size.x * 0.5f) * cellSize,
            origin.y + (originCell.y + size.y * 0.5f) * cellSize
        );
    }

    // 指定セルに施設があれば true と facilityId を返す
    public bool TryGetFacilityIdAt(Vector2Int cell, out int facilityId)
    {
        return _occupiedCells.TryGetValue(cell, out facilityId);
    }

    // シーンビュー上でグリッドを見やすく表示（開発用）
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 1f, 1f, 0.15f);
        for (int x = 0; x <= width; x++)
        {
            Vector3 from = new Vector3(origin.x + x * cellSize, origin.y, 0f);
            Vector3 to = new Vector3(origin.x + x * cellSize, origin.y + height * cellSize, 0f);
            Gizmos.DrawLine(from, to);
        }
        for (int y = 0; y <= height; y++)
        {
            Vector3 from = new Vector3(origin.x, origin.y + y * cellSize, 0f);
            Vector3 to = new Vector3(origin.x + width * cellSize, origin.y + y * cellSize, 0f);
            Gizmos.DrawLine(from, to);
        }
    }
}