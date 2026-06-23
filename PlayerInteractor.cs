using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteractor : MonoBehaviour
{
    [Header("Settings")]
    public float interactRange = 4f; // Increased slightly for comfort
    public Key interactKey = Key.E;

    [Header("References")]
    public BatteryInventory inventory;
    public BatteryInventoryCanvasUIBackroomsCleanCentered inventoryUI; 
    public BackroomsObjectiveManager objectiveManager;

    private MonoBehaviour currentTarget;

    private void Awake()
    {
        if (inventory == null) inventory = FindFirstObjectByType<BatteryInventory>();
        if (inventoryUI == null) inventoryUI = FindFirstObjectByType<BatteryInventoryCanvasUIBackroomsCleanCentered>();
        if (objectiveManager == null) objectiveManager = FindFirstObjectByType<BackroomsObjectiveManager>();
    }

    private void Update()
    {
        HandleRaycast();
        HandleInteraction();
    }

private void HandleRaycast()
    {
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, interactRange, ~0, QueryTriggerInteraction.Collide))
        {
            var battery = hit.collider.GetComponent<BackroomsBatteryPickup>();
            var breaker = hit.collider.GetComponent<BackroomsBreakerBox>();
            var door = hit.collider.GetComponent<GlowingExitDoor>(); // <--- CHANGED HERE

            if (battery != null) { currentTarget = battery; if (inventoryUI != null) inventoryUI.ShowInteractPrompt(true); return; }
            if (breaker != null) { currentTarget = breaker; if (inventoryUI != null) inventoryUI.ShowInteractPrompt(true); return; }
            if (door != null) { currentTarget = door; if (inventoryUI != null) inventoryUI.ShowInteractPrompt(true); return; } // <--- CHANGED HERE
        }

        currentTarget = null;
        if (inventoryUI != null) inventoryUI.ShowInteractPrompt(false);
    }

    private void HandleInteraction()
    {
        if (Keyboard.current != null && Keyboard.current[interactKey].wasPressedThisFrame && currentTarget != null)
        {
            if (currentTarget is BackroomsBatteryPickup bat) { bat.OnInteract(inventory); }
            else if (currentTarget is BackroomsBreakerBox brk) { brk.OnInteract(); }
            else if (currentTarget is GlowingExitDoor dr) { dr.OnInteract(); } // <--- CHANGED HERE

            currentTarget = null;
            if (inventoryUI != null) inventoryUI.ShowInteractPrompt(false);
        }
    }
}