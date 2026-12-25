using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;
    public float sprintMultiplier = 1.5f;

    private Rigidbody2D rb;
    private Vector2 movement;
    private bool isSprinting;
    private bool isIdleAnimLocked;
    private Animator anim;
    private SpriteRenderer spriteRenderer;
    [SerializeField] private CombatManager combatManager;

    private static readonly int HorizontalHash = Animator.StringToHash("Horizontal");
    private static readonly int VerticalHash = Animator.StringToHash("Vertical");
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int LastHorizontalHash = Animator.StringToHash("LastHorizontal");
    private static readonly int LastVerticalHash = Animator.StringToHash("LastVertical");

    private bool cachedIsDungeonScene = false;
    private InventoryPanel inventoryPanel;

    public static PlayerMovement Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        Instance = this;
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (anim == null)
        {
            anim = GetComponent<Animator>();
            if (anim == null) anim = GetComponentInChildren<Animator>();
        }
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = 10;
            spriteRenderer.enabled = true;
        }

        UpdateSceneCache();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        EnsurePlayerVisibility();
        GameSaveManager.RestorePlayerPosition();
    }

    private void OnEnable()
    {
        EnsurePlayerVisibility();
    }

    private void OnDisable()
    {
        if (!cachedIsDungeonScene && !GameSaveManager.IsResettingGameData && !GameSaveManager.SuppressPositionSaveUntilSceneLoad && !SceneTransitionManager.SpawnAtDungeonEntranceOnBaseLoad)
        {
            GameSaveManager.SavePlayerPosition();
        }
    }

    public void EnsurePlayerVisibility()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        if (spriteRenderer != null)
        {
            spriteRenderer.sortingOrder = 10;
            if (MainMenuUI.Instance == null || !MainMenuUI.Instance.IsOpen)
            {
                spriteRenderer.enabled = true;
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateSceneCache();
        inventoryPanel = null;
    }

    private void UpdateSceneCache()
    {
        string activeScene = SceneManager.GetActiveScene().name;
        cachedIsDungeonScene = activeScene.Equals("Dungeon", System.StringComparison.OrdinalIgnoreCase);
    }

    public bool IsInCombat()
    {
        CombatManager cm = combatManager != null ? combatManager : CombatManager.Instance;
        if (cm != null && (cm.isCombatActive || cm.isPreparingCombat))
        {
            return true;
        }

        // Top-Down Dungeon mode allows free movement unless CombatManager is actively running
        if (DungeonTopDownManager.Instance != null)
        {
            return false;
        }

        return cachedIsDungeonScene;
    }

    private float nextInvSearchTime = 0f;

    private bool IsAnyUIOpen()
    {
        if (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsActuallyVisible()) return true;
        if (UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true)) return true;

        if (InventoryController.Instance == null)
        {
            if (inventoryPanel == null)
            {
                inventoryPanel = InventoryPanel.Instance;
                if (inventoryPanel == null && Time.time >= nextInvSearchTime)
                {
                    nextInvSearchTime = Time.time + 1.0f;
                    inventoryPanel = FindFirstObjectByType<InventoryPanel>(FindObjectsInactive.Include);
                }
            }
            if (inventoryPanel != null && inventoryPanel.gameObject.activeSelf) return true;
        }

        return false;
    }

    private void Update()
    {
        bool isTutorialBlocked = TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked;

        if (IsInCombat() || IsAnyUIOpen() || isTutorialBlocked || FishingMiniUI.IsActive || PlayerActionAnimator.IsBlockingMovement)
        {
            movement = Vector2.zero;
            isSprinting = false;
            if (!isIdleAnimLocked && anim != null && !PlayerActionAnimator.IsPlayingAction)
            {
                anim.SetFloat(HorizontalHash, 0f);
                anim.SetFloat(VerticalHash, 0f);
                anim.SetFloat(SpeedHash, 0f);
                // Only initialize default facing once if Animator has no direction yet; preserve action/movement facing
                if (Mathf.Approximately(anim.GetFloat(LastHorizontalHash), 0f) &&
                    Mathf.Approximately(anim.GetFloat(LastVerticalHash), 0f))
                {
                    anim.SetFloat(LastHorizontalHash, 1f);
                    anim.SetFloat(LastVerticalHash, 0f);
                }
                isIdleAnimLocked = true;
            }
            return;
        }

        isIdleAnimLocked = false;
        movement.x = Input.GetAxisRaw("Horizontal");
        movement.y = Input.GetAxisRaw("Vertical");

        movement = movement.normalized;
        isSprinting = movement != Vector2.zero && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));

        if (anim != null)
        {
            anim.SetFloat(HorizontalHash, movement.x);
            anim.SetFloat(VerticalHash, movement.y);
            anim.SetFloat(SpeedHash, movement.sqrMagnitude);

            if (movement != Vector2.zero)
            {
                anim.SetFloat(LastHorizontalHash, movement.x);
                anim.SetFloat(LastVerticalHash, movement.y);
            }
        }

        if (spriteRenderer != null && !PlayerActionAnimator.IsPlayingAction)
        {
            if (movement.x > 0)
            {
                spriteRenderer.flipX = false;
            }
            else if (movement.x < 0)
            {
                spriteRenderer.flipX = true;
            }
        }
    }

    public float GetCurrentMoveSpeed()
    {
        float bonus = 0f;
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.permanentSpeed > 0)
        {
            bonus += ProgressionManager.Instance.permanentSpeed * 0.4f;
        }
        // Worn gear (boots, armor) also makes walking faster; weapon speed only counts in combat
        EquipmentData armor = PlayerEquipmentManager.GetEquippedArmor();
        EquipmentData accessory = PlayerEquipmentManager.GetEquippedAccessory();
        int gearSpeed = (armor != null ? armor.speedBonus : 0) + (accessory != null ? accessory.speedBonus : 0);
        bonus += gearSpeed * 0.4f;

        float baseAndBonus = speed + bonus;
        float finalSpeed = isSprinting ? baseAndBonus * sprintMultiplier : baseAndBonus;
        if (DayManager.Instance != null && DayManager.Instance.IsSleepDeprived())
        {
            finalSpeed *= 0.85f;
        }
        return finalSpeed;
    }

    private void FixedUpdate()
    {
        if (IsInCombat() || IsAnyUIOpen() || PlayerActionAnimator.IsBlockingMovement || (LoadingScreenUI.Instance != null && LoadingScreenUI.Instance.IsActuallyVisible()))
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }

        if (rb != null)
        {
            if (movement == Vector2.zero)
            {
                rb.linearVelocity = Vector2.zero;
            }
            rb.MovePosition(rb.position + movement * GetCurrentMoveSpeed() * Time.fixedDeltaTime);
            if (movement.sqrMagnitude > 0.01f)
            {
                AudioManager.Instance?.PlayFootstepSFX(isSprinting);
            }
        }
    }
}