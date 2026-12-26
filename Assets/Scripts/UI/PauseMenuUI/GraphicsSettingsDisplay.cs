using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GraphicsSettingsDisplay : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown fpsLimitDropdown;
    [SerializeField] private TMP_Dropdown windowedResolutionDropdown;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private Toggle vSyncToggle;

    private OptionsManager _optionsManager;

    private List<Vector2Int> _availableWindowedResolutions;
    

    private void Awake()
    {
        _optionsManager = FindAnyObjectByType<OptionsManager>();
        
        PopulateResolutionDropdown();
    }
    
    public void OnWindowedResolutionChanged(int index)
    {
        if (index < 0 || index >= _availableWindowedResolutions.Count) return;

        var resolution = _availableWindowedResolutions[index];
        
        _optionsManager.SetWindowedResolution(resolution.x, resolution.y);
        RefreshDisplay();
    }
    public void OnFPSLimitChanged(int index)
    {
        var limits = _optionsManager.GetFPSLimits();
        if (index < 0 || index >= limits.Count) return;
        _optionsManager.SetFPSLimit(limits[index]);
        RefreshDisplay();
    }

    public void OnVSyncChanged(bool isEnabled)
    {
        _optionsManager.SetVSync(isEnabled);
        RefreshDisplay();
    }

    public void OnFullscreenChanged(bool isFullscreen)
    {
        _optionsManager.SetFullScreen(isFullscreen);
        RefreshDisplay();
    }

    public void OnResetToDefaults()
    {
        _optionsManager.SetFullScreen(true);
        _optionsManager.SetWindowedResolution(1280, 720);
        _optionsManager.SetVSync(true);
        _optionsManager.SetFPSLimit(60);
        RefreshDisplay();
    }
    public void RefreshDisplay()
    {
        var isFullscreen = _optionsManager.GetFullScreen();

        fullscreenToggle.SetIsOnWithoutNotify(isFullscreen);
        windowedResolutionDropdown.interactable = !isFullscreen;

        var vSync = _optionsManager.GetVSync();
        
        vSyncToggle.SetIsOnWithoutNotify(vSync);
        fpsLimitDropdown.interactable = !vSync;

        var fpsLimit = _optionsManager.GetFPSLimit();
        var limits = _optionsManager.GetFPSLimits();
        var fpsLimitIndex = 0;
        for (var i = 0; i < limits.Count; i++)
        {
            if (limits[i] == fpsLimit) fpsLimitIndex = i;
        }
        
        fpsLimitDropdown.SetValueWithoutNotify(fpsLimitIndex);

        var windowedResolution = new Vector2Int(_optionsManager.GetWindowedWidth(), _optionsManager.GetWindowedHeight());
        var resolutionIndex = _availableWindowedResolutions.IndexOf(windowedResolution);

        windowedResolutionDropdown.SetValueWithoutNotify(resolutionIndex);
        windowedResolutionDropdown.RefreshShownValue();
    }
    
    private void PopulateResolutionDropdown()
    {
        _availableWindowedResolutions = _optionsManager.GetAvailableWindowSizes();

        var options = new List<string>();
        foreach (var resolution in _availableWindowedResolutions)
        {
            options.Add($"{resolution.x} x {resolution.y}");
        }

        windowedResolutionDropdown.ClearOptions();
        windowedResolutionDropdown.AddOptions(options);
    }
}
