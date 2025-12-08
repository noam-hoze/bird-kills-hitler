using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Unity.VisualScripting;
using TMPro;
using AK.Wwise;

public class HitlerBehavior : MonoBehaviour
{
    public enum HitlerState
    {
        Idle,
        Hit,
        Shooting
    }

    public static bool HasCompletedIntro = false;

    public Transform _CMCam2;

    public HitlerState currentState;

    public PlayableDirector timelineAsset, deathTimeLineAsset;

    public ParticleSystem hitParticle;
    public Transform deathCameraPivot, deathCam1, deathCam2;
    public TextMeshProUGUI deathText, deathText2, timelineEndText;
    public float deathMenuDelay = 5f;
    public float textDistance = 20f;
    public float fadeDuration = 1f;
    public float displayDuration = 3f;
    public GameObject endCanvas;

    [Header("Shoot Sound Event")]
    public AK.Wwise.Event shootSoundEvent;

    [Header("Blood Splatter Sound Event")]
    public AK.Wwise.Event bloodSplatterSoundEvent;

    [Header("Eerie Sound Event")]
    public AK.Wwise.Event eerieSoundEvent;

    // Health Bar UI
    private float maxHealth = 100f;
    private float currentHealth;
    private float targetFillAmount = 1f;
    private float smoothSpeed = 5f;
    private Canvas canvas;
    private RectTransform healthBarRect;
    private Image backgroundImage;
    private Image healthBarFill;
    private CanvasGroup canvasGroup;
    private float fadeSpeed = 2f;
    private bool isFading = false;
    private TextMeshProUGUI nameLabel;  // Add label field

    // UI Settings
    private Vector2 healthBarSize = new Vector2(200f, 40f);
    private Vector2 padding = new Vector2(150f, 100f);  // Increased vertical padding to 100f
    private Color backgroundColor = new Color(0.8f, 0.2f, 0.2f, 0.8f);
    private Color healthBarColor = new Color(0f, 1f, 0f, 1f);

    // Shooting behavior
    public GameObject projectilePrefab;
    private float nextShootTime;
    public float minShootInterval = 1f;
    public float maxShootInterval = 5f;
    public float safeDistance = 20f; // Increased safe distance to stay even further away
    public float projectileSpeed = 18f; // Same as Parker's projectile speed
    public float damageAmount = 1f; // Same as the damage Parker does to Hitler

    GameObject player;
    FirstPersonController fpsControl;
    ParkerBehavior parkerBehavior;  // Add reference to ParkerBehavior
    Vector3 playerPositionLock;
    Quaternion playerRotationLock;
    private Coroutine fadeCoroutine;

    Camera playerCam;
    Animator anim;
    public NavMeshAgent navM;

    Vector3 previousPos;

    public static bool hasPlayedCombatSound = false;

    private bool hasStartedFadeIn = false;
    private bool isGameOver = false;  // Track if Parker is dead
    
    // Distance threshold tracking for eerie sound
    private bool hasTriggered80_90 = false;
    private bool hasTriggered70_80 = false;
    private bool hasTriggered60_70 = false;

    // Start is called before the first frame update
    void Start()
    {
        HasCompletedIntro = false;
        currentState = HitlerState.Idle;
        anim = GetComponent<Animator>();
        navM = GetComponent<NavMeshAgent>();
        playerCam = Camera.main;
        currentHealth = maxHealth;

        player = GameObject.FindGameObjectWithTag("Player");
        fpsControl = player.GetComponent<FirstPersonController>();
        parkerBehavior = player.GetComponent<ParkerBehavior>();
        
        anim.SetInteger("State", 0);
        previousPos = transform.position;
        nextShootTime = Time.time + Random.Range(minShootInterval, maxShootInterval);

        CreateCanvas();
        CreateHealthBarContainer();
        CreateBackground();
        CreateHealthBarFill();
        UpdateHealthBar();

        // Initialize fade state
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvas.gameObject.SetActive(true); // Keep canvas active but invisible through alpha
            Debug.Log("Hitler health bar initialized with alpha 0");
        }
    }

    void CreateCanvas()
    {
        GameObject canvasObj = new GameObject("HitlerHealthBarCanvas");
        canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        
        // Add CanvasGroup for fading
        canvasGroup = canvasObj.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent<GraphicRaycaster>();
        
        canvas.sortingOrder = 100;
    }

    void CreateHealthBarContainer()
    {
        GameObject healthBarObj = new GameObject("HealthBar");
        healthBarRect = healthBarObj.AddComponent<RectTransform>();
        healthBarObj.transform.SetParent(canvas.transform, false);

        healthBarRect.anchorMin = new Vector2(0, 1);  // Left-top
        healthBarRect.anchorMax = new Vector2(0, 1);  // Left-top
        healthBarRect.pivot = new Vector2(0, 1);      // Left-top
        healthBarRect.sizeDelta = healthBarSize;
        healthBarRect.anchoredPosition = new Vector2(padding.x, -padding.y);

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
        nameLabel.text = "HITLER";
        nameLabel.fontSize = 24;
        nameLabel.fontStyle = FontStyles.Bold;
        nameLabel.alignment = TextAlignmentOptions.Center;
        nameLabel.color = Color.white;
        
        Debug.Log("Added Hitler label below health bar");
    }

    void CreateBackground()
    {
        GameObject bgObj = new GameObject("Background");
        RectTransform bgRect = bgObj.AddComponent<RectTransform>();
        backgroundImage = bgObj.AddComponent<Image>();
        bgObj.transform.SetParent(healthBarRect, false);

        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.sizeDelta = Vector2.zero;

        backgroundImage.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        backgroundImage.color = backgroundColor;
    }

    void CreateHealthBarFill()
    {
        GameObject fillObj = new GameObject("HealthBarFill");
        RectTransform fillRect = fillObj.AddComponent<RectTransform>();
        healthBarFill = fillObj.AddComponent<Image>();
        fillObj.transform.SetParent(healthBarRect, false);

        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.sizeDelta = Vector2.zero;

        healthBarFill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
        healthBarFill.color = healthBarColor;
        healthBarFill.type = Image.Type.Filled;
        healthBarFill.fillMethod = Image.FillMethod.Horizontal;
        healthBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        healthBarFill.fillAmount = 1;
    }

    void Update()
    {
        // Check if Parker is dead
        if (parkerBehavior != null && parkerBehavior.IsDead())
        {
            isGameOver = true;
        }

        // Update distance RTPC
        if (player != null)
        {
            float distance = Vector3.Distance(transform.position, player.transform.position);
            AkSoundEngine.SetRTPCValue("distanceFromHitler", distance, null);
            Debug.Log($"Distance from Hitler to Parker: {distance:F2} | Current State: {currentState}");
            
            // Trigger eerie sound at distance thresholds (approaching Hitler)
            if (distance >= 80f && distance <= 90f && !hasTriggered80_90)
            {
                if (eerieSoundEvent != null)
                {
                    eerieSoundEvent.Post(gameObject);
                }
                hasTriggered80_90 = true;
                Debug.Log("Triggered eerie sound at 80-90 distance");
            }
            else if (distance >= 70f && distance < 80f && !hasTriggered70_80)
            {
                if (eerieSoundEvent != null)
                {
                    eerieSoundEvent.Post(gameObject);
                }
                hasTriggered70_80 = true;
                Debug.Log("Triggered eerie sound at 70-80 distance");
            }
            else if (distance >= 60f && distance < 70f && !hasTriggered60_70)
            {
                if (eerieSoundEvent != null)
                {
                    eerieSoundEvent.Post(gameObject);
                }
                hasTriggered60_70 = true;
                Debug.Log("Triggered eerie sound at 60-70 distance");
            }
            
            // Reset triggers if player moves away
            if (distance > 90f)
            {
                hasTriggered80_90 = false;
                hasTriggered70_80 = false;
                hasTriggered60_70 = false;
            }
        }

        // Smooth health bar animation
        if (healthBarFill != null && healthBarFill.fillAmount != targetFillAmount)
        {
            healthBarFill.fillAmount = Mathf.Lerp(healthBarFill.fillAmount, targetFillAmount, Time.deltaTime * smoothSpeed);
        }

        switch (currentState)
        {
            case HitlerState.Idle:

                Vector3 vel = (transform.position - previousPos) / Time.deltaTime;
                previousPos = transform.position;

                if (navM.velocity.magnitude < 0.1f)
                {
                    anim.SetInteger("State", 0);
                }
                else
                {
                    anim.SetInteger("State", 1);
                }

                if (timelineAsset.gameObject.activeInHierarchy)
                {
                    if (timelineAsset.time >= timelineAsset.duration)
                    {
                        timelineAsset.Stop();
                        timelineAsset.gameObject.SetActive(false);
                        fpsControl.enabled = true;

                        // Activate both health bars together with fade
                        if (canvas != null)
                        {
                            canvas.gameObject.SetActive(true);
                            StartCoroutine(FadeHealthBar(true));
                            Debug.Log("Hitler health bar fading in");
                        }
                        if (parkerBehavior != null)
                        {
                            parkerBehavior.SetHealthBarVisible(true);
                            Debug.Log("Parker health bar fading in");
                        }

                        // Fade in ambient sound
                        Debug.Log("Attempting to fade in ambient sound...");
                        uint fadeInID = AkUnitySoundEngine.PostEvent("Amb_Fade_In", gameObject);
                        Debug.Log($"Amb_Fade_In event ID: {fadeInID}");

                        // Re-enable the attack script for combat
                        AttackScript attackScript = FindObjectOfType<AttackScript>();
                        if (attackScript != null)
                        {
                            attackScript.enabled = true;
                        }

                        // Show text after timeline ends
                        if (timelineEndText != null)
                        {
                            Transform textTransform = timelineEndText.transform;
                            textTransform.position = playerCam.transform.position + playerCam.transform.forward * textDistance;
                            textTransform.rotation = playerCam.transform.rotation;
                            
                            if (fadeCoroutine != null)
                            {
                                StopCoroutine(fadeCoroutine);
                            }
                            fadeCoroutine = StartCoroutine(ShowAndFadeText());
                        }
                    }
                    player.transform.position = playerPositionLock;
                    player.transform.rotation = playerRotationLock;
                }
                else if (HasCompletedIntro && Time.time >= nextShootTime && currentHealth > 0 && currentState == HitlerState.Idle && !isGameOver)  // Only shoot if game is not over
                {
                    nextShootTime = Time.time + Random.Range(minShootInterval, maxShootInterval);
                    
                    // Face player and shoot
                    transform.rotation = Quaternion.LookRotation(player.transform.position - transform.position);
                    anim.SetInteger("State", 2); // Use hurt animation for shooting
                    
                    // Trigger Hitler attack sound
                    if (shootSoundEvent != null)
                    {
                        shootSoundEvent.Post(gameObject);
                    }
                    
                    if (!isGameOver)  // Only create projectile if game is not over
                    {
                        GameObject projectile = Instantiate(projectilePrefab, transform.position + transform.forward * 2f + Vector3.up * 1.5f, transform.rotation);
                        projectile.tag = "ProjectileHitler";
                        Rigidbody rb = projectile.GetComponent<Rigidbody>();
                        if (rb != null)
                        {
                            rb.AddForce(projectile.transform.forward * projectileSpeed, ForceMode.Impulse);
                        }
                    }
                    
                    Invoke("ReturnToIdle", 0.9f); // Return to idle after shooting animation
                }

                break;

            case HitlerState.Hit:

                break;
        }

        if (endCanvas.activeInHierarchy && Input.GetKeyDown(KeyCode.Escape))
        {
            StartCoroutine(CleanupAndReloadScene());
        }
    }

    static public uint playingID;

    public void StartLoopAnim()
    {
        playerPositionLock = player.transform.position;
        playerRotationLock = player.transform.rotation;
        fpsControl.enabled = false;
        Invoke("ActivateHitler", 19f);
        _CMCam2.parent = null;
        timelineAsset.gameObject.SetActive(true);
        timelineAsset.Play();
        
        // Fade out ambient sound
        Debug.Log("Attempting to fade out ambient sound...");
        uint eventID = AkUnitySoundEngine.PostEvent("Amb_Fade_Out", gameObject);
        Debug.Log($"Amb_Fade_Out event ID: {eventID}");
        
        if (!hasPlayedCombatSound)
        {
            AkUnitySoundEngine.PostEvent("Stop_Exploring", timelineAsset.gameObject);
            playingID = AkUnitySoundEngine.PostEvent(
                "Combat",
                gameObject,
                (uint)AkCallbackType.AK_MusicSyncAll,
                CombatMusicController.OnMusicCallback,
                null
            );
            hasPlayedCombatSound = true;
        }
    }

    void StartDeathAnim()
    {
        playerPositionLock = player.transform.position;
        playerRotationLock = player.transform.rotation;

        deathTimeLineAsset.Play();
        Invoke("TurnOffPlayer", 1.5f);
    }

    void TurnOffPlayer()
    {
        player.SetActive(false);
    }

    void ActivateDeathMenu()
    {
        endCanvas.SetActive(true);
        StartCoroutine(FadeInText());
    }

    void ActivateHitler()
    {
        HasCompletedIntro = true;
        StartCoroutine(LoopAnimationStates());
    }

    IEnumerator LoopAnimationStates()
    {
        while (true)
        {
            navM.enabled = true;
            currentState = HitlerState.Idle;

            // Calculate direction away from player if too close
            Vector3 directionToPlayer = transform.position - player.transform.position;
            float distanceToPlayer = directionToPlayer.magnitude;

            Vector2 randomPoint;
            if (distanceToPlayer < safeDistance)
            {
                // Move away from player
                Vector2 awayDirection = new Vector2(directionToPlayer.x, directionToPlayer.z).normalized;
                randomPoint = awayDirection * Random.Range(safeDistance, safeDistance + 4f);
            }
            else
            {
                // Move sideways relative to player at safe distance
                Vector2 sideways = new Vector2(-directionToPlayer.z, directionToPlayer.x).normalized;
                if (Random.value > 0.5f) sideways = -sideways;
                randomPoint = new Vector2(directionToPlayer.x, directionToPlayer.z).normalized * safeDistance + sideways * Random.Range(4f, 8f);
            }

            navM.SetDestination(player.transform.position + new Vector3(randomPoint.x, 0, randomPoint.y));

            yield return new WaitForSeconds(Random.Range(3.5f, 4.5f));
        }
    }

    IEnumerator FadeInText()
    {
        float lerp = 0;
        Color col = deathText.color;

        while (lerp < 1)
        {
            lerp += Time.deltaTime;

            col.a = lerp;
            deathText.color = col;
            deathText2.color = col;

            yield return null;
        }
    }

    void OnCollisionEnter(Collision other) 
    {
        Debug.Log($"Hitler OnCollisionEnter detected with: {other.gameObject.name}, tag: {other.gameObject.tag}");
        
        if (other.gameObject.CompareTag("Projectile"))
        {
            Debug.Log("Hitler hit by Parker's projectile");
            float previousHealth = currentHealth;
            currentHealth = Mathf.Max(0f, currentHealth - 30f); // Adjust damage amount as needed
            UpdateHealthBar();

            hitParticle.Play();
            
            // Play blood splatter sound
            if (bloodSplatterSoundEvent != null)
            {
                bloodSplatterSoundEvent.Post(gameObject);
            }
            
            currentState = HitlerState.Hit;
            print("hit");
            navM.velocity = Vector3.zero;
            navM.enabled = false;
            transform.rotation = Quaternion.LookRotation(player.transform.position - transform.position);
            StopAllCoroutines();

            if (currentHealth <= 0)
            {
                currentState = HitlerState.Hit;  // Set state to Hit when dead
                anim.SetInteger("State", 3);
                navM.enabled = false;

                deathCameraPivot.position = transform.position;
                deathCam1.position = playerCam.transform.position + playerCam.transform.forward * 0.5f + playerCam.transform.up * 0.5f;
                Vector3 deathCam2Pivot = (playerCam.transform.position - deathCam1.position).normalized;
                deathCam2Pivot = new Vector3(deathCam2Pivot.x, 0, deathCam2Pivot.z);
                deathCam2.position += deathCam2Pivot * 1.3f;
                Invoke("StartDeathAnim", 0.7f);
                Invoke("ActivateDeathMenu", deathMenuDelay);
            }
            else
            {
                StartCoroutine(LoopAnimationStates());
            }
        }
    }

    void ReturnToIdle()
    {
        anim.SetInteger("State", 0);
    }

    void OnDisable()
    {
        if (playingID != 0)
        {
            AkUnitySoundEngine.StopPlayingID(playingID);
            playingID = 0;
        }
        AkUnitySoundEngine.StopAll();
        hasPlayedCombatSound = false;
        HasCompletedIntro = false;
    }

    void OnDestroy()
    {
        if (playingID != 0)
        {
            AkUnitySoundEngine.StopPlayingID(playingID);
            playingID = 0;
        }
        AkUnitySoundEngine.StopAll();
        hasPlayedCombatSound = false;
        HasCompletedIntro = false;
    }

    IEnumerator FadeText(float startAlpha, float endAlpha)
    {
        float elapsedTime = 0;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float currentAlpha = Mathf.Lerp(startAlpha, endAlpha, elapsedTime / fadeDuration);
            timelineEndText.alpha = currentAlpha;
            yield return null;
        }
        timelineEndText.alpha = endAlpha;
    }

    IEnumerator ShowAndFadeText()
    {
        // Fade in
        yield return StartCoroutine(FadeText(0f, 1f));
        
        // Wait for display duration
        yield return new WaitForSeconds(displayDuration);
        
        // Fade out
        yield return StartCoroutine(FadeText(1f, 0f));
    }

    void UpdateHealthBar()
    {
        if (healthBarFill != null)
        {
            targetFillAmount = currentHealth / maxHealth;
            
            // Only hide the fill, keep the background visible
            if (currentHealth <= 0)
            {
                healthBarFill.enabled = false;
            }
        }
    }

    IEnumerator FadeHealthBar(bool fadeIn)
    {
        if (isFading) yield break;
        isFading = true;

        float targetAlpha = fadeIn ? 1f : 0f;
        float currentAlpha = canvasGroup.alpha;
        
        Debug.Log($"Hitler health bar starting fade from {currentAlpha} to {targetAlpha}");
        
        while (!Mathf.Approximately(canvasGroup.alpha, targetAlpha))
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, Time.deltaTime * fadeSpeed);
            Debug.Log($"Hitler health bar fading - Current alpha: {canvasGroup.alpha}");
            yield return null;
        }

        if (!fadeIn)
        {
            canvas.gameObject.SetActive(false);
        }
        isFading = false;
    }

    private IEnumerator CleanupAndReloadScene()
    {
        // Stop specific playing ID if it exists
        if (playingID != 0)
        {
            AkUnitySoundEngine.StopPlayingID(playingID);
            playingID = 0;
        }
        
        // Post the Stop_All event which includes fade out
        AkUnitySoundEngine.PostEvent("Stop_All", gameObject);
        
        // Wait for fade out (adjust time as needed for your fade duration)
        yield return new WaitForSeconds(2f);
        
        // Reset state flags
        hasPlayedCombatSound = false;
        HasCompletedIntro = false;
        
        // Reload scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
