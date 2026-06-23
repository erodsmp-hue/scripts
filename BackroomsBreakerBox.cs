using System.Collections;
using UnityEngine;

public class BackroomsBreakerBox : MonoBehaviour
{
    [Header("References")]
    public Transform switchHandle;      // The physical lever to pull down
    public Light statusLight;           // A small point light on the box
    public ParticleSystem sparkVFX;     // A spark particle system
    public AudioSource audioSource;     

    [Header("Settings")]
    public AudioClip switchClunkSound;
    public AudioClip electricSparkSound;
    
    // The rotation angles for the handle (Adjust these based on your 3D model)
    public Vector3 offRotation = new Vector3(0, 0, 0);
    public Vector3 onRotation = new Vector3(90, 0, 0); 

    private bool isActivated = false;

    private void Start()
    {
        // Set initial state
        if (statusLight != null) statusLight.color = Color.red;
        if (switchHandle != null) switchHandle.localRotation = Quaternion.Euler(offRotation);
    }

    // Called by the PlayerInteractor
    public void OnInteract()
    {
        if (isActivated) return; // Can only pull it once
        isActivated = true;

        // Tell the manager we flipped it
        BackroomsObjectiveManager.Instance.ActivateBreaker();

        // Start the visual effects and animation
        StartCoroutine(PullSwitchRoutine());
    }

    private IEnumerator PullSwitchRoutine()
    {
        // 1. Play Clunk Sound
        if (audioSource != null && switchClunkSound != null) 
            audioSource.PlayOneShot(switchClunkSound);

        // 2. Animate Handle Pull (Smooth Lerp)
        float elapsed = 0f;
        float duration = 0.25f; // Quarter of a second pull
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (switchHandle != null)
                switchHandle.localRotation = Quaternion.Euler(Vector3.Lerp(offRotation, onRotation, t));
            yield return null;
        }

        // 3. Fire VFX and Sounds
        if (sparkVFX != null) sparkVFX.Play();
        if (audioSource != null && electricSparkSound != null) 
            audioSource.PlayOneShot(electricSparkSound);

        // 4. Change Status Light to Green
        if (statusLight != null) statusLight.color = Color.green;
    }
}