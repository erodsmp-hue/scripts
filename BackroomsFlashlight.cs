using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class BackroomsFlashlight : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light flashlight;
    
    [Header("Settings")]
    [SerializeField] private bool startEnabled = true;
    [SerializeField] private bool enableFlicker = true;

    [Header("Audio")]
    [SerializeField] private AudioClip clickOnSound;
    [SerializeField] private AudioClip clickOffSound;

    private AudioSource audioSource;
    private bool isOn;
    private bool isFlickering;

    private void Start()
    {
        if (flashlight == null) flashlight = GetComponent<Light>();
        
        // Automatically create an AudioSource so you don't have to add it in the editor
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D sound (plays right in your ears)

        isOn = startEnabled;
        if (flashlight != null) flashlight.enabled = isOn;
    }

    private void Update()
    {
        // Check if F is pressed AND ensure the light isn't currently in the middle of a flicker
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame && flashlight != null && !isFlickering)
        {
            ToggleFlashlight();
        }
    }

    private void ToggleFlashlight()
    {
        isOn = !isOn;

        if (isOn)
        {
            if (enableFlicker)
            {
                StartCoroutine(FlickerOnRoutine());
            }
            else
            {
                flashlight.enabled = true;
                if (clickOnSound != null) audioSource.PlayOneShot(clickOnSound);
            }
        }
        else
        {
            // Turn off instantly with a dull click
            flashlight.enabled = false;
            if (clickOffSound != null) audioSource.PlayOneShot(clickOffSound);
        }
    }

    private IEnumerator FlickerOnRoutine()
    {
        isFlickering = true;
        
        // Play the loud mechanical click immediately
        if (clickOnSound != null) audioSource.PlayOneShot(clickOnSound);

        int flickers = Random.Range(1, 4); // Flickers 1 to 3 times
        
        // Rapidly flash the light on and off
        for (int i = 0; i < flickers; i++)
        {
            flashlight.enabled = true;
            yield return new WaitForSeconds(Random.Range(0.02f, 0.06f)); // Light spike
            
            flashlight.enabled = false;
            yield return new WaitForSeconds(Random.Range(0.02f, 0.08f)); // Dark gap
        }

        // Settle into the solid beam
        flashlight.enabled = true;
        isFlickering = false;
    }
}