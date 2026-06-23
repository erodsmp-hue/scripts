using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class BackroomsSanitySystem : MonoBehaviour
{
    [Header("Core References")]
    public Light playerFlashlight;
    public AudioSource hallucinationSource;
    public Image deathBlackoutScreen;

    [Header("VHS OSD UI (RGB Split)")]
    public TextMeshProUGUI sanityTextMain;
    public TextMeshProUGUI sanityTextRed;
    public TextMeshProUGUI sanityTextBlue;
    public Color healthyColor = new Color(0.9f, 0.9f, 0.9f, 0.8f);
    public Color dangerColor = new Color(0.8f, 0.1f, 0.1f, 0.9f);

    [Header("Sanity Settings")]
    public float maxSanity = 100f;
    public float currentSanity;
    public float drainRatePerSecond = 3.5f;
    public float regenRatePerSecond = 5.0f;

    [Header("Hallucinations & Death")]
    public float hallucinationThreshold = 0.5f;
    public AudioClip[] fakeSounds;
    public AudioClip deathSound; 
    private float hallucinationTimer;

    [Header("Audio - Death & Concussion")]
    [Tooltip("A looping heartbeat sound. Will speed up as sanity drops.")]
    public AudioClip heartbeatClip;
    [Tooltip("A high-pitched ringing/tinnitus sound.")]
    public AudioClip tinnitusClip;
    [Tooltip("The AudioSource playing your continuous Backrooms ambient hum.")]
    public AudioSource ambientSource; 
    [HideInInspector] public AudioSource heartbeatSource;
    [HideInInspector] public AudioSource tinnitusSource;
    private AudioLowPassFilter ambientLowPass;

    [Header("Camera & Flashlight")]
    public BackroomsFlashlight flashlightScript; 
    public float impactShakeIntensity = 0.4f;
    public float impactShakeDuration = 0.5f;

    [Header("URP Post-Processing")]
    public Volume sanityVolume;
    private LensDistortion lensDistortion;
    private ChromaticAberration chromaticAberration;
    private Vignette vignette;
    private ColorAdjustments colorAdjustments;
    private DepthOfField depthOfField; 
    private FilmGrain filmGrain;       

    private bool isDead = false;
    private readonly string baseSanityString = "MNTL_STAT: ";
    private readonly char[] glitchChars = { '#', '@', '%', '&', '?', 'X', '!' };

    private void Start()
    {
        currentSanity = maxSanity;
        SetupPostProcessing();
        hallucinationTimer = Random.Range(4f, 10f);

        if (playerFlashlight == null)
        {
            BackroomsFlashlight bf = FindFirstObjectByType<BackroomsFlashlight>();
            if (bf != null) playerFlashlight = bf.GetComponent<Light>();
        }

        if (flashlightScript == null) 
            flashlightScript = FindFirstObjectByType<BackroomsFlashlight>();

        if (heartbeatClip != null && hallucinationSource != null) 
        {
            heartbeatSource = gameObject.AddComponent<AudioSource>();
            heartbeatSource.clip = heartbeatClip;
            heartbeatSource.loop = true;
            heartbeatSource.volume = 0f;
            heartbeatSource.Play();

            tinnitusSource = gameObject.AddComponent<AudioSource>();
            tinnitusSource.clip = tinnitusClip;
            tinnitusSource.loop = true;
            tinnitusSource.volume = 0f;
            tinnitusSource.Play();
        }

        if (ambientSource != null) 
        {
            ambientLowPass = ambientSource.GetComponent<AudioLowPassFilter>();
            if (ambientLowPass == null) ambientLowPass = ambientSource.gameObject.AddComponent<AudioLowPassFilter>();
            ambientLowPass.enabled = false;
        }
    }

    private void SetupPostProcessing()
    {
        if (sanityVolume != null && sanityVolume.profile != null)
        {
            sanityVolume.profile.TryGet(out lensDistortion);
            sanityVolume.profile.TryGet(out chromaticAberration);
            sanityVolume.profile.TryGet(out vignette);
            sanityVolume.profile.TryGet(out colorAdjustments);
            sanityVolume.profile.TryGet(out depthOfField);
            sanityVolume.profile.TryGet(out filmGrain);
        }
    }

    private void Update()
    {
        if (isDead || playerFlashlight == null) return;

        if (!playerFlashlight.enabled)
            currentSanity -= drainRatePerSecond * Time.deltaTime;
        else
            currentSanity += regenRatePerSecond * Time.deltaTime;

        currentSanity = Mathf.Clamp(currentSanity, 0, maxSanity);
        float sanityPercent = currentSanity / maxSanity;

        if (heartbeatSource != null) 
        {
            if (sanityPercent < 0.25f) 
            {
                float intensity = 1f - (sanityPercent / 0.25f);
                heartbeatSource.volume = Mathf.Lerp(heartbeatSource.volume, 0.8f * intensity, Time.deltaTime * 2f);
                heartbeatSource.pitch = Mathf.Lerp(heartbeatSource.pitch, 1.0f + (0.4f * intensity), Time.deltaTime * 2f);
            } 
            else 
            {
                heartbeatSource.volume = Mathf.Lerp(heartbeatSource.volume, 0f, Time.deltaTime * 2f);
            }
        }

        UpdateVisuals(sanityPercent);
        UpdateUI(sanityPercent);

        if (sanityPercent <= hallucinationThreshold && !playerFlashlight.enabled)
            HandleHallucinations();

        if (currentSanity <= 0)
            StartCoroutine(DeathSequence());
    }

    private void UpdateVisuals(float sanityPercent)
    {
        float distortionSeverity = 1f - sanityPercent;

        if (lensDistortion != null) lensDistortion.intensity.value = Mathf.Lerp(0f, -0.6f, distortionSeverity);
        if (chromaticAberration != null) chromaticAberration.intensity.value = Mathf.Lerp(0f, 1f, distortionSeverity);
        if (vignette != null) vignette.intensity.value = Mathf.Lerp(0.2f, 0.6f, distortionSeverity);
        if (colorAdjustments != null) colorAdjustments.saturation.value = Mathf.Lerp(0f, -60f, distortionSeverity);
    }

    private void UpdateUI(float sanityPercent)
    {
        if (sanityTextMain == null) return;

        int displayValue = Mathf.CeilToInt(sanityPercent * 100f);
        string newText;
        
        if (sanityPercent > 0.3f)
        {
            sanityTextMain.color = healthyColor;
            newText = $"{baseSanityString}{displayValue}%";
        }
        else 
        {
            sanityTextMain.color = dangerColor;
            char[] corruptedString = baseSanityString.ToCharArray();
            int lettersToCorrupt = Mathf.FloorToInt(Mathf.Lerp(5, 1, sanityPercent / 0.3f));

            for (int i = 0; i < lettersToCorrupt; i++)
            {
                int randomIndex = Random.Range(0, corruptedString.Length - 1);
                corruptedString[randomIndex] = glitchChars[Random.Range(0, glitchChars.Length)];
            }
            newText = $"{new string(corruptedString)}{displayValue}%";
        }

        sanityTextMain.text = newText;
        if (sanityTextRed != null) sanityTextRed.text = newText;
        if (sanityTextBlue != null) sanityTextBlue.text = newText;
    }

    private void HandleHallucinations()
    {
        hallucinationTimer -= Time.deltaTime;
        if (hallucinationTimer <= 0f)
        {
            if (fakeSounds.Length > 0 && hallucinationSource != null)
            {
                hallucinationSource.panStereo = Random.value > 0.5f ? -1f : 1f;
                hallucinationSource.pitch = Random.Range(0.8f, 1.2f); 
                hallucinationSource.PlayOneShot(fakeSounds[Random.Range(0, fakeSounds.Length)]);
            }
            hallucinationTimer = Random.Range(3f, 8f);
        }
    }

    private IEnumerator DeathSequence()
    {
        isDead = true;
        
        // 1. Lock player and explicitly disable common look controllers safely
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) {
            foreach (MonoBehaviour mb in playerObj.GetComponents<MonoBehaviour>()) {
                string compName = mb.GetType().Name.ToLower();
                if (compName.Contains("player") || compName.Contains("look") || compName.Contains("controller") || compName.Contains("backrooms")) {
                    mb.enabled = false;
                }
            }
            CharacterController cc = playerObj.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
        }
        
        if (flashlightScript != null) flashlightScript.enabled = false;
        if (playerFlashlight != null) { 
            StartCoroutine(FlickerAndDie(playerFlashlight));
        }

        // 2. UI Death Text
        string deathText = "NEURAL_LINK: SEVERED";
        if (sanityTextMain != null) { sanityTextMain.text = deathText; sanityTextMain.color = dangerColor; }
        if (sanityTextRed != null) sanityTextRed.text = deathText;
        if (sanityTextBlue != null) sanityTextBlue.text = deathText;

        // 3. Audio: Kill heartbeat, muffle ambient
        if (heartbeatSource != null) heartbeatSource.Stop();
        
        if (ambientLowPass != null) {
            ambientLowPass.enabled = true;
            StartCoroutine(MuffleAmbientAudio());
        }

        // 4. Impact Sound
        if (deathSound != null && hallucinationSource != null) {
            hallucinationSource.panStereo = 0f;
            hallucinationSource.PlayOneShot(deathSound);
        }
        
        // Short delay before tinnitus kicks in to let the skull crunch be heard
        yield return new WaitForSeconds(0.15f); 

        if (tinnitusSource != null) {
            tinnitusSource.volume = 0f;
            tinnitusSource.Play();
            StartCoroutine(FadeAudio(tinnitusSource, 0.8f, 0.5f)); 
        }

        // 5. Cinematic Camera Drop
        Camera cam = Camera.main;
        if (cam != null) {
            Transform camTransform = cam.transform;
            
            // THE FIX: UNPARENT THE CAMERA so player controllers don't override the death pose!
            camTransform.SetParent(null);
            
            Vector3 startPos = camTransform.position;
            Quaternion startRot = camTransform.rotation;
            
            // Drop ~1.4 meters down, roll 75 degrees onto the side, pitch 15 degrees down
            Vector3 targetPos = startPos - new Vector3(0f, 1.4f, 0f); 
            Quaternion targetRot = startRot * Quaternion.Euler(15f, 0f, 75f);

            float dropDuration = 0.35f; 
            float elapsed = 0f;

            while (elapsed < dropDuration) {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dropDuration);
                
                // Dead weight curve: accelerates, hits hard, tiny bounce
                float gravityCurve = Mathf.Pow(t, 2.2f); 
                if (t > 0.85f) {
                    float bounceT = (t - 0.85f) / 0.15f;
                    gravityCurve += Mathf.Sin(bounceT * Mathf.PI) * 0.015f; 
                }

                camTransform.position = Vector3.Lerp(startPos, targetPos, gravityCurve);
                camTransform.rotation = Quaternion.Slerp(startRot, targetRot, gravityCurve);

                if (lensDistortion != null) lensDistortion.intensity.value = Mathf.Lerp(-0.6f, -1f, t);
                if (vignette != null) vignette.intensity.value = Mathf.Lerp(0.6f, 0.85f, t);
                if (chromaticAberration != null) chromaticAberration.intensity.value = Mathf.Lerp(1f, 1.5f, t);

                yield return null;
            }

            // Hard impact
            camTransform.position = targetPos;
            camTransform.rotation = targetRot;

            // 6. IMPACT CAMERA SHAKE
            yield return StartCoroutine(CameraShake(camTransform, impactShakeDuration, impactShakeIntensity, targetRot, targetPos));

            // 7. THE "DYING BREATH" - Neck gives out, head lolls to the floor
            float lollDuration = 2.5f;
            float lollElapsed = 0f;
            Quaternion lollStartRot = targetRot;
            // Roll another 20 degrees, pitch down 40 degrees to stare at the carpet
            Quaternion lollTargetRot = lollStartRot * Quaternion.Euler(40f, 10f, 20f); 
            
            while (lollElapsed < lollDuration) {
                lollElapsed += Time.deltaTime;
                float t = lollElapsed / lollDuration;
                
                // Ease out cubic for a slow, heavy slump
                float slumpCurve = 1f - Mathf.Pow(1f - t, 3f);
                
                camTransform.rotation = Quaternion.Slerp(lollStartRot, lollTargetRot, slumpCurve);

                // Heavy Depth of Field (blurring vision)
                if (depthOfField != null) {
                    depthOfField.focusDistance.value = Mathf.Lerp(10f, 0.05f, slumpCurve);
                } 
                
                // Max out film grain
                if (filmGrain != null) {
                    filmGrain.intensity.value = Mathf.Lerp(0.5f, 1.8f, slumpCurve);
                }

                // Violently glitch the RGB split UI (simulating broken VHS tracking)
                if (sanityTextRed != null) {
                    sanityTextRed.rectTransform.anchoredPosition = new Vector2(Random.Range(-15f, 15f), Random.Range(-5f, 5f));
                    sanityTextRed.rectTransform.localScale = new Vector3(Random.Range(0.9f, 1.2f), Random.Range(0.9f, 1.1f), 1f);
                    sanityTextRed.color = new Color(1f, 0f, 0f, Random.Range(0.3f, 0.9f));
                }
                if (sanityTextBlue != null) {
                    sanityTextBlue.rectTransform.anchoredPosition = new Vector2(Random.Range(-15f, 15f), Random.Range(-5f, 5f));
                    sanityTextBlue.rectTransform.localScale = new Vector3(Random.Range(0.9f, 1.2f), Random.Range(0.9f, 1.1f), 1f);
                    sanityTextBlue.color = new Color(0f, 0.3f, 1f, Random.Range(0.3f, 0.9f));
                }
                if (sanityTextMain != null) {
                    sanityTextMain.color = new Color(dangerColor.r, dangerColor.g, dangerColor.b, Random.Range(0.5f, 1f));
                }

                yield return null;
            }

            // 8. Tunnel Vision Fade Out
            float tunnelDuration = 2.0f;
            float tunnelElapsed = 0f;
            while (tunnelElapsed < tunnelDuration) {
                tunnelElapsed += Time.deltaTime;
                float t = tunnelElapsed / tunnelDuration;

                // Close the vignette into a hard pinhole
                if (vignette != null) {
                    vignette.intensity.value = Mathf.Lerp(0.85f, 1f, t);
                    vignette.smoothness.value = Mathf.Lerp(0.2f, 0.01f, t); 
                }
                
                // Desaturate and darken the world entirely
                if (colorAdjustments != null) {
                    colorAdjustments.postExposure.value = Mathf.Lerp(0f, -4f, t);
                    colorAdjustments.saturation.value = Mathf.Lerp(-60f, -100f, t);
                }
                
                // Fade out tinnitus
                if (tinnitusSource != null) {
                    tinnitusSource.volume = Mathf.Lerp(0.8f, 0f, t);
                }

                // Fade UI to black/transparent
                if (sanityTextMain != null) sanityTextMain.color = new Color(dangerColor.r, dangerColor.g, dangerColor.b, 1f - t);
                if (sanityTextRed != null) sanityTextRed.color = new Color(1f, 0f, 0f, (1f - t) * 0.5f);
                if (sanityTextBlue != null) sanityTextBlue.color = new Color(0f, 0.3f, 1f, (1f - t) * 0.5f);

                yield return null;
            }

            // 9. Final Blackout
            if (deathBlackoutScreen != null) {
                float fadeDuration = 1.5f;
                float fadeElapsed = 0f; 
                while (fadeElapsed < fadeDuration) {
                    fadeElapsed += Time.deltaTime;
                    float alpha = fadeElapsed / fadeDuration;
                    deathBlackoutScreen.color = new Color(0, 0, 0, alpha);
                    yield return null;
                }
            }

            // 10. Hold in black, then restart
            yield return new WaitForSeconds(1.5f);

            // Scene reloads. The static bool in PrologueManager will automatically skip the intro.
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    // --- HELPER COROUTINES ---

    private IEnumerator CameraShake(Transform camTransform, float duration, float magnitude, Quaternion baseRot, Vector3 basePos) {
        float elapsed = 0f;
        
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float percent = elapsed / duration;
            float currentMag = magnitude * (1f - percent); 
            
            Vector3 posOffset = Random.insideUnitSphere * currentMag;
            camTransform.position = basePos + posOffset;
            
            Vector3 rotOffset = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * currentMag * 15f;
            camTransform.rotation = baseRot * Quaternion.Euler(rotOffset);
            
            yield return null;
        }
        
        camTransform.position = basePos;
        camTransform.rotation = baseRot;
    }

    private IEnumerator FlickerAndDie(Light light) {
        float duration = 0.6f;
        float elapsed = 0f;
        float originalIntensity = light.intensity;
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            light.enabled = Random.value > 0.3f; // Rapid flicker
            light.intensity = Random.Range(0.2f, originalIntensity);
            yield return new WaitForSeconds(Random.Range(0.02f, 0.08f));
        }
        light.enabled = false;
    }

    private IEnumerator MuffleAmbientAudio() {
        float duration = 0.5f;
        float elapsed = 0f;
        float startCutoff = 22000f; 
        float endCutoff = 300f; 
        ambientLowPass.cutoffFrequency = startCutoff;
        
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            ambientLowPass.cutoffFrequency = Mathf.Lerp(startCutoff, endCutoff, t);
            yield return null;
        }
        ambientLowPass.cutoffFrequency = endCutoff;
    }

    private IEnumerator FadeAudio(AudioSource source, float targetVolume, float duration) {
        float startVolume = source.volume;
        float elapsed = 0f;
        while (elapsed < duration) {
            elapsed += Time.deltaTime;
            source.volume = Mathf.Lerp(startVolume, targetVolume, elapsed / duration);
            yield return null;
        }
        source.volume = targetVolume;
    }
}