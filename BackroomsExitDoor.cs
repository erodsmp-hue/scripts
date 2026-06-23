using System.Collections;
using UnityEngine;

public class BackroomsExitDoor : MonoBehaviour
{
    [Header("References")]
    public Transform doorMesh; // The part of the door that actually moves
    public AudioSource audioSource;

    [Header("Settings")]
    public AudioClip lockedRattleSound;
    public AudioClip heavyOpenSound;
    public Vector3 closedPosition;
    public Vector3 openPositionOffset = new Vector3(0, 4f, 0); // Slides up by 4 meters
    
    private bool isOpen = false;

    private void Start()
    {
        if (doorMesh != null) closedPosition = doorMesh.localPosition;
    }

    public void OnInteract()
    {
        if (isOpen) return;

        // Check the Singleton manager to see if we have power
        if (BackroomsObjectiveManager.Instance.IsPowerRestored())
        {
            StartCoroutine(OpenDoorRoutine());
        }
        else
        {
            // Door is locked!
            if (audioSource != null && lockedRattleSound != null)
                audioSource.PlayOneShot(lockedRattleSound);
            
            // Optional: You can trigger a UI message here like "NO POWER"
        }
    }

    private IEnumerator OpenDoorRoutine()
    {
        isOpen = true;

        if (audioSource != null && heavyOpenSound != null)
            audioSource.PlayOneShot(heavyOpenSound);

        Vector3 targetPos = closedPosition + openPositionOffset;
        float elapsed = 0f;
        float duration = 4.0f; // Takes 4 seconds to slowly grind open

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            // SmoothStep makes it start slow, speed up, and end slow
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration); 
            
            if (doorMesh != null)
                doorMesh.localPosition = Vector3.Lerp(closedPosition, targetPos, t);
            
            yield return null;
        }
    }
}