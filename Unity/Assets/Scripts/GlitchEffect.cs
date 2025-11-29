using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using AK.Wwise;

public class GlitchEffect : MonoBehaviour
{
    [Header("Glitch Effect Settings")]
    public float glitchDuration = 0.2f; // Total duration of glitch effect
    public int glitchCount = 3; // Number of glitch flashes
    public float glitchOffset = 0.02f; // How far the object moves during glitch
    public float glitchAlphaMin = 0.3f; // Minimum alpha during glitch
    public float baseAlpha = 0.8f; // Base alpha value

    [Header("Sound")]
    public AK.Wwise.Event glitchSound; // Sound to play during glitch

    private Material objectMaterial;
    private Image imageComponent;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Vector3 originalScale;
    private bool isGlitching = false;
    private bool isSoundReady = false;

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
        if (!isSoundReady && glitchSound != null)
        {
            isSoundReady = glitchSound.IsValid();
        }
    }

    private void OnEnable()
    {
        // Start the effect when the object becomes active
        StartGlitchEffect();
    }

    public void StartGlitchEffect()
    {
        if (!isGlitching)
        {
            // Store original transform values
            originalPosition = transform.position;
            originalRotation = transform.rotation;
            originalScale = transform.localScale;
            
            StartCoroutine(GlitchEffectCoroutine());
        }
    }

    private void SetAlpha(float alpha)
    {
        if (objectMaterial != null)
        {
            Color color = objectMaterial.color;
            color.a = alpha;
            objectMaterial.color = color;
        }
        else if (imageComponent != null)
        {
            Color color = imageComponent.color;
            color.a = alpha;
            imageComponent.color = color;
        }
    }

    private IEnumerator GlitchEffectCoroutine()
    {
        isGlitching = true;
        float timePerGlitch = glitchDuration / glitchCount;
        
        for (int i = 0; i < glitchCount; i++)
        {
            // Play glitch sound at the start of each glitch
            if (glitchSound != null && isSoundReady)
            {
                glitchSound.Post(gameObject);
            }

            // Random offset position and rotation
            Vector3 randomOffset = Random.insideUnitSphere * glitchOffset;
            transform.position = originalPosition + randomOffset;
            transform.rotation = originalRotation * Quaternion.Euler(Random.Range(-5f, 5f), Random.Range(-5f, 5f), Random.Range(-5f, 5f));
            
            // Multiple rapid transparency changes per glitch
            float glitchStartTime = Time.time;
            float glitchEndTime = glitchStartTime + timePerGlitch;
            
            while (Time.time < glitchEndTime)
            {
                // Create rapid fluctuations in transparency
                float rapidFlicker = Mathf.Sin(Time.time * 100f) * 0.3f;
                float randomFlicker = Random.Range(-0.2f, 0.2f);
                float alpha = Mathf.Clamp01(baseAlpha + rapidFlicker + randomFlicker);
                SetAlpha(alpha);
                
                yield return null;
            }
            
            // Return to original position with normal transparency
            transform.position = originalPosition;
            transform.rotation = originalRotation;
            SetAlpha(baseAlpha);
            
            yield return new WaitForSeconds(timePerGlitch * 0.2f);
        }
        
        // Ensure we end at the original state
        transform.position = originalPosition;
        transform.rotation = originalRotation;
        transform.localScale = originalScale;
        SetAlpha(baseAlpha);

        isGlitching = false;
    }
} 