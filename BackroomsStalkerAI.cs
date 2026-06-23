using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class BackroomsStalkerAI : MonoBehaviour
{
    private enum AIState
    {
        Roaming,
        Reacting,
        Chasing,
        Searching,
        LookingAround,
        Killing
    }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform eyes;
    [SerializeField] private MonoBehaviour[] playerScriptsToDisable;

    [Header("Movement")]
    public float walkSpeed = 0.4f;
    public float sprintSpeed = 2.5f;
    public float acceleration = 15f;
    public float stoppingDistance = 0.15f;

    [Header("Roaming")]
    public float roamRadius = 15f;
    public float roamPointSearchRadius = 3f;
    public int roamPointAttempts = 30;
    public float preStepDelay = 2.15f;
    public float idleChance = 0.3f;
    public Vector2 idleTimeRange = new Vector2(1.5f, 3f);

    [Header("Chase / Search")]
    public float reactionTime = 0.8f;
    public float losePlayerTime = 8f;
    public float killDistance = 1.8f;
    public float chaseRepathInterval = 0.15f;
    public float lostSightGraceTime = 0.35f;

    [Header("Vision")]
    public float sightDistance = 20f;
    public float fieldOfViewAngle = 110f;
    public float eyeHeight = 2.8f;
    public float playerEyeHeight = 1.5f;

    [Tooltip("Should only include walls/obstacles, not the Player layer.")]
    public LayerMask obstacleMask;

    [Header("Audio")]
    public AudioSource monsterAudio;
    public AudioClip spottedScreamClip;
    public AudioClip killJumpscareClip;

    [Header("UI")]
    public Image deathBlackoutScreen;

    private NavMeshAgent agent;
    private Animator animator;

    private AIState state;
    private Coroutine stateRoutine;

    private Vector3 lastKnownPlayerPosition;
    private float lastSawPlayerTime;
    private float nextChaseRepathTime;

    private bool isPreStepping;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
        }

        if (monsterAudio == null)
            monsterAudio = gameObject.AddComponent<AudioSource>();

        monsterAudio.spatialBlend = 1f;
        monsterAudio.maxDistance = 30f;
        monsterAudio.rolloffMode = AudioRolloffMode.Linear;

        agent.acceleration = acceleration;
        agent.autoBraking = true;
        agent.stoppingDistance = stoppingDistance;
        agent.speed = walkSpeed;
    }

    private void Start()
    {
        if (player == null)
        {
            Debug.LogWarning($"{name}: No player found. Assign a player Transform or tag the player as 'Player'.");
            enabled = false;
            return;
        }

        lastKnownPlayerPosition = player.position;
        lastSawPlayerTime = -999f;

        BeginRoaming();
    }

    private void Update()
    {
        if (state == AIState.Killing || player == null)
            return;

        bool canSeePlayer = CanSeePlayer();

        if (canSeePlayer)
        {
            lastKnownPlayerPosition = player.position;
            lastSawPlayerTime = Time.time;

            if (state != AIState.Chasing && state != AIState.Reacting)
                BeginReaction();
        }

        if (Vector3.Distance(transform.position, player.position) <= killDistance)
        {
            BeginKill();
            return;
        }

        switch (state)
        {
            case AIState.Chasing:
                TickChase(canSeePlayer);
                break;

            case AIState.Searching:
                TickSearch();
                break;
        }

        UpdateAnimations();
    }

    private void TickChase(bool canSeePlayer)
    {
        if (canSeePlayer)
        {
            if (Time.time >= nextChaseRepathTime)
            {
                agent.SetDestination(player.position);
                nextChaseRepathTime = Time.time + chaseRepathInterval;
            }
        }
        else
        {
            float timeSinceSeen = Time.time - lastSawPlayerTime;

            if (timeSinceSeen >= lostSightGraceTime)
                BeginSearch(lastKnownPlayerPosition);
        }
    }

    private void TickSearch()
    {
        float timeSinceSeen = Time.time - lastSawPlayerTime;

        if (timeSinceSeen >= losePlayerTime)
        {
            BeginRoaming();
            return;
        }

        if (HasReachedDestination())
            BeginLookAround();
    }

    private bool CanSeePlayer()
    {
        Vector3 eyePosition = eyes != null
            ? eyes.position
            : transform.position + Vector3.up * eyeHeight;

        Vector3 playerLookPosition = player.position + Vector3.up * playerEyeHeight;
        Vector3 toPlayer = playerLookPosition - eyePosition;

        float distanceToPlayer = toPlayer.magnitude;
        if (distanceToPlayer > sightDistance)
            return false;

        Vector3 directionToPlayer = toPlayer.normalized;
        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);

        if (angleToPlayer > fieldOfViewAngle * 0.5f)
            return false;

        if (Physics.Linecast(
            eyePosition,
            playerLookPosition,
            obstacleMask,
            QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        return true;
    }

    private void BeginReaction()
    {
        StopStateRoutine();

        state = AIState.Reacting;
        isPreStepping = false;

        agent.isStopped = true;
        agent.updateRotation = false;

        stateRoutine = StartCoroutine(ReactionRoutine());
    }

    private IEnumerator ReactionRoutine()
    {
        float elapsed = 0f; 

        while (elapsed < reactionTime)
        {
            if (player == null)
                yield break;

            FacePosition(player.position);

            if (!CanSeePlayer())
            {
                BeginSearch(lastKnownPlayerPosition);
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        BeginChase();
    }

    private void BeginChase()
    {
        StopStateRoutine();

        state = AIState.Chasing;
        isPreStepping = false;

        agent.speed = sprintSpeed;
        agent.isStopped = false;
        agent.updateRotation = true;
        agent.SetDestination(player.position);

        nextChaseRepathTime = Time.time + chaseRepathInterval;

        if (spottedScreamClip != null && monsterAudio != null)
            monsterAudio.PlayOneShot(spottedScreamClip);
    }

    private void BeginSearch(Vector3 searchPosition)
    {
        StopStateRoutine();

        state = AIState.Searching;
        isPreStepping = false;

        agent.speed = sprintSpeed;
        agent.isStopped = false;
        agent.updateRotation = true;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(searchPosition, out hit, 2f, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
        else
            agent.SetDestination(searchPosition);
    }

    private void BeginLookAround() 
    {
        StopStateRoutine();

        state = AIState.LookingAround;
        isPreStepping = false;

        agent.isStopped = true;
        agent.updateRotation = false;

        stateRoutine = StartCoroutine(LookAroundRoutine());
    }

    private IEnumerator LookAroundRoutine()
    {
        Quaternion originalRotation = transform.rotation;
        Quaternion leftRotation = originalRotation * Quaternion.Euler(0f, -55f, 0f);
        Quaternion rightRotation = originalRotation * Quaternion.Euler(0f, 55f, 0f);

        yield return RotateAndCheck(leftRotation, 1f);
        if (state != AIState.LookingAround) yield break;

        yield return new WaitForSeconds(1.2f);
        if (CanSeePlayer())
        {
            BeginReaction();
            yield break;
        }

        yield return RotateAndCheck(rightRotation, 2f);
        if (state != AIState.LookingAround) yield break;

        yield return new WaitForSeconds(1.2f);
        if (CanSeePlayer())
        {
            BeginReaction();
            yield break;
        }

        yield return RotateAndCheck(originalRotation, 1f);
        if (state != AIState.LookingAround) yield break;

        BeginRoaming();
    }

    private IEnumerator RotateAndCheck(Quaternion targetRotation, float duration)
    {
        Quaternion startRotation = transform.rotation;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            if (CanSeePlayer())
            {
                BeginReaction();
                yield break;
            }

            float t = elapsed / duration;
            transform.rotation = Quaternion.Slerp(startRotation, targetRotation, t);

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.rotation = targetRotation;
    }

    private void BeginRoaming()
    {
        StopStateRoutine();

        state = AIState.Roaming;
        isPreStepping = false;

        agent.speed = walkSpeed;
        agent.isStopped = false;
        agent.updateRotation = true;

        stateRoutine = StartCoroutine(RoamRoutine());
    }

    private IEnumerator RoamRoutine()
    {
        while (state == AIState.Roaming)
        {
            Vector3 destination;

            if (!TryGetRandomRoamPoint(out destination))
            {
                agent.isStopped = true;
                yield return new WaitForSeconds(1.5f);
                continue;
            }

            agent.isStopped = true;
            isPreStepping = true;

            yield return new WaitForSeconds(preStepDelay);

            if (state != AIState.Roaming)
                yield break;

            isPreStepping = false;
            agent.isStopped = false;
            agent.SetDestination(destination);

            while (state == AIState.Roaming && !HasReachedDestination())
            {
                if (CanSeePlayer())
                {
                    BeginReaction();
                    yield break;
                }

                yield return null;
            }

            if (state != AIState.Roaming)
                yield break;

            if (Random.value < idleChance)
            {
                agent.isStopped = true;
                yield return new WaitForSeconds(Random.Range(idleTimeRange.x, idleTimeRange.y));
                agent.isStopped = false;
            }

            yield return null;
        }
    }

    private bool TryGetRandomRoamPoint(out Vector3 point)
    {
        for (int i = 0; i < roamPointAttempts; i++)
        {
            Vector2 randomCircle = Random.insideUnitCircle * roamRadius;
            Vector3 randomPoint = transform.position + new Vector3(randomCircle.x, 0f, randomCircle.y);

            NavMeshHit hit;
            if (NavMesh.SamplePosition(randomPoint, out hit, roamPointSearchRadius, NavMesh.AllAreas))
            {
                point = hit.position;
                return true;
            }
        }

        point = transform.position;
        return false;
    }

    private bool HasReachedDestination()
    {
        if (agent.pathPending)
            return false;

        if (agent.remainingDistance > agent.stoppingDistance + 0.2f)
            return false;

        if (agent.hasPath && agent.velocity.sqrMagnitude > 0.01f)
            return false;

        return true;
    }

    private void FacePosition(Vector3 targetPosition)
    {
        Vector3 flatDirection = targetPosition - transform.position;
        flatDirection.y = 0f;

        if (flatDirection.sqrMagnitude <= 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(flatDirection.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 12f);
    }

    private void BeginKill()
    {
        StopStateRoutine();

        state = AIState.Killing;
        isPreStepping = false;

        StartCoroutine(KillRoutine());
    } 

    private IEnumerator KillRoutine()
    {
        agent.isStopped = true;
        agent.ResetPath();

        DisablePlayerControls();
        ForceCameraToLookAtMonster();

        if (killJumpscareClip != null && monsterAudio != null)
            monsterAudio.PlayOneShot(killJumpscareClip);

        if (deathBlackoutScreen != null)
        {
            Color startColor = deathBlackoutScreen.color;
            float elapsed = 0f;

            while (elapsed < 0.5f)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Clamp01(elapsed / 0.5f);
                deathBlackoutScreen.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                yield return null;
            }
        }

        yield return new WaitForSeconds(2f);

        // Scene reloads. The static bool in PrologueManager will automatically skip the intro.
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void DisablePlayerControls()
    {
        if (playerScriptsToDisable != null && playerScriptsToDisable.Length > 0)
        {
            foreach (MonoBehaviour script in playerScriptsToDisable)
            {
                if (script != null)
                    script.enabled = false;
            }
            return;
        }

        // Safe Fallback
        MonoBehaviour fallbackController = player.GetComponent("BackroomsPlayer") as MonoBehaviour;
        if (fallbackController != null)
            fallbackController.enabled = false;
    }

    private void ForceCameraToLookAtMonster()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        Vector3 target = transform.position + Vector3.up * eyeHeight;
        Vector3 direction = target - cam.transform.position;

        if (direction.sqrMagnitude > 0.001f)
            cam.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    private void UpdateAnimations()
    {
        float velocity = agent.velocity.magnitude;

        if (velocity < 0.05f)
            velocity = 0f;

        float targetSpeed = isPreStepping ? walkSpeed : velocity;
        float currentSpeed = animator.GetFloat("Speed");

        animator.SetFloat("Speed", Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * 20f));
    }

    private void StopStateRoutine()
    {
        if (stateRoutine != null)
        {
            StopCoroutine(stateRoutine);
            stateRoutine = null;
        }
    }

    public void InvestigateNoise(Vector3 noisePosition)
    {
        if (state == AIState.Killing || state == AIState.Chasing || state == AIState.Reacting)
            return;

        lastKnownPlayerPosition = noisePosition;
        BeginSearch(noisePosition);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, roamRadius);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, sightDistance);

        Vector3 eyePosition = eyes != null
            ? eyes.position
            : transform.position + Vector3.up * eyeHeight;

        Vector3 leftDirection = Quaternion.Euler(0f, -fieldOfViewAngle * 0.5f, 0f) * transform.forward;
        Vector3 rightDirection = Quaternion.Euler(0f, fieldOfViewAngle * 0.5f, 0f) * transform.forward;

        Gizmos.DrawLine(eyePosition, eyePosition + leftDirection * sightDistance);
        Gizmos.DrawLine(eyePosition, eyePosition + rightDirection * sightDistance);
    }
}