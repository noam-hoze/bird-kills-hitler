using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;  // Add TMPro namespace
using StarterAssets;  // Add StarterAssets namespace
using UnityEngine.Playables;  // Add Playables namespace

public class ParkerBehavior : MonoBehaviour
{
    // Add God Mode Flag
    [Header("Debug Settings")]
    public bool enableDebugMode = false;
    public static bool godModeEnabled = false;

    private float maxHealth = 100f;
    private float currentHealth;
    private float targetFillAmount = 1f;
    private float smoothSpeed = 5f;  // Animation speed
    private Canvas canvas;
    private RectTransform healthBarRect;
    private Image backgroundImage;
    private Image healthBarFill;
    private CanvasGroup canvasGroup;
    private float fadeSpeed = 2f;
    private bool isFading = false;
    private TextMeshProUGUI nameLabel;  // Add label field
    private Animator anim;  // Reference to the Animator component
    private bool isDead = false;  // Track death state

    // UI Settings
    private Vector2 healthBarSize = new Vector2(200f, 40f);
    private Vector2 padding = new Vector2(150f, 100f);  // Increased vertical padding to 100f
    private Color backgroundColor = new Color(0.8f, 0.2f, 0.2f, 0.8f);
    private Color healthBarColor = new Color(0f, 1f, 0f, 1f);  // Pure green

    // Blood effect
    public ParticleSystem hitParticle;
    
    [Header("Blood Splatter Sound Event")]
    public AK.Wwise.Event bloodSplatterSoundEvent;

    // Death sequence components (mirror Hitler's setup)
    public PlayableDirector deathTimeLineAsset;
    public Transform deathCameraPivot;
    public Transform deathCam1;
    public Transform deathCam2;
    public GameObject endCanvas;
    public TextMeshProUGUI deathText;
    public TextMeshProUGUI deathText2;
    public float deathMenuDelay = 5f;

    // Add method to control canvas visibility
    public void SetHealthBarVisible(bool visible)
    {
        if (canvas != null)
        {
            if (!canvas.gameObject.activeInHierarchy)
            {
                canvas.gameObject.SetActive(true);
            }
            StartCoroutine(FadeHealthBar(visible));
            Debug.Log($"Parker health bar fading {(visible ? "in" : "out")} - Current alpha: {canvasGroup.alpha}");
        }
    }

    IEnumerator FadeHealthBar(bool fadeIn)
    {
        if (isFading) yield break;
        isFading = true;

        float targetAlpha = fadeIn ? 1f : 0f;
        float currentAlpha = canvasGroup.alpha;
        
        Debug.Log($"Starting fade from {currentAlpha} to {targetAlpha}");
        
        while (!Mathf.Approximately(canvasGroup.alpha, targetAlpha))
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, Time.deltaTime * fadeSpeed);
            Debug.Log($"Fading - Current alpha: {canvasGroup.alpha}");
            yield return null;
        }

        if (!fadeIn)
        {
            canvas.gameObject.SetActive(false);
        }
        isFading = false;
    }

    void Awake()
    {
        godModeEnabled = enableDebugMode;
    }

    void Start()
    {
        currentHealth = maxHealth;
        anim = GetComponent<Animator>();  // Get the Animator component
        CreateCanvas();
        CreateHealthBarContainer();
        CreateBackground();
        CreateHealthBarFill();
        UpdateHealthBar();
        
        // Initialize fade state
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvas.gameObject.SetActive(true);
            Debug.Log("Parker health bar initialized with alpha 0");
        }
        
        // Verify all objects are created and active
        Debug.Log($"=== UI HIERARCHY CHECK ===");
        Debug.Log($"Canvas exists: {canvas != null}, Active: {canvas?.gameObject.activeInHierarchy}");
        Debug.Log($"Canvas parent: {canvas?.transform.parent?.name}");
        Debug.Log($"HealthBar exists: {healthBarRect != null}, Active: {healthBarRect?.gameObject.activeInHierarchy}");
        Debug.Log($"Background exists: {backgroundImage != null}, Active: {backgroundImage?.gameObject.activeInHierarchy}");
        Debug.Log($"Health fill exists: {healthBarFill != null}, Active: {healthBarFill?.gameObject.activeInHierarchy}");
        Debug.Log($"Background color: {backgroundImage?.color}");
        Debug.Log($"Health fill color: {healthBarFill?.color}");
        Debug.Log($"Screen size: {Screen.width}x{Screen.height}");
        Debug.Log($"=== END HIERARCHY CHECK ===");
    }

    void CreateCanvas()
    {
        // Create canvas
        GameObject canvasObj = new GameObject("HealthBarCanvas");
        canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        
        // Add CanvasGroup for fading
        canvasGroup = canvasObj.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        
        // Add required canvas components
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent<GraphicRaycaster>();
        
        // Set canvas sorting order to ensure it's visible
        canvas.sortingOrder = 100;
        
        Debug.Log($"Canvas created: {canvas.name}, RenderMode: {canvas.renderMode}, SortingOrder: {canvas.sortingOrder}");
    }

    void CreateHealthBarContainer()
    {
        // Create container
        GameObject healthBarObj = new GameObject("HealthBar");
        healthBarRect = healthBarObj.AddComponent<RectTransform>();
        healthBarObj.transform.SetParent(canvas.transform, false);

        // Position in top-right corner
        healthBarRect.anchorMin = Vector2.one;  // (1,1) = top-right corner
        healthBarRect.anchorMax = Vector2.one;  // (1,1) = top-right corner
        healthBarRect.pivot = Vector2.one;      // Pivot at top-right
        healthBarRect.sizeDelta = healthBarSize;
        // Negative padding to move inward from the corner
        healthBarRect.anchoredPosition = new Vector2(-padding.x, -padding.y);

        Debug.Log($"Health bar container created at position: {healthBarRect.anchoredPosition}, size: {healthBarRect.sizeDelta}");
        Debug.Log($"Anchors - Min: {healthBarRect.anchorMin}, Max: {healthBarRect.anchorMax}, Pivot: {healthBarRect.pivot}");

        // Add name label
        GameObject labelObj = new GameObject("NameLabel");
        RectTransform labelRect = labelObj.AddComponent<RectTransform>();
        nameLabel = labelObj.AddComponent<TextMeshProUGUI>();
        labelObj.transform.SetParent(healthBarRect, false);
        
        // Position below health bar
        labelRect.anchorMin = new Vector2(0, 0);
        labelRect.anchorMax = new Vector2(1, 0);
        labelRect.pivot = new Vector2(0.5f, 1);
        labelRect.anchoredPosition = new Vector2(0, -10);  // Increased space between health bar and label to 10 pixels
        labelRect.sizeDelta = new Vector2(0, 30);  // Height of 30 pixels
        
        // Configure text
        nameLabel.text = "BIRD";
        nameLabel.fontSize = 24;
        nameLabel.fontStyle = FontStyles.Bold;
        nameLabel.alignment = TextAlignmentOptions.Center;
        nameLabel.color = Color.white;
        
        Debug.Log("Added Bird label below health bar");
    }

    void CreateBackground()
    {
        // Create background object
        GameObject bgObj = new GameObject("Background");
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        backgroundImage = bgObj.AddComponent<Image>();
        bgObj.transform.SetParent(healthBarRect, false);

        // Make it fill the container
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        // Set the sprite and color
        backgroundImage.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        backgroundImage.color = backgroundColor;

        Debug.Log($"Background created - Color: {backgroundImage.color}, Active: {bgObj.activeInHierarchy}");
        Debug.Log($"Background rect - Position: {bgRect.position}, Size: {bgRect.rect.size}");
        Debug.Log($"Background sprite assigned: {backgroundImage.sprite != null}");
    }

    void CreateHealthBarFill()
    {
        // Create fill object
        GameObject fillObj = new GameObject("HealthBarFill");
        RectTransform fillRect = fillObj.AddComponent<RectTransform>();
        healthBarFill = fillObj.AddComponent<Image>();
        fillObj.transform.SetParent(healthBarRect, false);

        // Position the fill bar
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.sizeDelta = Vector2.zero;

        // Set the sprite and color
        healthBarFill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        healthBarFill.color = healthBarColor;
        healthBarFill.type = Image.Type.Filled;
        healthBarFill.fillMethod = Image.FillMethod.Horizontal;
        healthBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;  // Fill from left
        healthBarFill.fillAmount = 1;

        Debug.Log($"Health bar fill created - Color: {healthBarFill.color}, Active: {fillObj.activeInHierarchy}, Type: {healthBarFill.type}");
    }

    void OnCollisionEnter(Collision other)
    {
        Debug.Log($"Collision detected with: {other.gameObject.name}, Tag: {other.gameObject.tag}");
        if (other.gameObject.CompareTag("ProjectileHitler"))
        {
            Debug.Log("ProjectileHitler collision confirmed - Calling TakeDamage(20f)");
            TakeDamage(20f);
            Destroy(other.gameObject);
            Debug.Log("Projectile destroyed");
        }
    }

    public void TakeDamage(float amount)
    {
        Debug.Log($"TakeDamage called with amount: {amount}");
        Debug.Log($"Before damage - Current Health: {currentHealth}, Max Health: {maxHealth}");
        
        float previousHealth = currentHealth;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        
        Debug.Log($"After damage calculation - Previous Health: {previousHealth}, New Health: {currentHealth}");
        Debug.Log("Calling UpdateHealthBar()");
        
        UpdateHealthBar();

        hitParticle.Play();
        
        // Play blood splatter sound
        if (bloodSplatterSoundEvent != null)
        {
            bloodSplatterSoundEvent.Post(gameObject);
        }

        // Check for death
        if (currentHealth <= 0)
        {
            if (godModeEnabled)
            {
                Debug.Log("Parker reached 0 health, but Debug Mode is ON - skipping death.");
                return;
            }
            Die();
        }
    }

    void Die()
    {
        isDead = true;  // Set death state
        
        // Disable player control
        FirstPersonController fpsControl = GetComponent<FirstPersonController>();
        if (fpsControl != null)
        {
            fpsControl.enabled = false;
        }

        // Disable attack ability
        AttackScript attackScript = GetComponent<AttackScript>();
        if (attackScript != null)
        {
            attackScript.enabled = false;
        }

        // Stop Hitler's shooting behavior but keep him enabled for music
        HitlerBehavior hitler = FindObjectOfType<HitlerBehavior>();
        if (hitler != null)
        {
            hitler.currentState = HitlerBehavior.HitlerState.Hit; // Change state to stop shooting
            hitler.navM.enabled = false; // Stop movement
            hitler.navM.velocity = Vector3.zero;
        }

        // Store current player position and rotation for the timeline
        Vector3 playerPositionLock = transform.position;
        Quaternion playerRotationLock = transform.rotation;

        // Play death animation
        if (anim != null)
        {
            anim.SetInteger("State", 3);  // 3 is the death state, same as Hitler
        }

        // Setup death camera positions to focus on Parker
        Camera playerCam = Camera.main;
        if (playerCam != null && deathCameraPivot != null && deathCam1 != null && deathCam2 != null)
        {
            // Set the pivot point to Parker's position
            deathCameraPivot.position = transform.position;
            
            // Position first camera slightly behind and above the player's current view
            deathCam1.position = playerCam.transform.position + playerCam.transform.forward * 0.5f + playerCam.transform.up * 0.5f;
            
            // Calculate the direction from cam1 to Parker for cam2 positioning
            Vector3 directionToParker = (transform.position - deathCam1.position).normalized;
            Vector3 flatDirection = new Vector3(directionToParker.x, 0, directionToParker.z).normalized;
            
            // Position second camera to look down at Parker
            Vector3 cam2Position = transform.position + Vector3.up * 3f - flatDirection * 2f;
            deathCam2.position = cam2Position;
            
            // Make both cameras look at Parker
            deathCam1.LookAt(transform);
            deathCam2.LookAt(transform);
        }

        // Start death animation sequence
        if (deathTimeLineAsset != null)
        {
            deathTimeLineAsset.gameObject.SetActive(true);
            deathTimeLineAsset.Play();
            transform.position = playerPositionLock;
            transform.rotation = playerRotationLock;
        }

        // Show death menu after the animation delay
        Invoke("ShowDeathMenu", deathMenuDelay);
    }

    void ShowDeathMenu()
    {
        if (endCanvas != null)
        {
            // Ensure the canvas is set to screen space overlay
            Canvas canvasComponent = endCanvas.GetComponent<Canvas>();
            if (canvasComponent != null)
            {
                canvasComponent.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasComponent.sortingOrder = 100; // Make sure it's on top
            }

            // Set the text for Parker's death
            if (deathText != null)
            {
                deathText.text = "Hitler killed you";
            }
            if (deathText2 != null)
            {
                deathText2.text = "Press 'Esc' to restart";
            }

            endCanvas.SetActive(true);
            StartCoroutine(FadeInDeathText());
        }
    }

    IEnumerator FadeInDeathText()
    {
        float lerp = 0;
        Color col = deathText.color;
        col.a = 0;
        deathText.color = col;
        deathText2.color = col;
        
        while (lerp < 1)
        {
            lerp += Time.deltaTime;
            col.a = lerp;
            deathText.color = col;
            deathText2.color = col;
            yield return null;
        }
    }

    void Update()
    {
        // Smooth health bar animation
        if (healthBarFill != null && healthBarFill.fillAmount != targetFillAmount)
        {
            healthBarFill.fillAmount = Mathf.Lerp(healthBarFill.fillAmount, targetFillAmount, Time.deltaTime * smoothSpeed);
        }

        // Handle restart on death screen
        if (endCanvas != null && endCanvas.activeInHierarchy && Input.GetKeyDown(KeyCode.Escape))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
            );
        }
    }

    void UpdateHealthBar()
    {
        Debug.Log("UpdateHealthBar called");
        if (healthBarFill != null)
        {
            Debug.Log($"HealthBarFill exists - Current Health: {currentHealth}, Max Health: {maxHealth}");
            targetFillAmount = currentHealth / maxHealth;
            
            // Only hide the fill, keep the background visible
            if (currentHealth <= 0)
            {
                healthBarFill.enabled = false;
            }
            
            Debug.Log($"Health bar updated - New target fill amount: {targetFillAmount}");
            Debug.Log($"HealthBarFill properties - Color: {healthBarFill.color}, Active: {healthBarFill.gameObject.activeInHierarchy}, Type: {healthBarFill.type}");
        }
        else
        {
            Debug.LogError("HealthBarFill is null in UpdateHealthBar!");
        }
    }

    // Required by HitlerBehavior
    public void ActivateHealthUI()
    {
        Debug.Log("ActivateHealthUI called");
        if (healthBarFill != null)
        {
            Debug.Log($"Current HealthBarFill state - Active: {healthBarFill.gameObject.activeInHierarchy}, Fill Amount: {healthBarFill.fillAmount}");
        }
        else
        {
            Debug.LogError("HealthBarFill is null in ActivateHealthUI!");
        }
    }

    // Add public method to check death state
    public bool IsDead()
    {
        return isDead;
    }
}
