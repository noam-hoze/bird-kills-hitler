using UnityEngine;
using AK.Wwise;

public class CombatMusicController : MonoBehaviour
{
    private const int TOTAL_SUBTRACKS = 76;
    private int selectedTrackIndex = -1;
    private bool shouldSwitchTrack = false;
    private int previousTrackIndex = -1;

    // Static reference to the current instance
    private static CombatMusicController Instance;
    private HitlerBehavior hitlerBehavior;
    private uint phrasesPlayingID = 0; // Track the playing ID of the SFX phrases
    
    [Header("3D Spatialization")]
    [Tooltip("The projectile GameObject to emit phrases from")]
    public GameObject projectileObject;
    
    private GameObject currentProjectile; // Current projectile for position tracking (updated via UpdatePhraseProjectile)

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        for (int i = 0; i < TOTAL_SUBTRACKS; i++)
        {
            AkSoundEngine.SetRTPCValue($"Bus_{i+1}_Volume", 0f);
        }

        Debug.Log("Registering game object for callbacks");
        AKRESULT result = AkSoundEngine.RegisterGameObj(gameObject);
        Debug.Log($"Registration result: {result}");

        hitlerBehavior = FindObjectOfType<HitlerBehavior>();
    }

    /// <summary>
    /// Callback function registered with Wwise for music synchronization events.
    /// Primarily handles AK_MusicSyncUserCue events to switch music tracks based on the cue name,
    /// but only when the shouldSwitchTrack flag is true (indicating user input).
    /// </summary>
    /// <param name="in_cookie">User-defined cookie passed during registration (not used here).</param>
    /// <param name="in_type">The type of callback event.</param>
    /// <param name="in_info">Callback-specific information (cast to AkMusicSyncCallbackInfo).</param>
    public static void OnMusicCallback(object in_cookie, AkCallbackType in_type, object in_info)
    {
        AkMusicSyncCallbackInfo musicInfo = (AkMusicSyncCallbackInfo)in_info;
        Debug.Log($"Music callback received - Type: {in_type}, MusicSyncType: {musicInfo.musicSyncType}, CustomCue: {musicInfo.userCueName}, Position: {musicInfo.playingID}, ShouldSwitch: {Instance.shouldSwitchTrack}, CurrentTrack: {Instance.selectedTrackIndex}");

        // Handle "startLoop" cue - reset track switch flag for new loop
        if (musicInfo.musicSyncType == AkCallbackType.AK_MusicSyncUserCue && musicInfo.userCueName == "startLoop")
        {
            Debug.Log("[LOOP] startLoop cue received - resetting shouldSwitchTrack");
            Instance.shouldSwitchTrack = false;
            return;
        }

        // Handle "playPhrases" cue - trigger SFX BlendContainer
        if (musicInfo.musicSyncType == AkCallbackType.AK_MusicSyncUserCue && musicInfo.userCueName == "playPhrases")
        {
            Debug.Log("[PHRASES] playPhrases cue received - starting SFX phrases");
            
            // Post event on this controller - we'll update position to track projectiles
            Instance.phrasesPlayingID = AkSoundEngine.PostEvent("Play_SFX_Parker_Phrases", Instance.gameObject);
            Debug.Log($"[PHRASES] SFX phrases started with playing ID: {Instance.phrasesPlayingID}");
            
            return;
        }

        // Only switch track if this is a User Cue callback and the switch flag is enabled (set by left mouse click).
        if (musicInfo.musicSyncType == AkCallbackType.AK_MusicSyncUserCue && Instance.shouldSwitchTrack)
        {
            // Try parse the cue number
            if (int.TryParse(musicInfo.userCueName, out int cueNumber))
            {
                // Ensure cue number is within valid range
                if (cueNumber >= 0 && cueNumber < TOTAL_SUBTRACKS)
                {
                    Instance.selectedTrackIndex = cueNumber;
                    Debug.Log($"[SWITCH] Switching to track {Instance.selectedTrackIndex}");
                    Instance.MakePhraseHearable();
                    Instance.shouldSwitchTrack = false;
                }
            }
        }
    }

    /// <summary>
    /// Updates the projectile that the phrase sounds should track.
    /// Call this from the projectile spawn code when a new projectile is created.
    /// </summary>
    public void UpdatePhraseProjectile(GameObject projectile)
    {
        currentProjectile = projectile;
        Debug.Log($"[PHRASES] Updated phrase projectile to: {(projectile != null ? projectile.name : "null")}");
    }

    private void Update()
    {
        // Only update phrase position if we have an active projectile
        // When projectile is destroyed, sound stays at last position and attenuates naturally
        if (phrasesPlayingID != 0 && currentProjectile != null)
        {
            Transform projectileTransform = currentProjectile.transform;
            Vector3 pos = projectileTransform.position;
            Vector3 forward = projectileTransform.forward;
            Vector3 up = projectileTransform.up;
            
            AkSoundEngine.SetObjectPosition(
                gameObject,
                pos.x, pos.y, pos.z,
                forward.x, forward.y, forward.z,
                up.x, up.y, up.z
            );
        }
        
        // We only want to switch tracks if the intro has completed and we haven't already switched tracks
        if (Input.GetMouseButtonDown(0) && HitlerBehavior.HasCompletedIntro && !shouldSwitchTrack)
        {
            Debug.Log($"[CLICK] Mouse click detected:" +
                $"\n - Current Track: {selectedTrackIndex + 1}" +
                $"\n - Was Should Switch: {shouldSwitchTrack}" +
                $"\n - Setting Should Switch to true");
            shouldSwitchTrack = true;
        }
    }

    private void MakePhraseHearable()
    {
        // Add bounds checking
        if (selectedTrackIndex < 0 || selectedTrackIndex >= TOTAL_SUBTRACKS)
        {
            Debug.LogWarning($"[VOLUME] Track index {selectedTrackIndex} out of bounds (max: {TOTAL_SUBTRACKS-1})");
            selectedTrackIndex = 0; // Reset to first track if out of bounds
        }

        // First mute all tracks except the selected one
        for (int i = 0; i < TOTAL_SUBTRACKS; i++)
        {
            if (i != selectedTrackIndex)
            {
                Debug.Log($"[VOLUME] Setting track {i} to 0");
                AkSoundEngine.SetRTPCValue($"Bus_{i+1}_Volume", 0f);
            }
        }

        // Then set the selected track's volume
        int busNumber = selectedTrackIndex + 1; // Adjust for 1-based bus naming
        Debug.Log($"[VOLUME] Setting volume for track {selectedTrackIndex} (Bus_{busNumber})");
        AKRESULT result = AkSoundEngine.SetRTPCValue($"Bus_{busNumber}_Volume", 100f);
        Debug.Log($"[VOLUME] Volume set to 100 for Bus_{busNumber}_Volume, Result: {result}");
    }

    private void OnDestroy()
    {
        AkSoundEngine.UnregisterGameObj(gameObject);
    }
}