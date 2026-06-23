using UnityEngine;
using System.Collections;

public class BackroomsFootsteps : MonoBehaviour
{
    [SerializeField] private BackroomsPlayer player;
    [SerializeField] private CharacterController controller;
    
    [Header("Audio Clips")]
    [SerializeField] private AudioClip[] walkSteps; // Renamed from carpetSteps
    [SerializeField] private AudioClip[] sprintSteps; // NEW: Separate category for sprinting
    [SerializeField] private AudioClip[] landingClips;
    
    [Header("Step Intervals")]
    [SerializeField] private float walkStepInterval = 0.52f;
    [SerializeField] private float sprintStepInterval = 0.36f;
    [SerializeField] private float crouchStepInterval = 0.72f;
    
    [Header("Volumes")]
    [SerializeField] private float walkVolume = 0.16f;
    [SerializeField] private float sprintVolume = 0.24f;
    [SerializeField] private float crouchVolume = 0.10f;
    [SerializeField] private float landingVolume = 0.20f;

    [Header("Crossfade Settings")]
    [SerializeField] private float crossfadeDuration = 0.05f; // Fast, seamless blend

    // We use two sources to blend them together seamlessly
    private AudioSource sourceA;
    private AudioSource sourceB;
    private bool toggleSource;

    private float stepTimer;
    private bool wasGrounded;

    private void Awake()
    {
        if (player == null) player = GetComponent<BackroomsPlayer>();
        if (controller == null) controller = GetComponent<CharacterController>();
        
        // Dynamically create the two audio sources so you don't have to do it manually!
        sourceA = gameObject.AddComponent<AudioSource>();
        sourceA.playOnAwake = false;
        sourceA.spatialBlend = 0f; // 2D sound for the player's own footsteps
        
        sourceB = gameObject.AddComponent<AudioSource>();
        sourceB.playOnAwake = false;
        sourceB.spatialBlend = 0f;
    }

    private void Update()
    {
        if (player == null || controller == null) return;

        float interval = player.IsCrouching ? crouchStepInterval : (player.IsSprinting ? sprintStepInterval : walkStepInterval);
        float volume = player.IsCrouching ? crouchVolume : (player.IsSprinting ? sprintVolume : walkVolume);

        if (player.IsMoving && controller.isGrounded)
        {
            stepTimer -= Time.deltaTime * Mathf.Lerp(0.75f, 1.25f, player.MoveAmount01);
            if (stepTimer <= 0f)
            {
                // Decide which list to use based on sprinting state
                AudioClip[] selectedClips = (player.IsSprinting && sprintSteps.Length > 0) ? sprintSteps : walkSteps;
                
                PlayRandom(selectedClips, volume);
                stepTimer = interval;
            }
        }
        else
        {
            stepTimer = Mathf.Min(stepTimer, interval * 0.5f);
        }

        if (!wasGrounded && controller.isGrounded && player.LandingImpact01 > 0.02f)
        {
            AudioClip[] landingArray = landingClips.Length > 0 ? landingClips : walkSteps;
            PlayRandom(landingArray, landingVolume * Mathf.Lerp(0.65f, 1.2f, player.LandingImpact01));
        }

        wasGrounded = controller.isGrounded;
    }

    private void PlayRandom(AudioClip[] clips, float targetVolume)
    {
        if (clips == null || clips.Length == 0) return;
        
        AudioClip clip = clips[Random.Range(0, clips.Length)];
        if (clip != null)
        {
            // Figure out which source is playing and which is silent
            AudioSource activeSource = toggleSource ? sourceA : sourceB;
            AudioSource fadingSource = toggleSource ? sourceB : sourceA;
            
            // Start the crossfade
            StartCoroutine(CrossfadeRoutine(fadingSource, activeSource, clip, targetVolume));
            
            // Swap them for the next footstep
            toggleSource = !toggleSource;
        }
    }

    private IEnumerator CrossfadeRoutine(AudioSource fadeOut, AudioSource fadeIn, AudioClip newClip, float targetVolume)
    {
        fadeIn.clip = newClip;
        fadeIn.volume = 0f;
        fadeIn.Play();

        float timer = 0f;
        float startFadeOutVolume = fadeOut.volume;

        while (timer < crossfadeDuration)
        {
            timer += Time.deltaTime;
            float t = timer / crossfadeDuration;
            
            // Fade out the old sound
            if (fadeOut.isPlaying) 
                fadeOut.volume = Mathf.Lerp(startFadeOutVolume, 0f, t);
            
            // Fade in the new sound
            fadeIn.volume = Mathf.Lerp(0f, targetVolume, t);
            
            yield return null;
        }

        fadeOut.Stop();
        fadeIn.volume = targetVolume; // Ensure it reaches the exact target
    }
}