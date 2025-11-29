using UnityEngine;
using System.Collections;

public class ThunderManager : MonoBehaviour
{
    [Header("Lightning Settings")]
    [SerializeField] private Light directionalLight;  // Reference to the main directional light
    public float baseIntensity = 1f;  // Base intensity of the light
    public float flashIntensity = 8f;  // Maximum intensity during flash
    public float flashDuration = 0.2f;  // Duration of the flash
    public int minFlashes = 1;  // Minimum number of flashes per thunder
    public int maxFlashes = 3;  // Maximum number of flashes per thunder
    
    [Header("Thunder Timing")]
    public float minTimeBetweenThunder = 5f;  // Minimum time between thunder events
    public float maxTimeBetweenThunder = 15f;  // Maximum time between thunder events
    public float thunderDelay = 0.5f;  // Delay between lightning and thunder sound
    
    [Header("Wwise Events")]
    public AK.Wwise.Event thunderSound;  // Thunder sound event
    
    private float nextThunderTime;
    private bool isFlashing = false;
    private float originalIntensity;
    
    void Start()
    {
        // Try to find the directional light if not assigned
        if (directionalLight == null)
        {
            // Find any directional light in the scene
            Light[] lights = FindObjectsOfType<Light>();
            foreach (Light light in lights)
            {
                if (light.type == LightType.Directional)
                {
                    directionalLight = light;
                    break;
                }
            }
        }

        if (directionalLight != null)
        {
            originalIntensity = directionalLight.intensity;
            baseIntensity = originalIntensity;
        }
        else
        {
            Debug.LogError("No directional light found in the scene. Thunder effects will not work!");
            enabled = false;
            return;
        }

        // Set initial thunder time
        SetNextThunderTime();
    }
    
    void Update()
    {
        if (Time.time >= nextThunderTime && !isFlashing)
        {
            StartCoroutine(CreateThunderEffect());
        }
    }
    
    void SetNextThunderTime()
    {
        nextThunderTime = Time.time + Random.Range(minTimeBetweenThunder, maxTimeBetweenThunder);
    }
    
    IEnumerator CreateThunderEffect()
    {
        if (directionalLight == null)
        {
            Debug.LogWarning("Directional light reference lost. Stopping thunder effects.");
            yield break;
        }

        isFlashing = true;
        
        // Determine number of flashes for this thunder
        int numFlashes = Random.Range(minFlashes, maxFlashes + 1);
        
        for (int i = 0; i < numFlashes; i++)
        {
            // Flash On
            directionalLight.intensity = flashIntensity;
            
            // Wait for a fraction of the flash duration
            yield return new WaitForSeconds(flashDuration * 0.1f);
            
            // Flash Off
            directionalLight.intensity = baseIntensity;
            
            // If not the last flash, add a small random delay between flashes
            if (i < numFlashes - 1)
            {
                yield return new WaitForSeconds(Random.Range(0.05f, 0.2f));
            }
        }
        
        // Wait for the thunder sound delay
        yield return new WaitForSeconds(thunderDelay);
        
        // Play thunder sound
        if (thunderSound != null)
        {
            thunderSound.Post(gameObject);
        }
        
        isFlashing = false;
        SetNextThunderTime();
    }
    
    // Optional: Public method to manually trigger thunder effect
    public void TriggerThunder()
    {
        if (!isFlashing)
        {
            StartCoroutine(CreateThunderEffect());
        }
    }

    void OnDisable()
    {
        // Ensure light intensity is restored when script is disabled
        if (directionalLight != null)
        {
            directionalLight.intensity = originalIntensity;
        }
    }
} 