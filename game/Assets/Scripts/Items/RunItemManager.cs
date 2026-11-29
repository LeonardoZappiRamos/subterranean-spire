using System;
using System.Collections.Generic;
using System.Linq;
using SubterraneanSpire.Combat;
using SubterraneanSpire.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace SubterraneanSpire.Items
{
    // After a room is cleared: pause, offer distinct random items (click or 1/2/3), apply the pick.
    public class RunItemManager : MonoBehaviour
    {
        [SerializeField] ItemData[] items;
        [SerializeField] PlayerShooting shooting;
        [SerializeField] PlayerMovement movement;
        [SerializeField] HealthSystem health;

        [Header("UI")]
        [SerializeField] GameObject panel;
        [SerializeField] Button[] choices;
        [SerializeField] TMP_Text[] names;
        [SerializeField] TMP_Text[] descriptions;

        public event Action Picked;

        List<ItemData> offered = new List<ItemData>();
        Action onChosen;

        void Awake()
        {
            panel.SetActive(false);
            for (var i = 0; i < choices.Length; i++)
            {
                var index = i;
                choices[i].onClick.AddListener(() => Choose(index));
            }
        }

        public void Offer(Action chosen)
        {
            onChosen = chosen;
            offered = items.OrderBy(_ => Random.value).Take(choices.Length).ToList();
            for (var i = 0; i < choices.Length; i++)
            {
                choices[i].gameObject.SetActive(i < offered.Count);
                if (i >= offered.Count) continue;
                names[i].text = offered[i].displayName;
                descriptions[i].text = offered[i].description;
            }
            panel.SetActive(true);
            Time.timeScale = 0f;
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (!panel.activeSelf || keyboard == null) return;
            for (var i = 0; i < choices.Length; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame)
                    Choose(i);
        }

        void Choose(int index)
        {
            if (!panel.activeSelf || index >= offered.Count) return;

            var item = offered[index];
            shooting.Apply(item);
            movement.Apply(item);
            if (item.maxHealth > 0f) health.AddMax(item.maxHealth);
            if (item.heal > 0f) health.Heal(item.heal);
            if (item.shield > 0f) health.AddShield(item.shield);

            panel.SetActive(false);
            Time.timeScale = 1f;
            Picked?.Invoke();
            onChosen?.Invoke();
        }
    }
}
