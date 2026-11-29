using SubterraneanSpire.Items;
using SubterraneanSpire.Player;
using SubterraneanSpire.Rooms;
using UnityEngine;

namespace SubterraneanSpire.Feel
{
    // Music loop + run-level SFX (shots, room clear, item pick, descend). Hit and death sounds
    // come from HitFeedback through Play. Lives on the camera, next to the AudioListener.
    public class GameAudio : MonoBehaviour
    {
        [SerializeField] AudioSource sfx;
        [SerializeField] AudioSource music;   // loops, plays on awake
        [SerializeField] PlayerShooting shooting;
        [SerializeField] RoomController rooms;
        [SerializeField] RunItemManager items;
        [SerializeField] Trapdoor trapdoor;
        [SerializeField] AudioClip shoot, roomClear, itemPick, descend;
        [SerializeField, Range(0f, 0.3f)] float pitchJitter = 0.08f;  // so repeated shots don't drone

        void Awake()
        {
            shooting.Fired += () => Play(shoot, pitchJitter);
            rooms.RoomCleared += () => Play(roomClear);
            items.Picked += () => Play(itemPick);
            trapdoor.Entered += () => Play(descend);
        }

        public void Play(AudioClip clip, float jitter = 0f)
        {
            if (clip == null) return;
            // ponytail: one shared source, so jitter shifts any sound still ringing; a second source if it's audible.
            sfx.pitch = 1f + Random.Range(-jitter, jitter);
            sfx.PlayOneShot(clip);
        }
    }
}
