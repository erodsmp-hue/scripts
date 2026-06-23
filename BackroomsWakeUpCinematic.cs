using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering; // Required for URP Post-Processing

public class BackroomsWakeUpCinematic : MonoBehaviour
{
    // --- PUBLIC CORE REFERENCES (Kept public so your Editor Script can access them) ---
    [Header("Core References")]
    public Camera mainCamera;
    public Image blackoutImage;
    public AudioSource audioSource;

    // --- ENCAPSULATED SETTINGS (Hidden from other scripts, visible in Inspector) ---
    [Header("Player & Input Control")]
    [Tooltip("Drag all player scripts here (Movement, Interactor, Flashlight, etc.)")]
    [SerializeField] private MonoBehaviour[] playerScriptsToDisable;
    
    [Tooltip("Optional: Disable PlayerInput component (New Input System)")]
    [SerializeField] private MonoBehaviour playerInput; 

    [Tooltip("Optional: Disable CinemachineBrain to prevent camera jitter during cinematic")]
    [SerializeField] private Behaviour cinemachineBrain;

    [Header("Audio & Acoustics")]
    [SerializeField] private AudioClip tinnitusGroanClip;
    [SerializeField] private AudioClip struggleToStandClip;
    [Tooltip("The classic Backrooms fluorescent light buzz")]
    [SerializeField] private AudioClip ambientHumClip; 
    
    [Tooltip("Simulates muffled hearing. Add AudioLowPassFilter component to your AudioSource!")]
    [SerializeField] private AudioLowPassFilter lowPassFilter;
    [SerializeField] private float startCutoffFrequency = 300f;

    [Header("Post-Processing (URP)")]
    [Tooltip("Optional: URP Volume (Global or Local) for blur/vignette effects while waking up")]
    [SerializeField] private Volume postProcessVolume;
    [SerializeField] private float startVolumeWeight = 1f;

    [Header("Cinematic Settings")]
    [SerializeField] private float standUpDuration = 3.5f;

    [Header("Realism Enhancements")]
    [Tooltip("Controls how the eyelids open/close. Edit in Inspector for fluttering effect.")]
    [SerializeField] private AnimationCurve blinkCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    [Tooltip("Narrow FOV simulates groggy tunnel vision")]
    [SerializeField] private float startFOV = 40f; 
    
    [Header("Breathing & Struggle")]
    [SerializeField] private float breathSpeed = 1.5f;
    [SerializeField] private float breathIntensity = 0.02f;
    [SerializeField] private float shakeIntensity = 0.1f;
    [SerializeField] private float shakeSpeed = 5f;
    [SerializeField] private float standUpSwayAmount = 0.15f;
    
    [Header("Head Lurch (Overcorrection when standing)")]
    [Tooltip("How far the head dips forward when finally standing up")]
    [SerializeField] private float lurchAngle = 8f;
    [SerializeField] private float lurchDuration = 0.8f;

    // --- Original State Cache ---
    private Vector3 _originalCamPos;
    private Quaternion _originalCamRot;
    private float _originalFOV;
    private float _originalVolumeWeight;
    private float _originalCutoffFrequency;

    // --- Runtime State ---
    private Coroutine _breathingRoutine;
    private bool _isPlaying;

    private void Start()
    {
        if (_isPlaying) return;
        _isPlaying = true;

        // 1. Resolve References
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("[BackroomsCinematic] No Main Camera found!");
            Destroy(gameObject);
            return;
        }

        if (lowPassFilter == null && audioSource != null)
            lowPassFilter = audioSource.GetComponent<AudioLowPassFilter>();

        // 2. Cache Original States (Crucial for returning to exact original settings)
        _originalCamPos = mainCamera.transform.localPosition;
        _originalCamRot = mainCamera.transform.localRotation;
        _originalFOV = mainCamera.fieldOfView;

        if (postProcessVolume != null)
            _originalVolumeWeight = postProcessVolume.weight;

        if (lowPassFilter != null)
            _originalCutoffFrequency = lowPassFilter.cutoffFrequency;

        // 3. Start Sequence
        StartCoroutine(WakeUpRoutine());
    }

    private IEnumerator WakeUpRoutine()
    {
        // --- 1. LOCK THE PLAYER DOWN ---
        SetPlayerControl(false);

        // --- 2. FORCE TO FLOOR & PITCH BLACK ---
        if (blackoutImage != null)
        {
            blackoutImage.raycastTarget = true; // Block UI clicks while screen is black
            blackoutImage.color = new Color(0, 0, 0, 1);
        }

        mainCamera.fieldOfView = startFOV; 
        
        // Apply initial muffled audio and blurry vision
        if (lowPassFilter != null) lowPassFilter.cutoffFrequency = startCutoffFrequency;
        if (postProcessVolume != null) postProcessVolume.weight = startVolumeWeight;

        // Lying on the side. Pitch is tilted slightly down to look at the wet carpet
        Vector3 floorPos = _originalCamPos + new Vector3(0, -1.5f, 0); 
        Quaternion floorRot = Quaternion.Euler(15, 0, 80); 
        
        mainCamera.transform.localPosition = floorPos;
        mainCamera.transform.localRotation = floorRot;

        _breathingRoutine = StartCoroutine(BreathingEffect(floorPos, floorRot));

        // --- 3. DISORIENTED AUDIO ---
        PlaySound(tinnitusGroanClip);
        yield return new WaitForSeconds(1.5f);

        // --- 4. ORGANIC BLINKING (Fluttering eyelids) ---
        // Muffled audio starts clearing up slightly during blinks, returning to original frequency
        if (lowPassFilter != null) 
            StartCoroutine(TransitionAudioFilter(startCutoffFrequency, _originalCutoffFrequency, 4.0f));

        yield return StartCoroutine(OrganicFade(1f, 0.4f, 0.8f)); 
        yield return new WaitForSeconds(0.2f);
        yield return StartCoroutine(OrganicFade(0.4f, 1f, 0.3f)); 
        yield return new WaitForSeconds(0.5f);
        
        yield return StartCoroutine(OrganicFade(1f, 0.2f, 1.0f)); 
        yield return new WaitForSeconds(0.3f);
        yield return StartCoroutine(OrganicFade(0.2f, 1f, 0.2f)); 
        yield return new WaitForSeconds(0.5f);

        if (_breathingRoutine != null) 
        {
            StopCoroutine(_breathingRoutine);
            _breathingRoutine = null;
        }

        // --- 5. THE STRUGGLE TO STAND ---
        PlaySound(struggleToStandClip);

        // Fade vision back in and widen eyes (FOV)
        if (blackoutImage != null) 
            StartCoroutine(OrganicFade(blackoutImage.color.a, 0f, standUpDuration * 0.8f));
            
        StartCoroutine(TransitionFOV(startFOV, _originalFOV, standUpDuration));
        
        // Fade out post-processing blur back to its ORIGINAL weight
        if (postProcessVolume != null)
            StartCoroutine(TransitionVolumeWeight(startVolumeWeight, _originalVolumeWeight, standUpDuration));

        // Smoothly animate the camera lifting with realistic physics and shake
        float elapsed = 0f;
        float shakeSeed = Random.Range(0f, 100f);

        while (elapsed < standUpDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / standUpDuration);

            Vector3 currentPos = Vector3.Lerp(floorPos, _originalCamPos, t);
            Quaternion currentRot = Quaternion.Slerp(floorRot, _originalCamRot, t);
            
            // Heavy struggle shake (dampens as they stand)
            float shakeMultiplier = Mathf.Lerp(1f, 0f, t); 
            float noiseX = (Mathf.PerlinNoise(elapsed * shakeSpeed, shakeSeed) - 0.5f) * shakeIntensity * shakeMultiplier;
            float noiseY = (Mathf.PerlinNoise(elapsed * shakeSpeed, shakeSeed + 10f) - 0.5f) * shakeIntensity * shakeMultiplier;
            float noiseZ = (Mathf.PerlinNoise(elapsed * shakeSpeed, shakeSeed + 20f) - 0.5f) * (shakeIntensity * 0.5f) * shakeMultiplier;

            // Physical sway (losing balance slightly before catching it)
            float sway = Mathf.Sin(t * Mathf.PI) * standUpSwayAmount; 

            currentPos += currentRot * new Vector3(sway, noiseY, 0);
            
            mainCamera.transform.localPosition = currentPos + new Vector3(noiseX, 0, noiseZ);
            mainCamera.transform.localRotation = currentRot * Quaternion.Euler(noiseY * 10f, noiseX * 10f, noiseZ * 20f);

            yield return null;
        }

        // --- 5.5 THE "HEAD LURCH" ---
        yield return StartCoroutine(HeadLurch());

        // --- 6. RETURN CONTROL TO PLAYER ---
        // Settle camera perfectly to exact original baseline to prevent floating point drift
        mainCamera.transform.localPosition = _originalCamPos;
        mainCamera.transform.localRotation = _originalCamRot;
        mainCamera.fieldOfView = _originalFOV;
        
        if (blackoutImage != null) 
        {
            blackoutImage.color = new Color(0, 0, 0, 0);
            blackoutImage.raycastTarget = false; // Unblock UI clicks
        }
        
        // Reset audio and post-processing to exact original states
        if (lowPassFilter != null) lowPassFilter.cutoffFrequency = _originalCutoffFrequency;
        if (postProcessVolume != null) postProcessVolume.weight = _originalVolumeWeight;

        SetPlayerControl(true);
        
        PlaySound(ambientHumClip);

        Destroy(gameObject);
    }

    // --- HELPER METHODS & COROUTINES ---

    private void SetPlayerControl(bool isEnabled)
    {
        if (playerInput != null) playerInput.enabled = isEnabled;
        if (cinemachineBrain != null) cinemachineBrain.enabled = isEnabled;

        if (playerScriptsToDisable != null)
        {
            foreach (var script in playerScriptsToDisable)
            {
                if (script != null) script.enabled = isEnabled;
            }
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private IEnumerator BreathingEffect(Vector3 basePos, Quaternion baseRot)
    {
        float elapsed = 0f;
        while (true)
        {
            elapsed += Time.deltaTime;
            float breath = Mathf.Sin(elapsed * breathSpeed) * breathIntensity;
            mainCamera.transform.localPosition = basePos + new Vector3(0, breath, 0);
            mainCamera.transform.localRotation = baseRot * Quaternion.Euler(breath * 5f, 0, 0);
            yield return null;
        }
    }

    private IEnumerator HeadLurch()
    {
        float elapsed = 0f;
        Quaternion startRot = mainCamera.transform.localRotation;
        Quaternion lurchDown = startRot * Quaternion.Euler(lurchAngle, 0, 0);
        Quaternion lurchUp = startRot * Quaternion.Euler(-lurchAngle * 0.5f, 0, 0);

        while (elapsed < lurchDuration * 0.5f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (lurchDuration * 0.5f);
            mainCamera.transform.localRotation = Quaternion.Slerp(startRot, lurchDown, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < lurchDuration * 0.5f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (lurchDuration * 0.5f);
            mainCamera.transform.localRotation = Quaternion.Slerp(lurchDown, lurchUp, t);
            yield return null;
        }

        mainCamera.transform.localRotation = _originalCamRot;
    }

    private IEnumerator TransitionFOV(float start, float end, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            mainCamera.fieldOfView = Mathf.Lerp(start, end, t);
            yield return null;
        }
        mainCamera.fieldOfView = end;
    }

    private IEnumerator TransitionVolumeWeight(float start, float end, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            postProcessVolume.weight = Mathf.Lerp(start, end, t);
            yield return null;
        }
        postProcessVolume.weight = end;
    }

    private IEnumerator TransitionAudioFilter(float start, float end, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            lowPassFilter.cutoffFrequency = Mathf.Lerp(start, end, t);
            yield return null;
        }
        lowPassFilter.cutoffFrequency = end;
    }

    private IEnumerator OrganicFade(float startAlpha, float endAlpha, float duration)
    {
        if (blackoutImage == null) yield break;

        float elapsed = 0f;
        Color c = blackoutImage.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float linearT = elapsed / duration;
            float curvedT = blinkCurve.Evaluate(linearT); 
            
            c.a = Mathf.Lerp(startAlpha, endAlpha, curvedT);
            blackoutImage.color = c;
            yield return null;
        }
        c.a = endAlpha;
        blackoutImage.color = c;
    }
}