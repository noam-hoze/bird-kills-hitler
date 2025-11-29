using UnityEngine;

public class ViewBasedDisabler : MonoBehaviour
{
    [Header("View Settings")]
    [Tooltip("Extra padding around the screen edges before disabling the object")]
    public float screenEdgePadding = 0.1f;
    
    [Tooltip("How long the object should stay out of view before being disabled")]
    public float disableDelay = 0.5f;
    
    [Tooltip("Whether to check if object is behind obstacles")]
    public bool checkOcclusion = true;

    [Header("Component Handling")]
    [Tooltip("Whether to disable all components before disabling the GameObject")]
    public bool disableComponentsFirst = true;
    
    [Header("Debug")]
    public bool showDebugLogs = false;

    private Camera mainCamera;
    private float outOfViewTime = 0f;
    private bool wasInView = true;
    private bool hasBeenDisabled = false;  // Track if object has been permanently disabled
    private Renderer[] objectRenderers;
    private Plane[] cameraFrustumPlanes;

    private void Start()
    {
        mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("ViewBasedDisabler: No main camera found!");
            enabled = false;
            return;
        }

        // Get all renderers in this object and its children
        objectRenderers = GetComponentsInChildren<Renderer>();
        if (objectRenderers.Length == 0)
        {
            Debug.LogWarning("ViewBasedDisabler: No renderers found in object or children!");
        }

        // Initialize frustum planes
        cameraFrustumPlanes = new Plane[6];
    }

    private void Update()
    {
        // If already permanently disabled, don't process anything
        if (hasBeenDisabled) return;
        if (!mainCamera) return;

        bool isCurrentlyInView = IsInView();

        if (!isCurrentlyInView && wasInView)
        {
            // Object just went out of view
            outOfViewTime = Time.time;
            if (showDebugLogs) Debug.Log($"{gameObject.name} went out of view");
        }
        else if (!isCurrentlyInView && Time.time - outOfViewTime >= disableDelay)
        {
            // Object has been out of view long enough - disable permanently
            if (gameObject.activeSelf)
            {
                DisableObject();
            }
        }

        wasInView = isCurrentlyInView;
    }

    private void DisableObject()
    {
        if (showDebugLogs) Debug.Log($"{gameObject.name} permanently disabled");

        if (disableComponentsFirst)
        {
            // Disable all components on this object only
            DisableAllComponents();
        }

        hasBeenDisabled = true;
        enabled = false; // Disable this component
        gameObject.SetActive(false); // Finally disable the GameObject
    }

    private void DisableAllComponents()
    {
        // Disable all components except Transform on this object only
        Component[] components = GetComponents<Component>();
        foreach (Component component in components)
        {
            if (component is Transform) continue;
            
            if (component is Behaviour behaviour)
            {
                if (showDebugLogs) Debug.Log($"Disabling component: {component.GetType().Name} on {gameObject.name}");
                behaviour.enabled = false;
            }
        }
    }

    private bool IsInView()
    {
        // Early out if no renderers
        if (objectRenderers.Length == 0) return false;

        // Update camera frustum planes
        GeometryUtility.CalculateFrustumPlanes(mainCamera, cameraFrustumPlanes);

        // Check each renderer's bounds against the camera frustum
        foreach (Renderer renderer in objectRenderers)
        {
            if (!renderer.enabled) continue;

            Bounds bounds = renderer.bounds;
            
            // Add padding to bounds
            bounds.Expand(screenEdgePadding);

            // Check if bounds are in camera frustum
            if (GeometryUtility.TestPlanesAABB(cameraFrustumPlanes, bounds))
            {
                // If we don't need to check occlusion, object is in view
                if (!checkOcclusion) return true;

                // Check if object is behind obstacles
                Vector3 directionToCamera = mainCamera.transform.position - bounds.center;
                float distanceToCamera = directionToCamera.magnitude;
                Ray ray = new Ray(bounds.center, directionToCamera.normalized);

                if (!Physics.Raycast(ray, distanceToCamera))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void OnEnable()
    {
        // Only reset these if the object hasn't been permanently disabled
        if (!hasBeenDisabled)
        {
            wasInView = true;
            outOfViewTime = 0f;
        }
    }
} 