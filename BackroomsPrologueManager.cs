using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BackroomsPrologueManager : MonoBehaviour
{
    // ✅ STATIC FLAG: True cross-scene persistence without PlayerPrefs bugs
    public static bool hasPlayedIntroThisSession = false;

    [Header("References")]
    public Transform playerRoot;
    public Transform cameraRoot;
    public Transform blueTapeCenter;
    public Image blackoutScreen;
    public GameObject wakeUpSystem;
    public GameObject prologueRoom;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip noClipSound;
    public MonoBehaviour playerMovementScript;

    [Header("Cinematic Timings")]
    [SerializeField] private float initialBlackoutDuration = 1.5f;
    [SerializeField] private float fadeInDuration = 2.5f;
    [SerializeField] private float stareDuration = 2.0f;
    [SerializeField] private float walkDuration = 4.5f;
    [SerializeField] private float postNoclipVoidDuration = 3.0f;
    [SerializeField] private float glitchDuration = 0.6f;
    [SerializeField] private float glitchShakeIntensity = 25f;
    [SerializeField] private float bobAmplitude = 0.05f;
    [SerializeField] private float bobFrequency = 2.0f;

    private Vector3 savedMazePosition;
    private Quaternion savedMazeRotation;
    private Vector3 initialCameraLocalPos;

    private void Awake()
    {
        if (cameraRoot != null) initialCameraLocalPos = cameraRoot.localPosition;

        // ✅ INSTANT RESPAWN CHECK: If we already played the intro, destroy it immediately!
        if (hasPlayedIntroThisSession)
        {
            if (wakeUpSystem != null) wakeUpSystem.SetActive(true);
            if (prologueRoom != null) Destroy(prologueRoom);
            if (blackoutScreen != null) blackoutScreen.color = Color.black;
            Destroy(gameObject); // Kill manager
        }
    }

    private void Start()
    {
        if (hasPlayedIntroThisSession) return;

        hasPlayedIntroThisSession = true; // Mark as played for the rest of the play session

        // 1. Save where the player is currently standing in the real maze
        if (playerRoot != null)
        {
            savedMazePosition = playerRoot.position;
            savedMazeRotation = playerRoot.rotation;
        }

        // 2. Lock controls and teleport down to the prologue box
        CharacterController cc = playerRoot != null ? playerRoot.GetComponentInChildren<CharacterController>() : null;
        if (cc != null) cc.enabled = false;
        if (playerMovementScript != null) playerMovementScript.enabled = false;

        if (playerRoot != null)
        {
            playerRoot.position = new Vector3(0, -499.9f, 0);
            playerRoot.rotation = Quaternion.Euler(0, 0, 0);
        }

        if (wakeUpSystem != null) wakeUpSystem.SetActive(false);
        if (blackoutScreen != null)
        {
            blackoutScreen.raycastTarget = false;
            blackoutScreen.color = Color.black;
        }

        StartCoroutine(PrologueRoutine(cc));
    }

    private IEnumerator PrologueRoutine(CharacterController cc)
    {
        // Fade in
        yield return new WaitForSeconds(initialBlackoutDuration);
        float elapsed = 0f;
        while (elapsed < fadeInDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeInDuration);
            if (blackoutScreen != null) blackoutScreen.color = Color.Lerp(Color.black, Color.clear, t);
            yield return null;
        }
        
        yield return new WaitForSeconds(stareDuration);

        // Walk
        Vector3 startPos = playerRoot != null ? playerRoot.position : Vector3.zero;
        Vector3 targetPos = new Vector3(startPos.x, startPos.y, blueTapeCenter != null ? blueTapeCenter.position.z - 0.2f : startPos.z);
        elapsed = 0f;
        while (elapsed < walkDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / walkDuration);
            float smoothT = t * t * (3f - 2f * t);
            if (playerRoot != null) playerRoot.position = Vector3.Lerp(startPos, targetPos, smoothT);

            if (cameraRoot != null)
            {
                float bobOffset = Mathf.Sin(elapsed * Mathf.PI * bobFrequency) * bobAmplitude;
                float swayOffset = Mathf.Cos(elapsed * Mathf.PI * bobFrequency * 0.5f) * (bobAmplitude * 0.5f);
                cameraRoot.localPosition = initialCameraLocalPos + new Vector3(swayOffset, bobOffset, 0);
            }
            yield return null;
        }

        // Noclip & Audio
        if (audioSource != null && noClipSound != null) audioSource.PlayOneShot(noClipSound);
        
        // Digital Glitch
        if (blackoutScreen != null)
        {
            elapsed = 0f;
            RectTransform rt = blackoutScreen.rectTransform;
            Vector2 originalPos = rt.anchoredPosition;
            Color cyan = new Color(0f, 1f, 1f, 1f), magenta = new Color(1f, 0f, 1f, 1f), red = new Color(1f, 0f, 0f, 1f);

            while (elapsed < glitchDuration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / glitchDuration;
                float roll = Random.value;
                if (roll > 0.85f) blackoutScreen.color = Random.Range(0, 3) == 0 ? cyan : (Random.Range(0, 2) == 0 ? magenta : red);
                else if (roll > 0.4f) { float d = Random.Range(0f, 0.2f); blackoutScreen.color = new Color(d, d, d, 1f); }
                else blackoutScreen.color = Color.black;

                rt.anchoredPosition = originalPos + Random.insideUnitCircle * Mathf.Lerp(glitchShakeIntensity, 0f, progress);
                yield return null;
            }
            rt.anchoredPosition = originalPos;
            blackoutScreen.color = Color.black;
        }

        yield return new WaitForSeconds(postNoclipVoidDuration);

        // ✅ TELEPORT BACK TO MAZE EXACTLY WHERE YOU STARTED
        if (playerRoot != null)
        {
            playerRoot.position = savedMazePosition;
            playerRoot.rotation = savedMazeRotation;
        }
        if (cameraRoot != null) cameraRoot.localPosition = initialCameraLocalPos;

        // Re-enable controls
        if (cc != null) cc.enabled = true;
        if (playerMovementScript != null) playerMovementScript.enabled = true;

        // Hand off to the floor waking sequence
        if (wakeUpSystem != null) wakeUpSystem.SetActive(true);
        if (prologueRoom != null) Destroy(prologueRoom);
        Destroy(gameObject);
    }
}