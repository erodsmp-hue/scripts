using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.InputSystem;

public class BackroomsCinematicReload : MonoBehaviour
{
    [Header("References")]
    public BatteryInventory inventory;
    public Camera mainCamera;
    public Image blackoutOverlay;
    public AudioSource audioSource;

    [Header("Settings")]
    public Key reloadKey = Key.R;
    public float lookDownAngle = 65f; // How far down the head bows
    public float animationSpeed = 0.4f; // How fast the head bows down
    public float darknessDuration = 1.0f; // How long you stay in pitch black

    [Header("Audio (Optional)")]
    public AudioClip fumblingSound; // Sound of digging in pockets/zipper
    public AudioClip clickSound; // Satisfying *CLACK* of battery sliding in
    public AudioClip noBatteryDryClick; // Small click if you have no batteries

    private bool isReloading = false;
    private MonoBehaviour playerMovementScript;
    private PlayerInteractor playerInteractor;

    private void Awake()
    {
        if (inventory == null) inventory = FindFirstObjectByType<BatteryInventory>();
        if (mainCamera == null) mainCamera = Camera.main;

        // Automatically find your player scripts to pause them during the animation
        playerMovementScript = FindFirstObjectByType<BackroomsPlayer>();
        playerInteractor = FindFirstObjectByType<PlayerInteractor>();

        if (blackoutOverlay != null)
        {
            Color c = blackoutOverlay.color;
            c.a = 0f;
            blackoutOverlay.color = c;
            blackoutOverlay.raycastTarget = false; // Ensure it doesn't block clicking
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current[reloadKey].wasPressedThisFrame)
        {
            if (!isReloading && blackoutOverlay != null)
            {
                TryReload();
            }
        }
    }

    private void TryReload()
    {
        if (inventory == null) return;

        // Check if we actually have spare batteries
        if (inventory.StoredBatteries > 0)
        {
            StartCoroutine(ReloadSequence());
        }
        else
        {
            // Play a dry "click" to let the player know they are out of batteries
            if (noBatteryDryClick != null && audioSource != null)
                audioSource.PlayOneShot(noBatteryDryClick);
        }
    }

    private IEnumerator ReloadSequence()
    {
        isReloading = true;

        // 1. Disable player control to prevent mouse glitching
        if (playerMovementScript != null) playerMovementScript.enabled = false;
        if (playerInteractor != null) playerInteractor.enabled = false;

        // 2. Play fumbling/pocket sound
        if (audioSource != null && fumblingSound != null)
            audioSource.PlayOneShot(fumblingSound);

        float elapsed = 0f;
        Quaternion originalCamRot = mainCamera.transform.localRotation;
        
        // Calculate the "Look Down" rotation
        Quaternion targetCamRot = Quaternion.Euler(lookDownAngle, originalCamRot.eulerAngles.y, originalCamRot.eulerAngles.z);

        // 3. Smoothly bow head down and fade screen to black
        while (elapsed < animationSpeed)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / animationSpeed);

            if (blackoutOverlay != null)
            {
                Color c = blackoutOverlay.color;
                c.a = Mathf.Lerp(0f, 1f, t);
                blackoutOverlay.color = c;
            }

            if (mainCamera != null)
                mainCamera.transform.localRotation = Quaternion.Slerp(originalCamRot, targetCamRot, t);

            yield return null;
        }

        // Ensure we are in absolute pitch black
        if (blackoutOverlay != null) blackoutOverlay.color = new Color(0, 0, 0, 1);

        // 4. Play the satisfying battery insertion sound while pitch black
        if (audioSource != null && clickSound != null)
            audioSource.PlayOneShot(clickSound);

        // 5. ACTUAL RELOAD HAPPENS HERE (Updates UI and Flashlight silently in the dark)
        inventory.TryUseStoredBattery();

        // Wait in terrified darkness
        yield return new WaitForSeconds(darknessDuration);

        // 6. Look back up and fade light back in
        elapsed = 0f;
        while (elapsed < animationSpeed)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / animationSpeed);

            if (blackoutOverlay != null)
            {
                Color c = blackoutOverlay.color;
                c.a = Mathf.Lerp(1f, 0f, t);
                blackoutOverlay.color = c;
            }

            if (mainCamera != null)
                mainCamera.transform.localRotation = Quaternion.Slerp(targetCamRot, originalCamRot, t);

            yield return null;
        }

        // Clean up
        if (blackoutOverlay != null) blackoutOverlay.color = new Color(0, 0, 0, 0);
        if (mainCamera != null) mainCamera.transform.localRotation = originalCamRot;

        // 7. Return control to the player
        if (playerMovementScript != null) playerMovementScript.enabled = true;
        if (playerInteractor != null) playerInteractor.enabled = true;

        isReloading = false;
    }
}