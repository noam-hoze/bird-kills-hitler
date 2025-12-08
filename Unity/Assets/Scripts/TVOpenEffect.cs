using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using AK.Wwise;

public class TVOpenEffect : MonoBehaviour
{
    [Header("TV Effect Settings")]
    public float openDuration = 0.3f; // How long it takes to fully open
    public float closeDuration = 0.3f; // How long it takes to fully close
    public float displayDuration = 3.0f; // How long the TV stays open before auto-closing
    public bool autoClose = true; // Whether to automatically close after displayDuration
    public AnimationCurve openCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // Curve for smooth opening
    public AnimationCurve closeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1); // Curve for smooth closing
    public bool deactivateOnClose = false; // Whether to deactivate the object after closing

    [Header("Sound")]
    public AK.Wwise.Event tvOpenSound; // Sound to play during TV open
    public AK.Wwise.Event tvCloseSound; // Sound to play during TV close

    private Material objectMaterial;
    private Image imageComponent;
    private Vector3 originalScale;
    private bool isOpening = false;
    private bool isClosing = false;
    private bool isSoundReady = false;
    private bool isOpen = false;
    private Coroutine closeDelayCoroutine;

    private void Awake()
    {
        // Try to get either Renderer material or Image component
        objectMaterial = GetComponent<Renderer>()?.material;
        if (objectMaterial == null)
        {
            imageComponent = GetComponent<Image>();
        }
    }

    private void Update()
    {
        if (!isSoundReady && tvOpenSound != null && tvCloseSound != null)
        {
            isSoundReady = tvOpenSound.IsValid() && tvCloseSound.IsValid();
        }
    }

    private void OnEnable()
    {
        // Make sure we start with clean state
        isOpening = false;
        isClosing = false;
        isOpen = false;
        closeDelayCoroutine = null;
        
        // Store original scale if not already stored
        if (originalScale == Vector3.zero)
        {
            originalScale = transform.localScale;
        }
        
        // Start the effect when the object becomes active
        OpenTV();
    }

    public void OpenTV()
    {
        // Safety check for original scale
        if (originalScale == Vector3.zero)
        {
            originalScale = transform.localScale;
        }

        if (!isOpening && !isOpen)
        {
            if (isClosing)
            {
                if (closeDelayCoroutine != null)
                {
                    StopCoroutine(closeDelayCoroutine);
                    closeDelayCoroutine = null;
                }
                StopAllCoroutines();
                isClosing = false;
            }
            
            // Start with a tiny point in the center
            transform.localScale = new Vector3(0.01f, 0.01f, originalScale.z);
            StartCoroutine(TVOpenEffectCoroutine());
        }
    }

    private IEnumerator TVOpenEffectCoroutine()
    {
        isOpening = true;
        Debug.Log("TVOpenEffectCoroutine started");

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
                Debug.Log($"Playing OPEN sound: {tvOpenSound.Name}");
                tvOpenSound.Post(gameObject);
                soundPlayed = true;
            }
            
            transform.localScale = new Vector3(
                Mathf.Lerp(startScale.x, originalScale.x, curveValue),
                Mathf.Lerp(startScale.y, originalScale.y, curveValue),
                originalScale.z
            );
            
            yield return null;
        }

        transform.localScale = originalScale;
        isOpening = false;
        isOpen = true;

        if (autoClose && displayDuration > 0)
        {
            closeDelayCoroutine = StartCoroutine(CloseAfterDelay());
        }
    }

    private IEnumerator CloseAfterDelay()
    {
        yield return new WaitForSeconds(displayDuration);
        StartCoroutine(TVCloseEffectCoroutine());
    }

    public void CloseTV()
    {
        if (!isClosing)
        {
            if (closeDelayCoroutine != null)
            {
                StopCoroutine(closeDelayCoroutine);
                closeDelayCoroutine = null;
            }
            
            StopAllCoroutines();
            isOpening = false;
            StartCoroutine(TVCloseEffectCoroutine());
        }
    }

    private IEnumerator TVCloseEffectCoroutine()
    {
        isClosing = true;
        isOpen = false;
        Debug.Log("TVCloseEffectCoroutine started");
        Debug.Log($"tvCloseSound null? {tvCloseSound == null}");
        if (tvCloseSound != null)
        {
            Debug.Log($"tvCloseSound name: {tvCloseSound.Name}, IsValid: {tvCloseSound.IsValid()}");
        }

        float elapsed = 0f;
        Vector3 startScale = transform.localScale;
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
                Debug.Log($"Playing CLOSE sound: {tvCloseSound.Name}");
                tvCloseSound.Post(gameObject);
                soundPlayed = true;
            }
            
            transform.localScale = new Vector3(
                Mathf.Lerp(startScale.x, endScale.x, curveValue),
                Mathf.Lerp(startScale.y, endScale.y, curveValue),
                originalScale.z
            );
            
            yield return null;
        }
        
        transform.localScale = endScale;
        isClosing = false;

        if (deactivateOnClose)
        {
            gameObject.SetActive(false);
        }
    }

    void Start()
    {
        // Register this game object with Wwise
        AKRESULT result = AkSoundEngine.RegisterGameObj(gameObject);
        Debug.Log($"Registration result: {result}");
    }

    private void OnDisable()
    {
        // Don't stop coroutines if we're in the middle of the closing animation
        if (!isClosing)
        {
            if (closeDelayCoroutine != null)
            {
                StopCoroutine(closeDelayCoroutine);
                closeDelayCoroutine = null;
            }
            StopAllCoroutines();
        }
        
        // Unregister from Wwise
        if (gameObject != null)
        {
            AkSoundEngine.UnregisterGameObj(gameObject);
        }
    }

    void OnDestroy()
    {
        if (gameObject != null)
        {
            AkSoundEngine.UnregisterGameObj(gameObject);
        }
    }
} 