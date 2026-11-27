using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace SubterraneanSpire.Rooms
{
    // Root of a hand-made room prefab (built from game/ArtSource/rooms.txt).
    public class RoomLayout : MonoBehaviour
    {
        [SerializeField] Tilemap floor;
        [SerializeField] Tilemap walls;    // walls and rocks: everything that collides
        [SerializeField] Transform trapdoor;

        public Vector2 TrapdoorPosition => trapdoor.position;

        // World centers of walkable cells (floor without a wall or rock on top).
        public List<Vector2> OpenCells()
        {
            var cells = new List<Vector2>();
            foreach (var cell in floor.cellBounds.allPositionsWithin)
                if (floor.HasTile(cell) && !walls.HasTile(cell))
                    cells.Add(floor.GetCellCenterWorld(cell));
            return cells;
        }
    }
}
