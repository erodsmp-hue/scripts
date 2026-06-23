using UnityEngine;
using UnityEngine.UI;

public class BackroomsSettingsHandler : MonoBehaviour
{
    [Header("Player References (Drag your Player/Camera scripts here to apply settings)")]
    public MonoBehaviour playerLookScript; // Optional: Hook up your camera look script
    public Camera mainCamera;              // Optional: Hook up your main camera

    private void Start()
    {
        // Load saved settings on startup
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVol", 1f);
    }

    // --- AUDIO ---
    public void SetMasterVolume(float val)
    {
        AudioListener.volume = val;
        PlayerPrefs.SetFloat("MasterVol", val);
    }

    // --- SENSITIVITY ---
    public void SetSensitivity(float val)
    {
        PlayerPrefs.SetFloat("Sensitivity", val);
        // TODO: If your player look script has a public 'sensitivity' float, apply it here!
        // Example: if(playerLookScript != null) playerLookScript.GetType().GetProperty("sensitivity")...
    }

    // --- FOV ---
    public void SetFOV(float val)
    {
        PlayerPrefs.SetFloat("FOV", val);
        if (mainCamera != null) mainCamera.fieldOfView = val;
    }
}