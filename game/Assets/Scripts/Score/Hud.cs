using SubterraneanSpire.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubterraneanSpire.Score
{
    // Score, combo, floor, and a row of hearts: red health (dark when lost), then blue shield.
    public class Hud : MonoBehaviour
    {
        [SerializeField] ScoreSystem score;
        [SerializeField] HealthSystem player;
        [SerializeField] TMP_Text scoreLabel;
        [SerializeField] TMP_Text comboLabel;
        [SerializeField] TMP_Text floorLabel;
        [SerializeField] RectTransform hearts;  // with a HorizontalLayoutGroup
        [SerializeField] Sprite heart;          // white, tinted per state
        [SerializeField] float heartSize = 16f;
        [SerializeField] Color healthColor = new Color32(230, 40, 60, 255);
        [SerializeField] Color lostColor = new Color32(60, 50, 70, 255);
        [SerializeField] Color shieldColor = new Color32(90, 160, 255, 255);

        void Awake()
        {
            score.Changed += Refresh;
            player.Changed += RefreshHearts;
        }

        void Start()
        {
            Refresh();
            RefreshHearts();
        }

        void Refresh()
        {
            scoreLabel.text = score.Score.ToString("N0");
            comboLabel.text = $"x{score.Combo:0.0}";
            floorLabel.text = $"FLOOR {score.Floor}";
        }

        void RefreshHearts()
        {
            // ponytail: rebuilt on every change; changes are a few per room, so no pooling.
            foreach (Transform child in hearts) Destroy(child.gameObject);

            var full = Mathf.CeilToInt(player.Current);
            var max = Mathf.CeilToInt(player.Max);
            for (var i = 0; i < max; i++) AddHeart(i < full ? healthColor : lostColor);
            for (var i = 0; i < Mathf.CeilToInt(player.Shield); i++) AddHeart(shieldColor);
        }

        void AddHeart(Color color)
        {
            var go = new GameObject("Heart", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(hearts, false);
            ((RectTransform)go.transform).sizeDelta = Vector2.one * heartSize;
            var image = go.GetComponent<Image>();
            image.sprite = heart;
            image.color = color;
        }
    }
}
