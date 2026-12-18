using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Blocks.Gameplay.Core
{
    public static class PlayerControlSettings
    {
        private const string BindingsKey = "Nikke.PlayerBindings";
        private const string SensitivityKey = "Nikke.MouseSensitivity";

        public const float MinMouseSensitivity = 0.1f;
        public const float MaxMouseSensitivity = 3f;

        public static bool GameplayPaused { get; private set; }
        public static event Action GameplayPauseChanged;

        public static void SetGameplayPaused(bool paused)
        {
            if (GameplayPaused == paused)
                return;

            GameplayPaused = paused;
            GameplayPauseChanged?.Invoke();
        }

        public static float MouseSensitivity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), MinMouseSensitivity, MaxMouseSensitivity);
            set => PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, MinMouseSensitivity, MaxMouseSensitivity));
        }

        public static void LoadBindings(InputActionMap player)
        {
            player.LoadBindingOverridesFromJson(PlayerPrefs.GetString(BindingsKey, string.Empty));

            // Escape must always be available to open the in-game settings menu.
            foreach (InputAction action in player.actions)
            {
                if (action.name == "Menu")
                    continue;

                for (int i = 0; i < action.bindings.Count; i++)
                {
                    if (string.Equals(action.bindings[i].overridePath, "<Keyboard>/escape", StringComparison.OrdinalIgnoreCase))
                        action.RemoveBindingOverride(i);
                }
            }
        }

        public static void SaveBindings(InputActionMap player)
        {
            PlayerPrefs.SetString(BindingsKey, player.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }
    }
}
