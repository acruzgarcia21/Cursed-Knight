using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using TMPro;

public class OptionsManager : MonoBehaviour
{
    private AudioManager _audioManager;
    
    private string _settingsSavePath;
    private string _lastSavedJson;
    private bool _settingsLoaded;
    public event Action OnSettingsSaveFailed;

    private static readonly int[] FpsLimits = { 30, 60, 120, -1 };
    private static readonly Vector2Int[] WindowSizes =
    {
        new(1280, 720), new(1600, 900), new(1920, 1080), new(2560, 1440), new(3840, 2160)
    };

    // Volume Settings Attributes
    private bool _mutingAudio;
    
    private float _masterVolume       = 1f;
    private float _musicVolume        = 1f;
    private float _soundEffectsVolume = 1f;
    
    // Graphics Settings Attributes
    private bool _isFullscreen = true;
    private bool _vSync = true;

    private int _fpsLimit = 60;

    private int _windowWidth = 1280;
    private int _windowHeight = 720;
    
    private bool _reduceMotion;
    private bool _confirmEndTurn;

    // Font Settings Attributes
    public List<TMP_FontAsset> fontList;

    private void Awake()
    {
        _audioManager = FindAnyObjectByType<AudioManager>();
        
        _settingsSavePath = Path.Combine(Application.persistentDataPath, "settings.json");
    }

    private void Start()
    {
        LoadSettings();
    }
    
    // =========================================================
    // Graphics Settings
    // =========================================================

    public IReadOnlyList<int> GetFPSLimits() => FpsLimits;

    public List<Vector2Int> GetAvailableWindowSizes()
    {
        var display = Screen.currentResolution;
        var available = new List<Vector2Int>();
        foreach (var size in WindowSizes)
        {
            if (size.x <= display.width && size.y <= display.height) available.Add(size);
        }

        if (available.Count == 0)
        {
            // Keep a 16:9 option even on displays smaller than 720p.
            var scale = Mathf.Min(display.width / 16, display.height / 9);
            available.Add(scale > 0 ? new Vector2Int(scale * 16, scale * 9) : WindowSizes[0]);
        }
        return available;
    }

    public void SetFPSLimit(int fpsLimit)
    {
        _fpsLimit = Array.IndexOf(FpsLimits, fpsLimit) >= 0 ? fpsLimit : 60;

        Application.targetFrameRate = _fpsLimit;
    }

    public int GetFPSLimit()
    {
        return _fpsLimit;
    }

    public void SetWindowedResolution(int width, int height)
    {
        var sizes = GetAvailableWindowSizes();
        var size = new Vector2Int(width, height);
        if (!sizes.Contains(size))
        {
            size = Array.IndexOf(WindowSizes, size) >= 0 ? sizes[sizes.Count - 1] : sizes[0];
        }

        _windowWidth = size.x;
        _windowHeight = size.y;

        if (_isFullscreen) return;
        
        Screen.SetResolution(_windowWidth, _windowHeight, FullScreenMode.Windowed);
    }

    public int GetWindowedWidth()
    {
        return _windowWidth;
    }

    public int GetWindowedHeight()
    {
        return _windowHeight;
    }
    
    public void SetFullScreen(bool isFullscreen)
    {
        _isFullscreen = isFullscreen;

        if (isFullscreen)
        {
            var desktop = Screen.currentResolution;
            Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
        }
        else
        {
            SetWindowedResolution(_windowWidth, _windowHeight);
        }
    }

    public void SetVSync(bool isEnabled)
    {
        _vSync = isEnabled;

        QualitySettings.vSyncCount = _vSync ? 1 : 0;
    }

    public bool GetVSync()
    {
        return _vSync;
    }

    public bool GetFullScreen()
    {
        return _isFullscreen;
    }
    
    // =========================================================
    // Volume Settings
    // =========================================================

    public void SetMasterVolume(float volume)
    {
        _masterVolume = Mathf.Clamp01(volume);
        _audioManager.SetMasterVolume(_masterVolume);
    }

    public void SetMusicVolume(float volume)
    {
        _musicVolume = Mathf.Clamp01(volume);
        _audioManager.SetMusicVolume(_musicVolume);
    }

    public void SetSoundEffectsVolume(float volume)
    {
        _soundEffectsVolume = Mathf.Clamp01(volume);
        _audioManager.SetSoundEffectsVolume(_soundEffectsVolume);
    }

    public float GetMasterVolume()
    {
        return _masterVolume;
    }

    public float GetMusicVolume()
    {
        return _musicVolume;
    }

    public float GetSoundEffectsVolume()
    {
        return _soundEffectsVolume;
    }
    
    public void SetMutingAudio(bool isMuted)
    {
        _mutingAudio = isMuted;
        _audioManager.SetMuted(_mutingAudio);
    }

    public bool GetMutingAudio()
    {
        return _mutingAudio;
    }
    
    // =========================================================
    // Settings Persistence
    // =========================================================

    public void RestoreSettings(SettingsData settingsData)
    {
        SetMasterVolume(settingsData.GetMasterVolume());
        SetMusicVolume(settingsData.GetMusicVolume());
        SetSoundEffectsVolume(settingsData.GetSoundEffectsVolume());
        SetMutingAudio(settingsData.GetMutingAudio());

        SetWindowedResolution(settingsData.GetWindowedWidth(), settingsData.GetWindowedHeight());
        SetFullScreen(settingsData.GetFullScreen());
        SetVSync(settingsData.GetVSync());
        SetFPSLimit(settingsData.GetFPSLimit());
        SetReduceMotion(settingsData.GetReduceMotion());
        SetConfirmEndTurn(settingsData.GetConfirmEndTurn());
    }
    
    private string GetSettingsJson()
    {
        var settingsData = 
            new SettingsData(
                GetMutingAudio(), 
                GetMasterVolume(), 
                GetMusicVolume(), 
                GetSoundEffectsVolume(), 
                GetFullScreen(), 
                GetVSync(), 
                GetFPSLimit(), 
                GetWindowedWidth(), 
                GetWindowedHeight(), 
                GetReduceMotion(), 
                GetConfirmEndTurn());

        return JsonUtility.ToJson(settingsData, true);
    }

    public void SaveSettings()
    {
        WriteSettings(GetSettingsJson(), true);
    }

    private void OnApplicationQuit()
    {
        if (!_settingsLoaded) return;
        var json = GetSettingsJson();
        if (json != _lastSavedJson) WriteSettings(json, false);
    }

    private void WriteSettings(string json, bool notifyPlayer)
    {
        var tempPath = _settingsSavePath + ".tmp";
        try
        {
            File.WriteAllText(tempPath, json);
            if (File.Exists(_settingsSavePath)) File.Replace(tempPath, _settingsSavePath, null);
            else File.Move(tempPath, _settingsSavePath);

            _lastSavedJson = json;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogError($"OptionsManager: Could not save settings. {exception.Message}");
            if (notifyPlayer) OnSettingsSaveFailed?.Invoke();
        }
    }

    private static SettingsData DefaultSettings()
    {
        return new SettingsData(
            false, 
            1f, 
            1f, 
            1f, 
            true, 
            true, 
            60, 
            1280, 
            720);
    }

    public void LoadSettings()
    {
        var settingsData = DefaultSettings();
        try
        {
            if (File.Exists(_settingsSavePath))
            {
                var json = File.ReadAllText(_settingsSavePath).Trim();
                if (!json.StartsWith("{") || !json.EndsWith("}"))
                    throw new ArgumentException("Expected a settings object.");

                // Missing fields in older settings files keep their defaults.
                JsonUtility.FromJsonOverwrite(json, settingsData);
            }
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
        {
            Debug.LogWarning($"OptionsManager: Using default settings. {exception.Message}");
            settingsData = DefaultSettings();
        }

        RestoreSettings(settingsData);
        // Avoid replacing an unreadable file on quit unless the player changed something.
        _lastSavedJson = GetSettingsJson();
        _settingsLoaded = true;
    }
    
    // =========================================================
    // Font Settings
    // =========================================================

    public TMP_FontAsset GetFontClass(string classID)
    {
        return classID switch
        {
            "MenuText" => fontList[0],
            "CardTitle" => fontList[1],
            "CardBody" => fontList[2],
            "CardBodyBold" => fontList[3],
            "MenuTextBold" => fontList[4],
            _ => fontList[0]
        };
    }

    public void SetReduceMotion(bool isEnabled)
    {
        _reduceMotion = isEnabled;
    }

    public bool GetReduceMotion()
    {
        return _reduceMotion;
    }

    public void SetConfirmEndTurn(bool isEnabled)
    {
        _confirmEndTurn = isEnabled;
    }

    public bool GetConfirmEndTurn()
    {
        return _confirmEndTurn;
    }
}
