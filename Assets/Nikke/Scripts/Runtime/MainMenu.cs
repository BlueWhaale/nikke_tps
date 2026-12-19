using Blocks.Gameplay.Core;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

[RequireComponent(typeof(UIDocument))]
public sealed class MainMenu : MonoBehaviour
{
    private const string MainMenuScene = "Assets/Nikke/Scenes/MainMenu.unity";
    private const string MovementScene = "Assets/Shooter/TestScenes/[BB] Shooter.unity";
    private const string ShootingScene = "Assets/Nikke/TestScenes/Blacksmith Arena.unity";
    private const string VolumeKey = "Nikke.MasterVolume";
    private const string FullscreenKey = "Nikke.Fullscreen";
    private const string WindowWidthKey = "Nikke.WindowWidth";
    private const string WindowHeightKey = "Nikke.WindowHeight";
    private const string DisclaimerAcceptedKey = "Nikke.DisclaimerAccepted";
    private const int DisclaimerVersion = 2;

    private static readonly Vector2Int[] WindowResolutions =
    {
        new(960, 540), new(1024, 768), new(1280, 720), new(1366, 768),
        new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160)
    };

    [SerializeField] private bool inGame;

    private VisualElement actions;
    private VisualElement options;
    private VisualElement menuLayout;
    private VisualElement bindingList;
    private Slider volume;
    private Toggle fullscreen;
    private DropdownField windowResolution;
    private List<Vector2Int> availableWindowResolutions;
    private Vector2Int displayedWindowResolution;
    private Label volumeValue;
    private Label status;
    private Slider sensitivity;
    private Label sensitivityValue;
    private Label bindingStatus;
    private GameplayInputSystem_Actions inputActions;
    private InputActionRebindingExtensions.RebindingOperation rebind;
    private VisualElement documentRoot;
    private VisualElement returnConfirmation;
    private PanelSettings pausePanelSettings;
    private GameplayInputSystem_Actions pauseActions;
    private bool paused;
    private bool returningToMainMenu;
    private float previousTimeScale;
    private bool previousAudioPause;
    private int ignoreMenuInputFrame = -1;

    private static bool DisclaimerAccepted => PlayerPrefs.GetInt(DisclaimerAcceptedKey, 0) >= DisclaimerVersion;
    private bool IsReturnConfirmationOpen => returnConfirmation != null && !returnConfirmation.ClassListContains("hidden");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializeFullscreen()
    {
        bool isFullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) != 0;
        if (!isFullscreen || !Screen.fullScreen)
            SetFullscreen(isFullscreen);
    }

    private static Vector2Int GetSavedWindowResolution()
    {
        RectInt workArea = Screen.mainWindowDisplayInfo.workArea;
        Vector2Int maximum = new(Mathf.Max(1, workArea.width), Mathf.Max(1, workArea.height));
        return new Vector2Int(
            Mathf.Clamp(PlayerPrefs.GetInt(WindowWidthKey, 1280), 1, maximum.x),
            Mathf.Clamp(PlayerPrefs.GetInt(WindowHeightKey, 720), 1, maximum.y));
    }

    private static void SetFullscreen(bool enabled)
    {
        if (enabled)
        {
            var display = Screen.mainWindowDisplayInfo;
            Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
        }
        else
        {
            Vector2Int size = GetSavedWindowResolution();
            Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
        }
    }

    private void Start()
    {
        var document = GetComponent<UIDocument>();
        if (inGame)
        {
            pausePanelSettings = Instantiate(document.panelSettings);
            pausePanelSettings.sortingOrder = 100;
            document.panelSettings = pausePanelSettings;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        var root = document.rootVisualElement;
        documentRoot = root;
        actions = root.Q("menu-actions");
        options = root.Q("options-panel");
        menuLayout = root.Q(className: "menu-layout");
        volume = root.Q<Slider>("master-volume");
        volumeValue = root.Q<Label>("volume-value");
        status = root.Q<Label>("status");
        fullscreen = root.Q<Toggle>("fullscreen");
        windowResolution = root.Q<DropdownField>("window-resolution");
        InitializeControls(root);

        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        volume.SetValueWithoutNotify(AudioListener.volume);
        UpdateVolumeLabel(AudioListener.volume);
        RefreshDisplaySettings();
        volume.RegisterValueChangedCallback(evt =>
        {
            AudioListener.volume = evt.newValue;
            PlayerPrefs.SetFloat(VolumeKey, evt.newValue);
            UpdateVolumeLabel(evt.newValue);
        });
        fullscreen.RegisterValueChangedCallback(evt =>
        {
            SetFullscreen(evt.newValue);
            PlayerPrefs.SetInt(FullscreenKey, evt.newValue ? 1 : 0);
        });
        windowResolution.RegisterValueChangedCallback(evt =>
        {
            Vector2Int size = availableWindowResolutions[windowResolution.index];
            Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
        });

        root.Q<Button>("back").clicked += CloseOptions;
        options.RegisterCallback<NavigationCancelEvent>(evt =>
        {
            if (!inGame)
            {
                if (rebind != null)
                    rebind.Cancel();
                else
                    CloseOptions();
            }
            evt.StopPropagation();
        });

        if (inGame)
        {
            InitializePauseMenu(root);
            return;
        }

        var movementButton = root.Q<Button>("movement-test");
        movementButton.clicked += () => OpenScene(MovementScene);
        root.Q<Button>("shooting-test").clicked += () => OpenScene(ShootingScene);
        root.Q<Button>("options").clicked += ShowOptions;
        root.Q<Button>("quit").clicked += Quit;
        root.Q<Button>("creator-link").clicked += () => Application.OpenURL("https://github.com/BlueWhaale");
        var menu = root.Q("main-menu");
        var disclaimer = root.Q("disclaimer");
        var confirmation = root.Q<Toggle>("disclaimer-confirm");
        var continueButton = root.Q<Button>("disclaimer-continue");

        void EnterMenu()
        {
            disclaimer.AddToClassList("hidden");
            menu.RemoveFromClassList("hidden");
            FocusMenu(actions);
        }

        if (DisclaimerAccepted)
        {
            EnterMenu();
            return;
        }

        confirmation.SetValueWithoutNotify(false);
        continueButton.SetEnabled(false);
        confirmation.RegisterValueChangedCallback(evt => continueButton.SetEnabled(evt.newValue));
        continueButton.clicked += () =>
        {
            if (!confirmation.value)
                return;

            PlayerPrefs.SetInt(DisclaimerAcceptedKey, DisclaimerVersion);
            PlayerPrefs.Save();
            EnterMenu();
        };
        FocusMenu(disclaimer);
    }

    private void InitializePauseMenu(VisualElement root)
    {
        root.style.display = DisplayStyle.None;
        root.Q("disclaimer").AddToClassList("hidden");
        var menu = root.Q("main-menu");
        menu.RemoveFromClassList("hidden");
        menu.AddToClassList("pause-screen");
        menu.Q(className: "creator-credit").AddToClassList("hidden");
        status.AddToClassList("hidden");
        root.Q<Label>("options-title").text = "Paused / Settings";
        root.Q<Button>("back").text = "Resume";
        var returnButton = root.Q<Button>("return-main-menu");
        returnButton.RemoveFromClassList("hidden");
        returnButton.clicked += ShowReturnConfirmation;
        returnConfirmation = root.Q("return-confirmation");
        returnConfirmation.Q<Button>("cancel-return").clicked += CloseReturnConfirmation;
        returnConfirmation.Q<Button>("confirm-return").clicked += ReturnToMainMenu;
        returnConfirmation.RegisterCallback<NavigationCancelEvent>(evt =>
        {
            CloseReturnConfirmation();
            evt.StopPropagation();
        });

        pauseActions = new GameplayInputSystem_Actions();
        EnablePauseShortcut();
    }

    private void EnablePauseShortcut()
    {
        pauseActions.Player.Menu.Disable();
        PlayerControlSettings.LoadBindings(pauseActions.Player.Get());
        pauseActions.Player.Menu.Enable();
    }

    private void Update()
    {
        if (fullscreen != null)
            RefreshDisplaySettings();

        if (!inGame || pauseActions == null || returningToMainMenu || rebind != null || Time.frameCount == ignoreMenuInputFrame)
            return;

        bool escapePressed = Keyboard.current?.escapeKey.wasPressedThisFrame == true;
        if (paused)
        {
            if (escapePressed)
                CloseOptions();
        }
        else if (escapePressed || pauseActions.Player.Menu.WasPressedThisFrame())
        {
            PauseGame();
        }
    }

    private void RefreshDisplaySettings()
    {
        bool isFullscreen = Screen.fullScreen;
        fullscreen.SetValueWithoutNotify(isFullscreen);
        windowResolution.SetEnabled(!isFullscreen);

        Vector2Int size = isFullscreen
            ? GetSavedWindowResolution()
            : new Vector2Int(Screen.width, Screen.height);
        if (size == displayedWindowResolution)
            return;

        if (!isFullscreen)
        {
            PlayerPrefs.SetInt(WindowWidthKey, size.x);
            PlayerPrefs.SetInt(WindowHeightKey, size.y);
        }

        // Include the actual size when the player resizes the window manually.
        RectInt workArea = Screen.mainWindowDisplayInfo.workArea;
        availableWindowResolutions = WindowResolutions
            .Where(resolution => resolution.x <= workArea.width && resolution.y <= workArea.height)
            .Append(size)
            .Distinct()
            .OrderBy(resolution => resolution.x)
            .ThenBy(resolution => resolution.y)
            .ToList();
        windowResolution.choices = availableWindowResolutions
            .Select(resolution => $"{resolution.x} × {resolution.y}")
            .ToList();
        displayedWindowResolution = size;
        windowResolution.SetValueWithoutNotify(windowResolution.choices[availableWindowResolutions.IndexOf(size)]);
    }

    private void PauseGame()
    {
        paused = true;
        ignoreMenuInputFrame = Time.frameCount;
        pauseActions.Player.Menu.Disable();
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;

        PlayerControlSettings.SetGameplayPaused(true);
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        documentRoot.style.display = DisplayStyle.Flex;
        ShowOptions();
    }

    private void ResumeGame()
    {
        if (!paused)
            return;

        paused = false;
        ignoreMenuInputFrame = Time.frameCount;
        documentRoot.style.display = DisplayStyle.None;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        Cursor.lockState = returningToMainMenu ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = returningToMainMenu;
        PlayerControlSettings.SetGameplayPaused(false);
        if (!returningToMainMenu)
            EnablePauseShortcut();
    }

    private void ShowOptions()
    {
        actions.AddToClassList("hidden");
        menuLayout.AddToClassList("options-open");
        options.RemoveFromClassList("hidden");
        FocusMenu(options);
    }

    private static void FocusMenu(VisualElement menu)
    {
        menu.focusable = true;
        menu.tabIndex = -1;
        menu.Focus();
    }

    private void CloseOptions()
    {
        if (returningToMainMenu)
            return;

        if (IsReturnConfirmationOpen)
        {
            CloseReturnConfirmation();
            return;
        }

        rebind?.Cancel();
        PlayerPrefs.Save();
        if (inGame)
        {
            ResumeGame();
            return;
        }
        options.AddToClassList("hidden");
        menuLayout.RemoveFromClassList("options-open");
        actions.RemoveFromClassList("hidden");
        FocusMenu(actions);
    }

    private void ShowReturnConfirmation()
    {
        if (!paused || returningToMainMenu || IsReturnConfirmationOpen)
            return;

        options.SetEnabled(false);
        returnConfirmation.RemoveFromClassList("hidden");
        ignoreMenuInputFrame = Time.frameCount;
        FocusMenu(returnConfirmation);
    }

    private void CloseReturnConfirmation()
    {
        if (!IsReturnConfirmationOpen)
            return;

        returnConfirmation.AddToClassList("hidden");
        options.SetEnabled(true);
        ignoreMenuInputFrame = Time.frameCount;
        FocusMenu(options);
    }

    private void ReturnToMainMenu()
    {
        if (!paused || returningToMainMenu || !IsReturnConfirmationOpen)
            return;

        CloseReturnConfirmation();

        int buildIndex = SceneUtility.GetBuildIndexByScenePath(MainMenuScene);
        if (buildIndex < 0)
        {
            bindingStatus.text = "The main menu is missing from the build.";
            return;
        }

        rebind?.Cancel();
        PlayerPrefs.Save();
        returningToMainMenu = true;
        options.SetEnabled(false);
        bindingStatus.text = "Returning to main menu…";

        if (SceneManager.LoadSceneAsync(buildIndex) != null)
        {
            documentRoot.style.display = DisplayStyle.None;
        }
        else
        {
            returningToMainMenu = false;
            options.SetEnabled(true);
            bindingStatus.text = "Unable to load the main menu.";
        }
    }

    private void UpdateVolumeLabel(float value)
    {
        volumeValue.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private void InitializeControls(VisualElement root)
    {
        inputActions = new GameplayInputSystem_Actions();
        PlayerControlSettings.LoadBindings(inputActions.Player.Get());
        bindingList = root.Q("binding-list");
        bindingStatus = root.Q<Label>("binding-status");
        sensitivity = root.Q<Slider>("mouse-sensitivity");
        sensitivityValue = root.Q<Label>("sensitivity-value");
        sensitivity.lowValue = PlayerControlSettings.MinMouseSensitivity;
        sensitivity.highValue = PlayerControlSettings.MaxMouseSensitivity;
        sensitivity.SetValueWithoutNotify(PlayerControlSettings.MouseSensitivity);
        UpdateSensitivityLabel(sensitivity.value);
        sensitivity.RegisterValueChangedCallback(evt =>
        {
            PlayerControlSettings.MouseSensitivity = evt.newValue;
            UpdateSensitivityLabel(evt.newValue);
            PlayerPrefs.Save();
        });

        root.Q<Button>("reset-controls").clicked += () =>
        {
            inputActions.Player.Get().RemoveAllBindingOverrides();
            PlayerControlSettings.SaveBindings(inputActions.Player.Get());
            sensitivity.value = 1f;
            bindingStatus.text = "Default controls restored.";
            BuildBindingList();
        };
        BuildBindingList();
    }

    private void UpdateSensitivityLabel(float value)
    {
        sensitivityValue.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private void BuildBindingList()
    {
        bindingList.Clear();

        var header = new VisualElement();
        header.AddToClassList("binding-row");
        header.AddToClassList("binding-header");
        header.Add(new Label("Action"));
        foreach (string column in new[] { "Primary", "Alternate" })
        {
            var heading = new Label(column);
            heading.AddToClassList("binding-column");
            header.Add(heading);
        }
        bindingList.Add(header);

        var player = inputActions.Player;
        InputAction[] visibleActions =
        {
            player.Move, player.Jump, player.Crouch, player.Sprint,
            player.PrimaryAction, player.SecondaryAction, player.Reload, player.Menu
        };

        foreach (InputAction action in visibleActions)
        {
            var bindingsByAction = Enumerable.Range(0, action.bindings.Count)
                .Where(index => IsEditableBinding(action.bindings[index]))
                .GroupBy(index => GetBindingLabel(action, index, includeAlternate: false));

            foreach (var bindings in bindingsByAction)
            {
                var row = new VisualElement();
                row.AddToClassList("binding-row");
                row.Add(new Label(bindings.Key));

                foreach (int index in bindings)
                {
                    var button = new Button { text = GetBindingDisplay(action, index) };
                    button.AddToClassList("action");
                    button.AddToClassList("binding-button");
                    button.AddToClassList("binding-column");
                    button.clicked += () => StartRebind(action, index, button);
                    if (IsAlternateBinding(action.bindings[index]))
                    {
                        button.tooltip = "Click to assign an alternate input. Right-click to clear it.";
                        button.RegisterCallback<PointerUpEvent>(evt =>
                        {
                            if (evt.button == 1 && rebind == null)
                            {
                                action.ApplyBindingOverride(index, string.Empty);
                                PlayerControlSettings.SaveBindings(inputActions.Player.Get());
                                button.text = GetBindingDisplay(action, index);
                                bindingStatus.text = "Alternate binding cleared.";
                                evt.StopPropagation();
                            }
                        });
                    }
                    row.Add(button);
                }

                bindingList.Add(row);
            }
        }
    }

    private static bool IsEditableBinding(InputBinding binding)
    {
        return !binding.isComposite && (IsAlternateBinding(binding) ||
            binding.path.StartsWith("<Keyboard>/") || binding.path.StartsWith("<Mouse>/"));
    }

    private static bool IsAlternateBinding(InputBinding binding)
    {
        return binding.name == "Alternate" || (binding.path?.EndsWith("Arrow") ?? false);
    }

    private static string GetBindingDisplay(InputAction action, int index)
    {
        return string.IsNullOrEmpty(action.bindings[index].effectivePath)
            ? string.Empty
            : action.GetBindingDisplayString(index);
    }

    private static string GetBindingLabel(InputAction action, int index, bool includeAlternate = true)
    {
        switch (action.name)
        {
            case "Move":
                InputBinding binding = action.bindings[index];
                string direction = binding.name switch
                {
                    "up" => "Forward",
                    "down" => "Backward",
                    "left" => "Left",
                    _ => "Right"
                };
                return includeAlternate && IsAlternateBinding(binding) ? $"Move {direction} (Alt)" : $"Move {direction}";
            case "PrimaryAction": return "Fire";
            case "SecondaryAction": return "Aim";
            case "Previous": return "Previous weapon";
            case "Next": return "Next weapon";
            default: return action.name;
        }
    }

    private void StartRebind(InputAction action, int index, Button button)
    {
        if (rebind != null)
            return;

        button.text = "Waiting…";
        bindingStatus.text = "Press a key or mouse button within 10 seconds.";
        options.SetEnabled(false);

        rebind = new InputActionRebindingExtensions.RebindingOperation()
            .WithAction(action)
            .WithTargetBinding(index)
            .WithExpectedControlType<ButtonControl>()
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsHavingToMatchPath("<Mouse>")
            .WithControlsExcluding("<Mouse>/clickCount")
            .WithMatchingEventsBeingSuppressed()
            .WithTimeout(10f)
            .OnApplyBinding((operation, path) =>
            {
                if (action.name != "Menu" && operation.selectedControl is KeyControl key && key.keyCode == Key.Escape)
                {
                    bindingStatus.text = "Escape is reserved for the settings menu.";
                    return;
                }

                foreach (InputAction other in inputActions.Player.Get().actions)
                {
                    for (int i = 0; i < other.bindings.Count; i++)
                    {
                        if (other == action && i == index)
                            continue;
                        string existingPath = other.bindings[i].effectivePath;
                        if (!string.IsNullOrEmpty(existingPath) && InputControlPath.Matches(existingPath, operation.selectedControl))
                        {
                            bindingStatus.text = $"Already assigned to {GetBindingLabel(other, i)}.";
                            return;
                        }
                    }
                }

                action.ApplyBindingOverride(index, path);
                PlayerControlSettings.SaveBindings(inputActions.Player.Get());
                bindingStatus.text = "Binding saved.";
            })
            .OnComplete(operation => FinishRebind(button, action, index))
            .OnCancel(operation =>
            {
                bindingStatus.text = "Binding cancelled.";
                FinishRebind(button, action, index);
            });
        rebind.Start();
    }

    private void FinishRebind(Button button, InputAction action, int index)
    {
        ignoreMenuInputFrame = Time.frameCount;
        rebind.Dispose();
        rebind = null;
        button.text = GetBindingDisplay(action, index);
        options.SetEnabled(true);
        FocusMenu(options);
    }

    private void OnEnable()
    {
        if (pauseActions != null)
            EnablePauseShortcut();
    }

    private void OnDisable()
    {
        rebind?.Cancel();
        if (pauseActions == null)
            return;

        if (paused)
        {
            CloseReturnConfirmation();
            PlayerPrefs.Save();
            ResumeGame();
        }
        pauseActions.Player.Menu.Disable();
    }

    private void OnDestroy()
    {
        rebind?.Dispose();
        if (paused)
        {
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
            PlayerControlSettings.SetGameplayPaused(false);
        }
        if (pauseActions != null)
        {
            pauseActions.Player.Menu.Disable();
            pauseActions.Dispose();
        }
        inputActions?.Dispose();
        if (pausePanelSettings != null)
            Destroy(pausePanelSettings);
    }

    private void OpenScene(string scene)
    {
        if (!DisclaimerAccepted)
            return;

        int buildIndex = SceneUtility.GetBuildIndexByScenePath(scene);
        if (buildIndex < 0)
        {
            status.text = "This test scene is missing from the build.";
            return;
        }

        actions.SetEnabled(false);
        status.text = "Loading…";
        SceneManager.LoadSceneAsync(buildIndex);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
