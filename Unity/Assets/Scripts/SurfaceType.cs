using UnityEngine;

/// <summary>
/// Attach this component to ground objects to explicitly define their surface type for footstep sounds.
/// This takes precedence over tag-based detection.
/// </summary>
public class SurfaceType : MonoBehaviour
{
    [Header("Surface Settings")]
    [Tooltip("The Wwise switch value for this surface type (e.g., 'switch_concrete', 'switch_wood')")]
    public string wwiseSurfaceSwitch = "switch_gravel";
}

