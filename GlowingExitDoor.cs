using UnityEngine;
using System.Collections;

#if UNITY_EDITOR
using UnityEditor;
#endif

[RequireComponent(typeof(BoxCollider))]
public class GlowingExitDoor : MonoBehaviour
{
    [Header("Visual Settings")]
    [ColorUsage(true, true)] // Allows HDR colors for glowing
    public Color glowColor = Color.white;
    [ColorUsage(true, true)] 
    public Color lockedColor = Color.red; // Added for visual feedback
    [ColorUsage(true, true)] 
    public Color unlockedColor = Color.green; // Added for visual feedback
    
    [Range(1f, 15f)] 
    public float emissionIntensity = 5f;
    
    [Range(1f, 20f)] 
    public float lightIntensity = 8f;
    
    [Range(5f, 30f)] 
    public float lightRange = 15f;

    [Header("Animation")]
    public bool pulseGlow = true;
    public float pulseSpeed = 2f;
    public float pulseMinMultiplier = 0.7f;

    [Header("Door Mechanics")]
    public Vector3 openPositionOffset = new Vector3(0, 4.0f, 0);
    public float openDuration = 4.0f;
    public AudioSource audioSource;
    public AudioClip lockedSound;
    public AudioClip openSound;

    private Material doorMaterial;
    private Light internalLight;
    private float baseEmission;
    private float baseLightIntensity;
    
    private bool isOpen = false;
    private Transform doorPanel;
    private Vector3 closedPosition;

    void Start()
    {
        // Cache references
        MeshRenderer renderer = GetComponentInChildren<MeshRenderer>();
        if (renderer != null) 
        {
            doorMaterial = renderer.material;
            doorPanel = renderer.transform;
            closedPosition = doorPanel.localPosition;
        }
        
        Light[] lights = GetComponentsInChildren<Light>();
        if (lights.Length > 0) internalLight = lights[0];

        ApplyVisualSettings();
    }

    void Update()
    {
        if (pulseGlow && doorMaterial != null && internalLight != null)
        {
            float pulse = Mathf.PingPong(Time.time * pulseSpeed, 1f);
            float multiplier = Mathf.Lerp(pulseMinMultiplier, 1f, pulse);

            doorMaterial.SetColor("_EmissionColor", glowColor * (baseEmission * multiplier));
            internalLight.intensity = baseLightIntensity * multiplier;
        }
    }

    void ApplyVisualSettings()
    {
        baseEmission = emissionIntensity;
        baseLightIntensity = lightIntensity;

        if (doorMaterial != null)
        {
            doorMaterial.EnableKeyword("_EMISSION");
            doorMaterial.SetColor("_EmissionColor", glowColor * emissionIntensity);
            // URP uses _BaseColor, Built-in uses _Color
            if (doorMaterial.HasProperty("_BaseColor")) doorMaterial.SetColor("_BaseColor", Color.white); 
            if (doorMaterial.HasProperty("_Color")) doorMaterial.SetColor("_Color", Color.white);
        }

        if (internalLight != null)
        {
            internalLight.color = glowColor;
            internalLight.intensity = lightIntensity;
            internalLight.range = lightRange;
        }
    }

    void OnValidate()
    {
        if (Application.isPlaying) return;
        ApplyVisualSettings();
    }

    // --- INTEGRATED INTERACTION LOGIC ---
    public void OnInteract()
    {
        if (isOpen) return;

        // Ask the GameManager if we have power
        if (BackroomsObjectiveManager.Instance != null && BackroomsObjectiveManager.Instance.IsPowerRestored())
        {
            StartCoroutine(OpenDoorRoutine());
        }
        else
        {
            StartCoroutine(LockedFeedbackRoutine());
        }
    }

    private IEnumerator LockedFeedbackRoutine()
    {
        if (audioSource != null && lockedSound != null) audioSource.PlayOneShot(lockedSound);
        
        // Temporarily flash locked color
        Color originalGlow = glowColor;
        glowColor = lockedColor;
        yield return new WaitForSeconds(0.6f);
        glowColor = originalGlow;
    }

    private IEnumerator OpenDoorRoutine()
    {
        isOpen = true;
        pulseGlow = false; // Stop the pulse
        glowColor = unlockedColor; // Turn the door to the unlocked color
        ApplyVisualSettings(); // Force the color update immediately

        if (audioSource != null && openSound != null) audioSource.PlayOneShot(openSound);

        Vector3 targetPos = closedPosition + openPositionOffset;
        float elapsed = 0f;

        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / openDuration); 
            
            if (doorPanel != null)
                doorPanel.localPosition = Vector3.Lerp(closedPosition, targetPos, t);
            
            yield return null;
        }
        
        Debug.Log("YOU ESCAPED!");
    }

#if UNITY_EDITOR
    // --- EDITOR TOOL: SPAWN DOOR ---
    [MenuItem("Backrooms Tools/Create Glowing Exit Door")]
    public static void CreateGlowingExitDoor()
    {
        GameObject doorRoot = new GameObject("Glowing_Exit_Door");
        
        // 1. Add Collider (Removed isTrigger so the Raycast treats it as a solid object)
        BoxCollider col = doorRoot.AddComponent<BoxCollider>();
        col.isTrigger = false; 
        col.size = new Vector3(2.4f, 3.2f, 0.5f);

        // 2. Create Door Frame (Dark)
        CreateFramePart(doorRoot, "Frame_Left",  new Vector3(-1.1f, 1.5f, 0), new Vector3(0.2f, 3f, 0.2f), new Color(0.1f, 0.1f, 0.1f));
        CreateFramePart(doorRoot, "Frame_Right", new Vector3(1.1f, 1.5f, 0),  new Vector3(0.2f, 3f, 0.2f), new Color(0.1f, 0.1f, 0.1f));
        CreateFramePart(doorRoot, "Frame_Top",   new Vector3(0, 3.1f, 0),     new Vector3(2.4f, 0.2f, 0.2f), new Color(0.1f, 0.1f, 0.1f));

        // 3. Create Glowing Door Panel
        GameObject doorPanel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        doorPanel.name = "Door_Panel";
        doorPanel.transform.SetParent(doorRoot.transform);
        doorPanel.transform.localPosition = new Vector3(0, 1.5f, 0);
        doorPanel.transform.localScale = new Vector3(2f, 3f, 0.1f);
        
        // Remove default collider from the panel
        Object.DestroyImmediate(doorPanel.GetComponent<Collider>());

        // Apply Glowing Material
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Shader standard = Shader.Find("Standard");
        Shader shaderToUse = urpLit != null ? urpLit : standard;

        Material mat = new Material(shaderToUse);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", Color.white * 5f);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
        
        MeshRenderer renderer = doorPanel.GetComponent<MeshRenderer>();
        renderer.material = mat;

        // 4. Add Internal Light (To cast light in the dark)
        GameObject lightObj = new GameObject("Internal_Light");
        lightObj.transform.SetParent(doorRoot.transform);
        lightObj.transform.localPosition = new Vector3(0, 1.5f, -0.2f); // Slightly inside the door
        
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = Color.white;
        light.intensity = 8f;
        light.range = 15f;
        light.shadows = LightShadows.Soft;

        // 5. Add Runtime Component
        doorRoot.AddComponent<GlowingExitDoor>();

        // Register for Undo and select
        Undo.RegisterCreatedObjectUndo(doorRoot, "Create Glowing Exit Door");
        Selection.activeGameObject = doorRoot;
        
        // Focus camera on it
        SceneView.lastActiveSceneView?.FrameSelected();
    }

    private static void CreateFramePart(GameObject parent, string name, Vector3 pos, Vector3 scale, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        part.transform.SetParent(parent.transform);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;
        Object.DestroyImmediate(part.GetComponent<Collider>());

        // Simple dark material for the frame
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        part.GetComponent<MeshRenderer>().material = mat;
    }
#endif
}