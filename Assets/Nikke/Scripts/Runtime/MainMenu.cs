using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

[RequireComponent(typeof(UIDocument))]
public sealed class MainMenu : MonoBehaviour
{
    private const string MovementScene = "Assets/Shooter/TestScenes/[BB] Shooter.unity";
    private const string ShootingScene = "Assets/Nikke/TestScenes/Blacksmith Arena.unity";
    private const string VolumeKey = "Nikke.MasterVolume";
    private const string FullscreenKey = "Nikke.Fullscreen";
    private const string DisclaimerAcceptedKey = "Nikke.DisclaimerAccepted";
    private const int DisclaimerVersion = 2;

    private VisualElement actions;
    private VisualElement options;
    private Button optionsButton;
    private Slider volume;
    private Label volumeValue;
    private Label status;

    private static bool DisclaimerAccepted => PlayerPrefs.GetInt(DisclaimerAcceptedKey, 0) >= DisclaimerVersion;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        var root = GetComponent<UIDocument>().rootVisualElement;
        actions = root.Q("menu-actions");
        options = root.Q("options-panel");
        optionsButton = root.Q<Button>("options");
        volume = root.Q<Slider>("master-volume");
        volumeValue = root.Q<Label>("volume-value");
        status = root.Q<Label>("status");
        var fullscreen = root.Q<Toggle>("fullscreen");

        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        bool isFullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
        if (Screen.fullScreen != isFullscreen)
            Screen.fullScreen = isFullscreen;

        volume.SetValueWithoutNotify(AudioListener.volume);
        UpdateVolumeLabel(AudioListener.volume);
        fullscreen.SetValueWithoutNotify(isFullscreen);
        volume.RegisterValueChangedCallback(evt =>
        {
            AudioListener.volume = evt.newValue;
            PlayerPrefs.SetFloat(VolumeKey, evt.newValue);
            UpdateVolumeLabel(evt.newValue);
        });
        fullscreen.RegisterValueChangedCallback(evt =>
        {
            Screen.fullScreen = evt.newValue;
            PlayerPrefs.SetInt(FullscreenKey, evt.newValue ? 1 : 0);
        });

        var movementButton = root.Q<Button>("movement-test");
        movementButton.clicked += () => OpenScene(MovementScene);
        root.Q<Button>("shooting-test").clicked += () => OpenScene(ShootingScene);
        optionsButton.clicked += ShowOptions;
        root.Q<Button>("back").clicked += CloseOptions;
        root.Q<Button>("quit").clicked += Quit;
        root.Q<Button>("creator-link").clicked += () => Application.OpenURL("https://github.com/BlueWhaale");
        options.RegisterCallback<NavigationCancelEvent>(evt =>
        {
            CloseOptions();
            evt.StopPropagation();
        });
        var menu = root.Q("main-menu");
        var disclaimer = root.Q("disclaimer");
        var confirmation = root.Q<Toggle>("disclaimer-confirm");
        var continueButton = root.Q<Button>("disclaimer-continue");

        void EnterMenu()
        {
            disclaimer.AddToClassList("hidden");
            menu.RemoveFromClassList("hidden");
            movementButton.Focus();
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
        confirmation.Focus();
    }

    private void ShowOptions()
    {
        actions.AddToClassList("hidden");
        options.RemoveFromClassList("hidden");
        volume.Focus();
    }

    private void CloseOptions()
    {
        PlayerPrefs.Save();
        options.AddToClassList("hidden");
        actions.RemoveFromClassList("hidden");
        optionsButton.Focus();
    }

    private void UpdateVolumeLabel(float value)
    {
        volumeValue.text = $"{Mathf.RoundToInt(value * 100f)}%";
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
