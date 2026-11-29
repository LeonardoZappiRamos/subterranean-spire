using SubterraneanSpire.Combat;
using SubterraneanSpire.Score;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SubterraneanSpire.UI
{
    // Menu and Game Over overlays on the run scene. The menu pauses the first floor behind it;
    // Game Over shows the run summary. "Play again" reloads the scene and skips the menu.
    public class RunScreens : MonoBehaviour
    {
        [SerializeField] HealthSystem player;
        [SerializeField] ScoreSystem score;
        [SerializeField] float gameOverDelay = 1.5f;  // seconds to watch the death before the summary

        [Header("UI")]
        [SerializeField] GameObject menu;
        [SerializeField] Button playButton;
        [SerializeField] GameObject gameOver;
        [SerializeField] TMP_Text summary;
        [SerializeField] Button retryButton;
        [SerializeField] Button menuButton;

        static bool skipMenu;  // survives the reload, so "Play again" goes straight into the run

        void Awake()
        {
            playButton.onClick.AddListener(Play);
            retryButton.onClick.AddListener(() => Reload(skip: true));
            menuButton.onClick.AddListener(() => Reload(skip: false));
            player.Died += () => Invoke(nameof(ShowGameOver), gameOverDelay);

            gameOver.SetActive(false);
            menu.SetActive(!skipMenu);
            Time.timeScale = skipMenu ? 1f : 0f;  // timeScale is global and survives scene loads
            skipMenu = false;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            var confirm = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame
                || keyboard.spaceKey.wasPressedThisFrame;

            if (menu.activeSelf && confirm) Play();
            else if (gameOver.activeSelf && confirm) Reload(skip: true);
            else if (gameOver.activeSelf && keyboard.escapeKey.wasPressedThisFrame) Reload(skip: false);
        }

        void Play()
        {
            menu.SetActive(false);
            Time.timeScale = 1f;
        }

        void ShowGameOver()
        {
            var time = Mathf.FloorToInt(score.RunTime);
            summary.text = $"Score  {score.Score:N0}\nFloor  {score.Floor}\nMax combo  x{score.MaxCombo:0.0}\nTime  {time / 60}:{time % 60:00}";
            gameOver.SetActive(true);
            Time.timeScale = 0f;
        }

        static void Reload(bool skip)
        {
            skipMenu = skip;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
