using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HitlerShout : MonoBehaviour
{
    public AK.Wwise.Event shoutPhrase1;
    public AK.Wwise.Event shoutPhrase2;
    public AttackScript attackScript;  // Reference to AttackScript
    public TextMeshProUGUI messageText; // Reference to the text component
    public GameObject frame; // Reference to the frame object
    private typewriterUI typewriterUI; // Reference to the typewriter component
    public float textDistance = 20f; // Distance from camera

    [Header("TV Effect Settings")]
    public float openDuration = 0.3f;
    public float closeDuration = 0.3f;
    public float totalDisplayTime = 3.0f; // Total time the TV stays visible
    public AnimationCurve openCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve closeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AK.Wwise.Event tvOpenSound;
    public AK.Wwise.Event tvCloseSound;

    private Camera mainCamera;
    private int state = 1;
    private uint currentPlayingID;
    private Material frameMaterial;
    private Vector3 originalScale;
    private bool isSoundReady = false;
    private bool isClosing = false;
    private Coroutine closeDelayCoroutine;

    void Awake()
    {
        // Cache the frame material
        if (frame != null)
        {
            frameMaterial = frame.GetComponent<Renderer>()?.material;
            if (frameMaterial == null)
            {
                Debug.LogError("No material found on frame!");
            }
        }
    }
    
    void Start()
    {
        // Get the AttackScript component
        attackScript = FindObjectOfType<AttackScript>();
        mainCamera = Camera.main;
        
        // Check text component on start
        if (messageText != null)
        {
            Debug.Log("Text component found in Start");
            messageText.alpha = 0;  // Hide text by setting alpha to 0
            
            // Get typewriter component from the text object
            typewriterUI = messageText.gameObject.GetComponent<typewriterUI>();
            if (typewriterUI != null)
            {
                typewriterUI.enabled = false;  // Disable typewriter initially
                Debug.Log("Found and disabled typewriter component");
            }
        }
        else
        {
            Debug.LogError("Text component is NULL in Start!");
        }

        // Initialize frame
        if (frame != null)
        {
            frame.SetActive(false);
        }
    }

    void Update()
    {
        if (!isSoundReady && tvOpenSound != null && tvOpenSound.IsValid())
        {
            isSoundReady = true;
        }

        if (Input.GetMouseButtonDown(0) && !HitlerBehavior.hasPlayedCombatSound) 
        {
            // Stop previous sound if it's still playing
            if (currentPlayingID != 0)
            {
                AkSoundEngine.StopPlayingID(currentPlayingID);
                currentPlayingID = 0;
            }

            switch(state) 
            {
                case 1:
                    currentPlayingID = shoutPhrase1.Post(gameObject);
                    break;
                case 2:
                    currentPlayingID = shoutPhrase2.Post(gameObject);
                    break;
                case 3:
                    // Only execute case 3 if we haven't played the intro animation yet
                    DisableAttackScript();
                    ShowFinalMessage();
                    break;
                default:
                    break;
            }
            state++;
        }
    }

    private void DisableAttackScript()
    {
        if (attackScript != null)
        {
            attackScript.enabled = false;
            Debug.Log("Disabled AttackScript");
        }
        else
        {
            Debug.LogWarning("AttackScript not found!");
        }
    }

    private void ShowFinalMessage()
    {
        if (messageText == null || messageText.gameObject == null)
            return;
            
        // Position everything
        PositionTextInFrontOfCamera();

        // Show text instantly
        messageText.alpha = 1f;

        // Store frame transform and activate effects
        if (frame != null)
        {
            originalScale = frame.transform.localScale;
            frame.SetActive(true);
            
            // Start with a tiny point in the center
            frame.transform.localScale = new Vector3(0.01f, 0.01f, originalScale.z);
            StartCoroutine(TVOpenEffectCoroutine());
        }

        // Start typewriter effect
        if (typewriterUI != null)
        {
            typewriterUI.enabled = true;
            typewriterUI.StartTypewriter();
        }
    }

    private void PositionTextInFrontOfCamera()
    {
        Transform textTransform = messageText.transform;
        textTransform.position = mainCamera.transform.position + mainCamera.transform.forward * textDistance;
        textTransform.rotation = mainCamera.transform.rotation;
    }

    private void SetFrameAlpha(float alpha)
    {
        if (frameMaterial != null)
        {
            Color color = frameMaterial.color;
            color.a = alpha;
            frameMaterial.color = color;
        }
    }

    private IEnumerator TVOpenEffectCoroutine()
    {
        float elapsed = 0f;
        Vector3 startScale = new Vector3(0.01f, 0.01f, originalScale.z);
        bool soundPlayed = false;
        
        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / openDuration;
            float curveValue = openCurve.Evaluate(t);
            
            // Play sound after animation starts to be visible
            if (!soundPlayed && curveValue > 0.1f && tvOpenSound != null && tvOpenSound.IsValid())
            {
                tvOpenSound.Post(gameObject);
                soundPlayed = true;
            }
            
            frame.transform.localScale = new Vector3(
                Mathf.Lerp(startScale.x, originalScale.x, curveValue),
                Mathf.Lerp(startScale.y, originalScale.y, curveValue),
                originalScale.z
            );
            
            yield return null;
        }
        
        frame.transform.localScale = originalScale;

        if (totalDisplayTime > 0)
        {
            closeDelayCoroutine = StartCoroutine(CloseAfterDelay());
        }
    }

    private IEnumerator CloseAfterDelay()
    {
        yield return new WaitForSeconds(totalDisplayTime - openDuration - closeDuration);
        StartCoroutine(TVCloseEffectCoroutine());
    }

    private IEnumerator TVCloseEffectCoroutine()
    {
        isClosing = true;

        float elapsed = 0f;
        Vector3 startScale = frame.transform.localScale;
        Vector3 endScale = new Vector3(0.01f, 0.01f, originalScale.z);
        bool soundPlayed = false;
        
        while (elapsed < closeDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / closeDuration;
            float curveValue = closeCurve.Evaluate(t);
            
            // Play sound after animation starts to close
            if (!soundPlayed && curveValue > 0.1f && tvCloseSound != null && tvCloseSound.IsValid())
            {
                tvCloseSound.Post(gameObject);
                soundPlayed = true;
            }
            
            frame.transform.localScale = new Vector3(
                Mathf.Lerp(startScale.x, endScale.x, curveValue),
                Mathf.Lerp(startScale.y, endScale.y, curveValue),
                originalScale.z
            );

            // Fade out text along with the scaling
            if (messageText != null)
            {
                messageText.alpha = 1 - curveValue;
            }
            
            yield return null;
        }
        
        frame.transform.localScale = endScale;
        if (messageText != null)
        {
            messageText.alpha = 0;
            messageText.gameObject.SetActive(false);
        }
        isClosing = false;
        frame.SetActive(false);
    }
}