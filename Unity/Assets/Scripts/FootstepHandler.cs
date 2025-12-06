using UnityEngine;

public class FootstepHandler : MonoBehaviour
{
    [Header("Wwise Settings")]
    public AK.Wwise.Event footstepEvent;

    /// <summary>
    /// Called via Animation Event
    /// </summary>
    public void PlayFootstep()
    {
        if (footstepEvent != null && footstepEvent.IsValid())
        {
            footstepEvent.Post(gameObject);
        }
        // Fallback if using string-based event in Animation Event directly (optional, but good for flexibility)
        // But for this specific method, we use the reference.
    }
    
    // Optional: Helper for string-based calls if needed by legacy animation events
    public void PlayFootstepString(string eventName)
    {
        AkSoundEngine.PostEvent(eventName, gameObject);
    }
}

