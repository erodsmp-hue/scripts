using UnityEngine;

public class BackroomsObjectiveManager : MonoBehaviour
{
    public static BackroomsObjectiveManager Instance;

    [Header("Settings")]
    public int totalBreakers = 3;
    private int breakersActivated = 0;

    private void Awake()
    {
        // Singleton setup so other scripts can find this instantly
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void ActivateBreaker()
    {
        breakersActivated++;
        Debug.Log($"Breaker Flipped! ({breakersActivated}/{totalBreakers})");

        if (breakersActivated >= totalBreakers)
        {
            PowerRestored();
        }
    }

    public bool IsPowerRestored()
    {
        return breakersActivated >= totalBreakers;
    }

    private void PowerRestored()
    {
        Debug.Log("POWER RESTORED! THE EXIT IS OPEN!");
        // We will add map-wide alarms or lights turning on here later!
    }
}