using UnityEngine;

// Rename the script to RainCeilingVolume
public class RainCeilingVolume : MonoBehaviour
{
    [Header("Wwise RTPC Settings")]
    [SerializeField] private AK.Wwise.RTPC rainVolumeRTPC;
    
    [Header("Volume Settings")]
    [SerializeField] [Range(0f, 100f)] private float lowCeilingValue = 80f;    // More attenuation (lower Y position)
    [SerializeField] [Range(0f, 100f)] private float highCeilingValue = 40f;   // Less attenuation (higher Y position)

    // Track how many ceiling volumes are above the player
    private static int ceilingsAbovePlayer = 0;

    private void Start()
    {
        if (rainVolumeRTPC == null)
        {
            Debug.LogError($"[RainCeilingVolume] Rain Volume RTPC not set on {gameObject.name}!");
        }

        // Just make a really tall box under the ceiling
        BoxCollider boxCollider = GetComponent<BoxCollider>();
        if (boxCollider != null)
        {
            boxCollider.size = new Vector3(1f, 100f, 1f);
            boxCollider.center = new Vector3(0, -50f, 0);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        ceilingsAbovePlayer++;
        UpdateRainVolume();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        ceilingsAbovePlayer--;
        UpdateRainVolume();
    }

    private void UpdateRainVolume()
    {
        if (rainVolumeRTPC != null && ceilingsAbovePlayer > 0)
        {
            // Lower Y = higher RTPC value (more attenuation)
            // Higher Y = lower RTPC value (less attenuation)
            //rainVolumeRTPC.SetGlobalValue(transform.position.y > 10f ? highCeilingValue : lowCeilingValue);
            Debug.LogWarning($"##### ACTIVE RainCeilingVolume on GameObject '{gameObject.name}' is setting RTPC to 0! #####", this);
            rainVolumeRTPC.SetGlobalValue(60f);
        }
        else if (rainVolumeRTPC != null)
        {
            rainVolumeRTPC.SetGlobalValue(100f); // No attenuation when outside
        }
    }
} 