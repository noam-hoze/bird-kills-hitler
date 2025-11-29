using UnityEngine;
using UnityEngine.UI; // Required for Slider
using TMPro;        // Required for TextMeshPro
using AK.Wwise;     // Required for Wwise API access

public class WwiseDebugManager : MonoBehaviour
{
    // --- Assign these in the Inspector ---
    [Header("RTPC UI Elements")]
    [SerializeField] private TMP_Text txt_RainValue;
    [SerializeField] private Slider sli_RainVolume; // Optional slider

    // Add reference to the object whose RTPC we want to query
    [Header("Target GameObject")]
    [SerializeField] private GameObject targetWwiseObject; // Assign WwiseGlobal here

    // --- Wwise RTPC Name (MUST match your Wwise Project) ---
    private const string RainRtpcName = "rainVolumeRTPC"; // <<< VERIFY THIS NAME

    // Cached Wwise ID
    private uint rainRtpcId;

    // Wwise GameObject ID for this listener
    private ulong targetWwiseObjectId = AkSoundEngine.AK_INVALID_GAME_OBJECT;

    // Query type flag (reusable)
    private int queryTypeFlags = (int)AkQueryRTPCValue.RTPCValue_GameObject;

    void Start()
    {
        Debug.Log("[WwiseDebugManager] Starting...");

        // Validate and Get Target Object ID
        if (targetWwiseObject == null)
        {
            Debug.LogError("[WwiseDebugManager] Target Wwise Object not assigned in Inspector!", this);
            this.enabled = false;
            return;
        }
        targetWwiseObjectId = AkSoundEngine.GetAkGameObjectID(targetWwiseObject);
        if (targetWwiseObjectId == AkSoundEngine.AK_INVALID_GAME_OBJECT)
        {
            Debug.LogError($"[WwiseDebugManager] Failed to get Wwise ID for Target Object '{targetWwiseObject.name}'! Does it have AkGameObj?", targetWwiseObject);
            this.enabled = false;
            return;
        }
        else
        {
            Debug.Log($"[WwiseDebugManager] Target Wwise ID: {targetWwiseObjectId} for '{targetWwiseObject.name}'");
        }

        // Get RTPC ID
        rainRtpcId = AkSoundEngine.GetIDFromString(RainRtpcName);
        if (rainRtpcId == 0) Debug.LogWarning($"Could not find Wwise ID for RTPC: {RainRtpcName}", this);

        // Directly initialize text
        txt_RainValue.text = "Rain: -%";

        // Setup slider
        if (sli_RainVolume != null)
        {
            sli_RainVolume.minValue = 0;
            sli_RainVolume.maxValue = 100;
        }
    }

    void Update()
    {
        // Skip if Target Object or RTPC ID is invalid
        if (targetWwiseObjectId == AkSoundEngine.AK_INVALID_GAME_OBJECT || rainRtpcId == 0) return;

        float rtpcValue = 0f;
        // Query using the specific Target Object ID
        int queryFlags = (int)AkQueryRTPCValue.RTPCValue_GameObject;
        AKRESULT result = AkSoundEngine.GetRTPCValue(rainRtpcId, targetWwiseObjectId, 0, out rtpcValue, ref queryFlags);

        if (result == AKRESULT.AK_Success)
        {
            // Directly update text and slider
            string newValue = $"Rain: {rtpcValue:F0}%";
            txt_RainValue.text = newValue;
            if (sli_RainVolume != null) sli_RainVolume.value = rtpcValue;
        }
        else
        {
            // Directly update text to error
            if (!txt_RainValue.text.EndsWith(" Error"))
            {
                 txt_RainValue.text += " Error";
            }
            if (sli_RainVolume != null) sli_RainVolume.value = sli_RainVolume.minValue;

            // Log error
            Debug.LogWarning($"[WwiseDebugManager Update] Failed to get RTPC value for {RainRtpcName} (RTPCID={rainRtpcId}, TargetID={targetWwiseObjectId}). Result: {result}", this);
        }
    }

    // --- Helper for standard RTPC UI Update (Only used for rain now) ---
    void UpdateRtpcDisplay(uint rtpcId, string rtpcDebugName, TMP_Text textElement, Slider sliderElement = null, string textFormat = "{0:F1}")
    {
        if (textElement == null && sliderElement == null) return; // Nothing to update
        if (rtpcId == 0) return; // Don't try if ID wasn't found

        float rtpcValue = 0f;
        AKRESULT result;
        int localQueryFlags = queryTypeFlags; // Use class variable as base
        ulong targetId = targetWwiseObjectId;

        // Attempt to get value using listener ID if valid
        if (targetId != AkSoundEngine.AK_INVALID_GAME_OBJECT)
        {
             result = AkSoundEngine.GetRTPCValue(rtpcId, targetId, 0, out rtpcValue, ref localQueryFlags);
        }
        else
        {
             // Fallback to global query if listener ID was invalid
             LogWarningOnce($"[WwiseDebugManager] Listener ID invalid ({targetWwiseObjectId}), attempting Global RTPC query for {rtpcDebugName}.", this.GetInstanceID() + (int)rtpcId);
             localQueryFlags = (int)AkQueryRTPCValue.RTPCValue_Global;
             result = AkSoundEngine.GetRTPCValue(rtpcId, AkSoundEngine.AK_INVALID_GAME_OBJECT, 0, out rtpcValue, ref localQueryFlags);
        }

        if (result == AKRESULT.AK_Success)
        {
            if (textElement != null)
            {
                textElement.text = string.Format(textFormat, rtpcValue);
            }
            if (sliderElement != null)
            {
                sliderElement.value = rtpcValue;
            }
        }
        else
        {
            // Display error state on UI
            if (textElement != null && !textElement.text.EndsWith(" Error")) textElement.text += " Error";
            if (sliderElement != null) sliderElement.value = sliderElement.minValue; // Reset slider on error

            // Only log the error once to avoid spamming the console
            LogWarningOnce($"WwiseDebugManager: Failed to get RTPC value for '{rtpcDebugName}' (ID: {rtpcId}) Scope: {(AkQueryRTPCValue)localQueryFlags}. Result: {result}", this.GetInstanceID() + (int)rtpcId + 1); // Unique key for logging once
        }
    }

    // --- Helper to initialize text fields ---
    private void InitializeText(TMP_Text textElement, string initialValue = "-")
    {
        if (textElement != null)
        {
            textElement.text = initialValue;
        }
    }

    // Helper to log warnings only once
    private static System.Collections.Generic.HashSet<int> loggedWarnings = new System.Collections.Generic.HashSet<int>();
    private void LogWarningOnce(string message, int key)
    {
        if (!loggedWarnings.Contains(key))
        {
            loggedWarnings.Add(key);
            Debug.LogWarning(message, this);
        }
    }
}