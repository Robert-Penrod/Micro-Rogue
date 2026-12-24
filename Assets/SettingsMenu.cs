using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class SettingsMenu : SimpleMenu
{
    const string MasterKey = "Settings.MasterVolume";
    const string MusicKey = "Settings.MusicVolume";
    const string SfxKey = "Settings.SfxVolume";
    const string AmbienceKey = "Settings.AmbienceVolume";
    const string FullscreenKey = "Settings.Fullscreen";
    const string WidthKey = "Settings.Width";
    const string HeightKey = "Settings.Height";
    const string FrameKey = "Settings.FrameRate";
    const string SyncKey = "Settings.VSync";
    static readonly int[] FrameRates = { -1, 30, 60, 75, 90, 120, 144, 165, 240, 360 };

    [SerializeField] SimpleMenu _mainMenu;
    [SerializeField] PauseMenu _pauseMenu;
    [SerializeField] GameObject _audioTab, _videoTab;

    [Serializable]
    class VolumeRow
    {
        public Slider Slider;
        public TextMeshProUGUI Value;

        public void Display(float level)
        {
            Slider.SetValueWithoutNotify(level);
            Value.text = $"{Mathf.RoundToInt(level * 100)}%";
        }
    }

    [Header("Audio")]
    [SerializeField] AudioMixerGroup _sfxGroup;
    [SerializeField] VolumeRow _master, _music, _sfx, _ambience;
    [Header("Video")]
    [SerializeField] TextMeshProUGUI _fullscreenLabel, _resolutionLabel, _frameLabel, _syncLabel;

    public static float MasterVolume { get; private set; }
    public static float MusicVolume { get; private set; }
    public static float SfxVolume { get; private set; }
    public static float AmbienceVolume { get; private set; }
    public static bool Fullscreen { get; private set; }
    public static bool VSync { get; private set; }
    public static int FrameRate { get; private set; }
    public static Vector2Int DisplaySize { get; private set; }
    static readonly List<Vector2Int> Sizes = new();
    bool _dirty;
    float _unmutedMusic;

    static float ReadVolume(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1f));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LoadSettings()
    {
        MasterVolume = ReadVolume(MasterKey);
        MusicVolume = ReadVolume(MusicKey);
        SfxVolume = ReadVolume(SfxKey);
        AmbienceVolume = ReadVolume(AmbienceKey);
        AudioListener.volume = MasterVolume;

        VSync = PlayerPrefs.GetInt(SyncKey, QualitySettings.vSyncCount) > 0;
        FrameRate = PlayerPrefs.GetInt(FrameKey, Application.targetFrameRate);
        if (Array.IndexOf(FrameRates, FrameRate) < 0) FrameRate = -1;
        ApplyTiming();

        Fullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
        Sizes.Clear();
        foreach (var mode in Screen.resolutions)
        {
            var size = new Vector2Int(mode.width, mode.height);
            if (!Sizes.Contains(size)) Sizes.Add(size);
        }
        DisplaySize = new Vector2Int(Screen.width, Screen.height);
        if (Sizes.Count == 0) Sizes.Add(DisplaySize);
        var saved = new Vector2Int(PlayerPrefs.GetInt(WidthKey), PlayerPrefs.GetInt(HeightKey));
        if (Sizes.Contains(saved) && saved != DisplaySize)
        {
            DisplaySize = saved;
            Screen.SetResolution(saved.x, saved.y, Fullscreen);
        }
        else if (Screen.fullScreen != Fullscreen) Screen.fullScreen = Fullscreen;
    }

    protected override void Awake()
    {
        base.Awake();
        AudioSpawner.SfxGroup = _sfxGroup;
        _master.Slider.onValueChanged.AddListener(SetMasterVolume);
        _music.Slider.onValueChanged.AddListener(SetMusicVolume);
        _sfx.Slider.onValueChanged.AddListener(SetSfxVolume);
        _ambience.Slider.onValueChanged.AddListener(SetAmbienceVolume);
        OnOpenChanged += open =>
        {
            if (open)
            {
                ShowAudio();
                RefreshVideo();
            }
            else SaveSettings();
        };
    }

    protected override void Start()
    {
        base.Start();
        // Unity's mixer is ready in Start. Keep the original music mix at 100%.
        _unmutedMusic = MusicVolume > 0 ? MusicVolume : 1f;
        if (PlayerPrefs.GetInt("MusicMuted") != 0) MusicVolume = 0;
        _master.Display(MasterVolume);
        ApplyChannel(_music, "MusicVolume", MusicVolume, -20.09816f);
        ApplyChannel(_sfx, "SfxVolume", SfxVolume);
        ApplyChannel(_ambience, "AmbienceVolume", AmbienceVolume);
    }

    protected override void Update()
    {
        base.Update();
        if (Input.GetKeyDown(KeyCode.M))
        {
            SetMusicVolume(MusicVolume > 0 ? 0 : _unmutedMusic);
            SaveSettings();
        }
    }

    public void OpenFromMain() => OpenFrom(_mainMenu);
    public void OpenFromPause() => OpenFrom(_pauseMenu);

    void OpenFrom(SimpleMenu source)
    {
        _prevMenu = source;
        source.SetOpen(false);
        SetOpen(true);
    }

    public void ShowAudio() => SetTab(true);
    public void ShowVideo() => SetTab(false);

    void SetTab(bool audio)
    {
        _audioTab.SetActive(audio);
        _videoTab.SetActive(!audio);
    }

    void ApplyChannel(VolumeRow row, string parameter, float level, float trim = 0)
    {
        float db = level <= 0 ? -80f : Mathf.Max(-80f, trim + 20f * Mathf.Log10(level));
        _sfxGroup.audioMixer.SetFloat(parameter, db);
        row.Display(level);
    }

    float StoreVolume(string key, float level)
    {
        level = Mathf.Clamp01(level);
        PlayerPrefs.SetFloat(key, level);
        _dirty = true;
        return level;
    }

    public void SetMasterVolume(float value)
    {
        MasterVolume = StoreVolume(MasterKey, value);
        AudioListener.volume = MasterVolume;
        _master.Display(MasterVolume);
    }

    public void SetMusicVolume(float value)
    {
        // Preserve the previous nonzero level for the M shortcut.
        MusicVolume = value > 0 ? StoreVolume(MusicKey, value) : 0;
        if (MusicVolume > 0) _unmutedMusic = MusicVolume;
        StoreInt("MusicMuted", MusicVolume == 0 ? 1 : 0);
        ApplyChannel(_music, "MusicVolume", MusicVolume, -20.09816f);
    }

    public void SetSfxVolume(float value)
    {
        SfxVolume = StoreVolume(SfxKey, value);
        ApplyChannel(_sfx, "SfxVolume", SfxVolume);
    }

    public void SetAmbienceVolume(float value)
    {
        AmbienceVolume = StoreVolume(AmbienceKey, value);
        ApplyChannel(_ambience, "AmbienceVolume", AmbienceVolume);
    }

    void StoreInt(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
        _dirty = true;
    }

    public void ToggleFullscreen() => SetFullscreen(!Fullscreen);
    public void ToggleVSync() => SetVSync(!VSync);

    public void SetFullscreen(bool value)
    {
        Fullscreen = value;
        StoreInt(FullscreenKey, value ? 1 : 0);
        Screen.SetResolution(DisplaySize.x, DisplaySize.y, value);
        RefreshVideo();
    }

    public void PreviousResolution() => StepResolution(-1);
    public void NextResolution() => StepResolution(1);

    void StepResolution(int delta)
    {
        int index = Sizes.IndexOf(DisplaySize);
        if (index < 0) index = delta > 0 ? -1 : 0;
        SetResolution(Sizes[(index + delta + Sizes.Count) % Sizes.Count]);
    }

    public void SetResolution(Vector2Int size)
    {
        if (!Sizes.Contains(size)) return;
        DisplaySize = size;
        StoreInt(WidthKey, size.x);
        StoreInt(HeightKey, size.y);
        Screen.SetResolution(size.x, size.y, Fullscreen);
        RefreshVideo();
    }

    public void PreviousFrameRate() => StepFrameRate(-1);
    public void NextFrameRate() => StepFrameRate(1);

    void StepFrameRate(int delta)
    {
        int index = Array.IndexOf(FrameRates, FrameRate);
        SetFrameRate(FrameRates[(index + delta + FrameRates.Length) % FrameRates.Length]);
    }

    public void SetFrameRate(int value)
    {
        if (Array.IndexOf(FrameRates, value) < 0) return;
        FrameRate = value;
        StoreInt(FrameKey, value);
        // Desktop VSync overrides Application.targetFrameRate.
        SetVSync(false);
    }

    public void SetVSync(bool value)
    {
        VSync = value;
        StoreInt(SyncKey, value ? 1 : 0);
        ApplyTiming();
        RefreshVideo();
    }

    static void ApplyTiming()
    {
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = VSync ? -1 : FrameRate;
    }

    void RefreshVideo()
    {
        _fullscreenLabel.text = Fullscreen ? "ON" : "OFF";
        _resolutionLabel.text = $"{DisplaySize.x} x {DisplaySize.y}";
        _frameLabel.text = VSync ? "V-SYNC" : FrameRate < 0 ? "UNLIMITED" : $"{FrameRate} FPS";
        _syncLabel.text = VSync ? "ON" : "OFF";
    }

    public void SaveSettings()
    {
        if (!_dirty) return;
        PlayerPrefs.Save();
        _dirty = false;
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) SaveSettings();
    }

    void OnDisable() => SaveSettings();
}
