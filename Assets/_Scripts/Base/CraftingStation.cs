using UnityEngine;

/// <summary>
/// World crafting workbench / anvil station in Base.
/// Press E or click when nearby to open CraftingUI.
/// </summary>
public class CraftingStation : MonoBehaviour, IInteractable
{
    public static CraftingStation Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [SerializeField] private float interactDistance = 1.65f;
    public bool playerInRange;

    private Transform playerTransform;
    private Collider2D col;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        col = GetComponent<Collider2D>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void FindPlayer()
    {
        if (PlayerStats.Instance != null) playerTransform = PlayerStats.Instance.transform;
        else if (PlayerMovement.Instance != null) playerTransform = PlayerMovement.Instance.transform;
        else
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }
    }

    private void Update()
    {
        if (playerTransform == null) FindPlayer();
        if (playerTransform != null)
        {
            Vector3 center = col != null ? col.bounds.center : transform.position;
            playerInRange = ((Vector2)center - (Vector2)playerTransform.position).sqrMagnitude <= interactDistance * interactDistance;
        }

        if (playerInRange && WorldInteractionRouter.TryConsumeForTarget(this))
        {
            Interact();
        }
    }

    private void OnMouseDown()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;

        if (playerInRange && !UIEscapeManager.IsAnyModalUIOpen())
        {
            Interact();
        }
    }

    public void Interact()
    {
        CraftingUI ui = CraftingUI.EnsureInstance();
        if (ui != null)
        {
            ui.Open();
        }
    }
}
