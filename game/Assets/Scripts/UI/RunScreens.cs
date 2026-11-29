using System;
using System.Text.RegularExpressions;
using SubterraneanSpire.Combat;
using SubterraneanSpire.Leaderboard;
using SubterraneanSpire.Score;
using SubterraneanSpire.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SubterraneanSpire.UI
{
    // Menu, Game Over and leaderboard flow on the run scene. The menu pauses the first floor behind it;
    // Game Over shows the run summary and asks for a name, then submits and opens the podium.
    // "Play again" reloads the scene and skips the menu.
    public class RunScreens : MonoBehaviour
    {
        const string NameKey = "playerName";
        static readonly Regex NamePattern = new Regex(@"^[\p{L}\p{N} _\-]{1,16}$");  // same rule as the API

        [SerializeField] HealthSystem player;
        [SerializeField] ScoreSystem score;
        [SerializeField] LeaderboardManager leaderboard;
        [SerializeField] PodiumScreen podium;
        [SerializeField] float gameOverDelay = 1.5f;  // seconds to watch the death before the summary

        [Header("Menu")]
        [SerializeField] GameObject menu;
        [SerializeField] Button playButton;
        [SerializeField] Button leaderboardButton;

        [Header("Game Over")]
        [SerializeField] GameObject gameOver;
        [SerializeField] TMP_Text summary;
        [SerializeField] TMP_InputField nameInput;
        [SerializeField] TMP_Text nameHint;
        [SerializeField] Button submitButton;
        [SerializeField] Button gameOverMenuButton;

        [Header("Podium")]
        [SerializeField] Button retryButton;
        [SerializeField] Button podiumMenuButton;

        static bool skipMenu;  // survives the reload, so "Play again" goes straight into the run

        bool submitting;
        bool podiumFromMenu;

        void Awake()
        {
            playButton.onClick.AddListener(Play);
            leaderboardButton.onClick.AddListener(OpenLeaderboard);
            submitButton.onClick.AddListener(Submit);
            gameOverMenuButton.onClick.AddListener(() => Reload(skip: false));
            retryButton.onClick.AddListener(() => Reload(skip: true));
            podiumMenuButton.onClick.AddListener(LeavePodium);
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
            var enter = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame;
            var confirm = enter || keyboard.spaceKey.wasPressedThisFrame;
            var back = keyboard.escapeKey.wasPressedThisFrame;

            if (podium.IsOpen)
            {
                if (back || (podiumFromMenu && confirm)) LeavePodium();
                else if (confirm) Reload(skip: true);
            }
            else if (menu.activeSelf)
            {
                if (confirm) Play();
                else if (keyboard.lKey.wasPressedThisFrame) OpenLeaderboard();
            }
            else if (gameOver.activeSelf)
            {
                if (enter) Submit();  // not Space: it's typed into the name
                else if (back) Reload(skip: false);
            }
        }

        void Play()
        {
            menu.SetActive(false);
            Time.timeScale = 1f;
        }

        void OpenLeaderboard()
        {
            podiumFromMenu = true;
            menu.SetActive(false);
            retryButton.gameObject.SetActive(false);
            podium.Show(null, 0);
        }

        void LeavePodium()
        {
            if (!podiumFromMenu)
            {
                Reload(skip: false);
                return;
            }
            podium.Hide();
            menu.SetActive(true);
        }

        void ShowGameOver()
        {
            var time = Mathf.FloorToInt(score.RunTime);
            summary.text = $"Score  {score.Score:N0}\nFloor  {score.Floor}\nMax combo  x{score.MaxCombo:0.0}\nTime  {time / 60}:{time % 60:00}";
            nameInput.text = PlayerPrefs.GetString(NameKey, "");
            nameHint.text = "Your name for the podium";
            gameOver.SetActive(true);
            nameInput.ActivateInputField();
            Time.timeScale = 0f;
        }

        void Submit()
        {
            if (submitting) return;
            var playerName = nameInput.text.Trim();
            if (!NamePattern.IsMatch(playerName))
            {
                nameHint.text = "<color=#E6283C>1-16 letters, digits, space, _ or -</color>";
                return;
            }

            submitting = true;
            nameHint.text = "Sending...";
            PlayerPrefs.SetString(NameKey, playerName);
            var entry = new ScoreEntry
            {
                runId = Guid.NewGuid().ToString(),
                playerName = playerName,
                score = score.Score,
                floor = score.Floor,
                maxCombo = score.MaxCombo,
                runTimeSeconds = score.RunTime,
            };
            StartCoroutine(leaderboard.SubmitRun(entry, result =>
            {
                gameOver.SetActive(false);
                podiumFromMenu = false;
                retryButton.gameObject.SetActive(true);  // hidden if the board was opened from the menu earlier
                podium.Show(entry.runId, result.rank);
            }));
        }

        static void Reload(bool skip)
        {
            skipMenu = skip;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
