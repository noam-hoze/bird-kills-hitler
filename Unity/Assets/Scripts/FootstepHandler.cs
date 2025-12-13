using UnityEngine;

public class FootstepHandler : MonoBehaviour
{
    [Header("Wwise Settings")]
    public AK.Wwise.Event footstepEvent;
    
    [Header("Surface Detection")]
    [Tooltip("Distance to raycast downward for surface detection")]
    [SerializeField] private float raycastDistance = 1.5f;
    
    [Tooltip("Layers to check for ground surfaces")]
    [SerializeField] private LayerMask groundLayers = -1;
    
    [Tooltip("Wwise switch group name for surface types")]
    [SerializeField] private string switchGroupName = "switch_group_surface";
    
    [Tooltip("Default switch value if no surface detected")]
    [SerializeField] private string defaultSwitchValue = "switch_gravel";

    /// <summary>
    /// Called via Animation Event
    /// </summary>
    public void PlayFootstep()
    {
        // Detect surface type and set Wwise switch
        DetectSurfaceAndSetSwitch();
        
        if (footstepEvent != null && footstepEvent.IsValid())
        {
            footstepEvent.Post(gameObject);
        }
    }
    
    private void DetectSurfaceAndSetSwitch()
    {
        RaycastHit hit;
        Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;
        
        if (Physics.Raycast(rayOrigin, Vector3.down, out hit, raycastDistance, groundLayers))
        {
            // Try to get a SurfaceType component first (most explicit)
            SurfaceType surfaceType = hit.collider.GetComponent<SurfaceType>();
            if (surfaceType != null)
            {
                SetWwiseSwitch(surfaceType.wwiseSurfaceSwitch);
                return;
            }
            
            // Fallback to tag-based detection
            string surfaceSwitch = TagToWwiseSwitch(hit.collider.tag);
            SetWwiseSwitch(surfaceSwitch);
        }
        else
        {
            // No ground detected, use default
            SetWwiseSwitch(defaultSwitchValue);
        }
    }
    
    private string TagToWwiseSwitch(string tag)
    {
        // Map Unity tags to Wwise switch values
        switch (tag.ToLower())
        {
            case "gravel":
                return "switch_gravel";
            case "concrete":
                return "switch_concrete";
            case "wood":
                return "switch_wood";
            case "metal":
                return "switch_metal";
            case "grass":
                return "switch_grass";
            default:
                return defaultSwitchValue;
        }
    }
    
    private void SetWwiseSwitch(string switchValue)
    {
        AkSoundEngine.SetSwitch(switchGroupName, switchValue, gameObject);
    }
    
    // Optional: Helper for string-based calls if needed by legacy animation events
    public void PlayFootstepString(string eventName)
    {
        DetectSurfaceAndSetSwitch();
        AkSoundEngine.PostEvent(eventName, gameObject);
    }
    
    // Debug visualization
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 rayOrigin = transform.position + Vector3.up * 0.1f;
        Gizmos.DrawLine(rayOrigin, rayOrigin + Vector3.down * raycastDistance);
    }
}

