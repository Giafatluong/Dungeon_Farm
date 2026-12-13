using UnityEngine;
using System.Collections;

public class ItemDrop : MonoBehaviour
{
    public ItemData itemData;
    public int amount;

    public float moveSpeed = 10f;
    public GameObject player;
    public ItemContainer itemContainer;

    private bool isMoving;
    private Rigidbody2D rb;
    private float collectCooldownUntil;
    private float nextPlayerSearchTime;

    [Header("Drop Effect")]
    public float jumpForce = 3f;
    public float horizontalForce = 2f;
    public float dropTime = 0.22f; // Snappy bouncy hop instead of 1.0s delay
    public bool canCollect = false;

    public bool IsMoving => isMoving;
    public bool CanStartMove => canCollect && !isMoving && Time.time >= collectCooldownUntil;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    /// <summary>
    /// Spawns a runtime world ItemDrop even when ItemData.dropPrefab is not assigned,
    /// guaranteeing items are never silently lost when containers are full.
    /// </summary>
    public static ItemDrop SpawnRuntimeDrop(ItemData data, int dropAmount, Vector3 position, ItemContainer targetContainer = null, GameObject targetPlayer = null)
    {
        if (data == null || dropAmount <= 0) return null;

        GameObject go = new GameObject($"ItemDrop_{data.name}");
        go.transform.position = position;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = data.itemIcon;
        sr.sortingOrder = 15;

        Rigidbody2D body = go.AddComponent<Rigidbody2D>();
        body.gravityScale = 0.8f;
        body.collisionDetectionMode = CollisionDetectionMode2D.Discrete;

        ItemDrop drop = go.AddComponent<ItemDrop>();
        drop.itemData = data;
        drop.amount = dropAmount;
        drop.itemContainer = targetContainer;
        drop.player = targetPlayer;
        drop.PlayDropEffect();
        return drop;
    }

    private void Start()
    {
        UpdateVisual();
    }

    /// <summary>
    /// Ensures that if the prefab's default sprite does not match itemData, the sprite is updated to itemData.itemIcon.
    /// </summary>
    public void UpdateVisual()
    {
        if (itemData != null && itemData.itemIcon != null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != itemData.itemIcon)
            {
                sr.sprite = itemData.itemIcon;
            }
        }
    }

    public void PlayDropEffect()
    {
        UpdateVisual();
        float randomX = Random.Range(-horizontalForce, horizontalForce);

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.linearVelocity = new Vector2(randomX, jumpForce);
        }

        StartCoroutine(StopDrop());
    }

    private IEnumerator StopDrop()
    {
        yield return new WaitForSeconds(dropTime);

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.bodyType = RigidbodyType2D.Kinematic;
        }

        canCollect = true;
    }

    public void StartMove(GameObject targetPlayer)
    {
        if (isMoving || Time.time < collectCooldownUntil) return;

        player = targetPlayer;
        isMoving = true;

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void Update()
    {
        if (player == null)
        {
            EnsurePlayer();
            if (player == null) return;
        }

        // Auto-magnet: If player is within 3.0m, automatically pull item into player's bag!
        if (canCollect && !isMoving && Time.time >= collectCooldownUntil)
        {
            float distSq = (transform.position - player.transform.position).sqrMagnitude;
            if (distSq <= 9.0f) // 3.0m radius
            {
                StartMove(player);
            }
        }

        if (!isMoving || !canCollect) return;

        float dist = Vector3.Distance(transform.position, player.transform.position);
        float currentSpeed = Mathf.Max(moveSpeed, moveSpeed * (2.8f / Mathf.Max(0.4f, dist)));

        transform.position = Vector3.MoveTowards(
            transform.position,
            player.transform.position,
            currentSpeed * Time.deltaTime
        );

        if ((transform.position - player.transform.position).sqrMagnitude < 0.6f)
        {
            Collect();
        }
    }

    private void EnsurePlayer()
    {
        if (player != null) return;
        if (PlayerMovement.Instance != null) player = PlayerMovement.Instance.gameObject;
        else if (PlayerStats.Instance != null) player = PlayerStats.Instance.gameObject;
        else if (Time.time >= nextPlayerSearchTime)
        {
            nextPlayerSearchTime = Time.time + 0.5f;
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p;
        }
    }

    private void Collect()
    {
        if (itemContainer == null)
        {
            if (PlayerStats.Instance != null && PlayerStats.Instance.itemContainer != null)
            {
                itemContainer = PlayerStats.Instance.itemContainer;
            }
            else if (player != null && player.TryGetComponent(out PlayerStats ps))
            {
                itemContainer = ps.itemContainer;
            }
            else
            {
                PlayerStats foundPs = FindFirstObjectByType<PlayerStats>();
                if (foundPs != null) itemContainer = foundPs.itemContainer;
            }
        }

        if (itemContainer == null || itemData == null)
        {
            isMoving = false;
            collectCooldownUntil = Time.time + 0.5f;
            return;
        }

        int addAmt = Mathf.Max(1, amount);
        if (!itemContainer.CanAddItem(itemData, addAmt))
        {
            // Backpack full: Do not collect or destroy dropped item; cooldown prevents per-frame popup spam
            isMoving = false;
            collectCooldownUntil = Time.time + 1.5f;
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.6f, "Ba Lô Đã Đầy!", new Color(1f, 0.4f, 0.4f), 3.0f);
            return;
        }

        bool added = itemContainer.AddItem(itemData, addAmt);
        if (!added)
        {
            isMoving = false;
            collectCooldownUntil = Time.time + 1.5f;
            return;
        }

        canCollect = false;
        isMoving = false;
        PlayerStats.Instance?.SaveBackpack(false);

        if (VFXManager.Instance != null)
        {
            VFXManager.Instance.PlayItemPickup(transform.position);
        }

        Destroy(gameObject);
    }
}