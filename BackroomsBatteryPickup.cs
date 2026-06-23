using UnityEngine;

public class BackroomsBatteryPickup : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip pickupSound; // Drag your ElevenLabs sound here!

    public void OnInteract(BatteryInventory inventory)
    {
        // TryAddBattery() checks if you have space. If you do, it returns true!
        if (inventory.TryAddBattery())
        {
            if (pickupSound != null && Camera.main != null)
            {
                // This spawns a temporary audio player perfectly inside your head,
                // plays the sound, and deletes itself so it doesn't cut off when the battery dies.
                AudioSource.PlayClipAtPoint(pickupSound, Camera.main.transform.position, 1.0f);
            }

            // Remove the battery from the floor
            Destroy(gameObject);
        }
        else
        {
            Debug.Log("Inventory is full! Cannot pick up the battery.");
            // Optional: You could play a "buzzer" or "dry click" sound here to tell the player they are full!
        }
    }
}