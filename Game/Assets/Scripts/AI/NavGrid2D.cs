using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Lunina.AI
{
    /// <summary>
    /// Offline A* over the wall Tilemap: every cell without a wall tile is walkable. Put it on the walls
    /// Tilemap; NPCs use <see cref="Active"/> when a straight line to their target is blocked.
    /// 8-directional, no corner cutting. Grids here are a few hundred cells, so a simple open list is plenty.
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public sealed class NavGrid2D : MonoBehaviour
    {
        public static NavGrid2D Active { get; private set; }

        private static readonly Vector2Int[] Directions =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        private Tilemap _tilemap;
        private BoundsInt _bounds;
        private bool[] _walkable;
        private float[] _g;
        private int[] _parent;
        private bool[] _closed;
        private readonly List<int> _open = new List<int>();

        private void Awake()
        {
            _tilemap = GetComponent<Tilemap>();
            _tilemap.CompressBounds();
            _bounds = _tilemap.cellBounds;

            var count = _bounds.size.x * _bounds.size.y;
            _walkable = new bool[count];
            _g = new float[count];
            _parent = new int[count];
            _closed = new bool[count];

            // Cells are blocked by wall tiles and by other solid props on the same layer (cell bars, vault door).
            var propMask = 1 << gameObject.layer;
            for (var y = 0; y < _bounds.size.y; y++)
            for (var x = 0; x < _bounds.size.x; x++)
            {
                var cell = new Vector3Int(_bounds.xMin + x, _bounds.yMin + y, 0);
                var blocked = _tilemap.HasTile(cell);
                if (!blocked)
                {
                    var prop = Physics2D.OverlapPoint(_tilemap.GetCellCenterWorld(cell), propMask);
                    blocked = prop != null && !prop.isTrigger && prop.gameObject != gameObject;
                }
                _walkable[x + y * _bounds.size.x] = !blocked;
            }

            Active = this;
        }

        private void OnDestroy()
        {
            if (Active == this) Active = null;
        }

        /// <summary>Fills result with world-space cell centres from start to goal. False if no path exists.</summary>
        public bool FindPath(Vector2 startWorld, Vector2 goalWorld, List<Vector2> result)
        {
            result.Clear();
            if (!TryIndex(startWorld, out var start) || !TryIndex(goalWorld, out var goal) || !_walkable[goal]) return false;

            var width = _bounds.size.x;
            for (var i = 0; i < _g.Length; i++)
            {
                _g[i] = float.PositiveInfinity;
                _closed[i] = false;
                _parent[i] = -1;
            }

            _open.Clear();
            _g[start] = 0f;
            _open.Add(start);

            while (_open.Count > 0)
            {
                // Pop lowest f = g + h.
                var bestSlot = 0;
                var bestF = float.PositiveInfinity;
                for (var i = 0; i < _open.Count; i++)
                {
                    var f = _g[_open[i]] + Heuristic(_open[i], goal, width);
                    if (f < bestF) { bestF = f; bestSlot = i; }
                }

                var current = _open[bestSlot];
                _open.RemoveAt(bestSlot);
                if (current == goal) break;
                _closed[current] = true;

                var cx = current % width;
                var cy = current / width;
                foreach (var d in Directions)
                {
                    var nx = cx + d.x;
                    var ny = cy + d.y;
                    if (!InBounds(nx, ny)) continue;
                    var n = nx + ny * width;
                    if (!_walkable[n] || _closed[n]) continue;

                    // No squeezing diagonally between two walls.
                    if (d.x != 0 && d.y != 0 && (!_walkable[cx + d.x + cy * width] || !_walkable[cx + (cy + d.y) * width])) continue;

                    var cost = _g[current] + (d.x != 0 && d.y != 0 ? 1.4142f : 1f);
                    if (cost >= _g[n]) continue;

                    if (float.IsPositiveInfinity(_g[n])) _open.Add(n);
                    _g[n] = cost;
                    _parent[n] = current;
                }
            }

            if (_parent[goal] < 0 && goal != start) return false;

            for (var node = goal; node >= 0; node = _parent[node])
                result.Add(CellCenter(node, width));
            result.Reverse();
            return true;
        }

        private bool TryIndex(Vector2 world, out int index)
        {
            var cell = _tilemap.WorldToCell(world);
            var x = cell.x - _bounds.xMin;
            var y = cell.y - _bounds.yMin;
            index = x + y * _bounds.size.x;
            return InBounds(x, y);
        }

        private bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < _bounds.size.x && y < _bounds.size.y;

        private Vector2 CellCenter(int index, int width) =>
            _tilemap.GetCellCenterWorld(new Vector3Int(_bounds.xMin + index % width, _bounds.yMin + index / width, 0));

        private static float Heuristic(int a, int b, int width)
        {
            var dx = Mathf.Abs(a % width - b % width);
            var dy = Mathf.Abs(a / width - b / width);
            return Mathf.Max(dx, dy) + 0.4142f * Mathf.Min(dx, dy); // octile distance
        }
    }
}
