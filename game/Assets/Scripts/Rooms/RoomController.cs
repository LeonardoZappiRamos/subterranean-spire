using System;
using SubterraneanSpire.Combat;
using SubterraneanSpire.Items;
using UnityEngine;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;

namespace SubterraneanSpire.Rooms
{
    // Runs the floor loop (MVP: 1 room per floor): load a random layout, drop the player on the
    // trapdoor, spawn the wave; once every enemy is dead offer an item, then open the trapdoor;
    // descend on entry.
    public class RoomController : MonoBehaviour
    {
        [SerializeField] RoomLayout[] layouts;
        [SerializeField] WaveSpawner spawner;
        [SerializeField] Trapdoor trapdoor;
        [SerializeField] HealthSystem player;
        [SerializeField] RunItemManager items;
        [SerializeField] float restartDelay = 1.5f;  // seconds; Game Over screen replaces this in week 3

        public int Floor { get; private set; }

        public event Action<int> FloorStarted;  // after the wave spawned, before an empty room clears
        public event Action RoomCleared;

        RoomLayout room;
        int layoutIndex = -1;
        int alive;

        void Start()
        {
            trapdoor.Entered += Descend;
            player.Died += () => Invoke(nameof(Restart), restartDelay);
            Descend();
        }

        void Descend()
        {
            if (room != null) Destroy(room.gameObject);
            Floor++;

            var next = Random.Range(0, layouts.Length);
            layoutIndex = next == layoutIndex ? (next + 1) % layouts.Length : next;  // never the same room twice in a row
            room = Instantiate(layouts[layoutIndex]);

            var start = room.TrapdoorPosition;
            trapdoor.transform.position = start;
            trapdoor.SetOpen(false);
            var body = player.GetComponent<Rigidbody2D>();
            body.position = start;
            body.linearVelocity = Vector2.zero;
            player.transform.position = start;

            var enemies = spawner.Spawn(Floor, room.OpenCells(), start, room.transform);
            alive = enemies.Count;
            foreach (var enemy in enemies) enemy.Died += OnEnemyDied;

            FloorStarted?.Invoke(Floor);
            if (alive == 0) Clear();
        }

        void OnEnemyDied()
        {
            if (--alive == 0) Clear();
        }

        void Clear()
        {
            RoomCleared?.Invoke();
            items.Offer(() => trapdoor.SetOpen(true));
        }

        void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
