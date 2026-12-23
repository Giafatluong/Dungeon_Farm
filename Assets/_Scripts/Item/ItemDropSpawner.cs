using UnityEngine;

public class ItemDropSpawner : MonoBehaviour
{
    public GameObject player;
    public ItemContainer itemContainer;

    private void Start()
    {
        EnsureReferences();
    }

    private void EnsureReferences()
    {
        if (player == null)
        {
            player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                PlayerStats ps = FindFirstObjectByType<PlayerStats>();
                if (ps != null) player = ps.gameObject;
            }
        }

        if (itemContainer == null)
        {
            if (player != null)
            {
                PlayerStats ps = player.GetComponent<PlayerStats>();
                if (ps != null) itemContainer = ps.itemContainer;
            }
            if (itemContainer == null)
            {
                PlayerStats ps = FindFirstObjectByType<PlayerStats>();
                if (ps != null) itemContainer = ps.itemContainer;
            }
        }
    }

    public void SpawnItem(ItemData itemData, int amount)
    {
        if (itemData == null || amount <= 0) return;
        EnsureReferences();

        if (itemData.dropPrefab == null)
        {
            for (int i = 0; i < amount; i++)
            {
                Vector3 offset = (Vector3)(Random.insideUnitCircle * 0.35f);
                ItemDrop.SpawnRuntimeDrop(itemData, 1, transform.position + offset, itemContainer, player);
            }
            return;
        }

        for (int i = 0; i < amount; i++)
        {
            GameObject dropObject = Instantiate(
                itemData.dropPrefab,
                transform.position,
                Quaternion.identity
            );

            ItemDrop itemDrop = dropObject.GetComponent<ItemDrop>();
            if (itemDrop != null)
            {
                itemDrop.itemData = itemData;
                itemDrop.amount = 1;
                itemDrop.player = player;
                itemDrop.itemContainer = itemContainer;
                itemDrop.PlayDropEffect();
            }
            else if (itemContainer != null)
            {
                itemContainer.AddItem(itemData, 1);
            }
        }
    }

    public void SpawnItemArc(ItemData itemData, int amount, Vector3 startPos, Vector3 endPos, float arcHeight = 0.95f, float duration = 0.56f)
    {
        if (itemData == null || amount <= 0) return;
        EnsureReferences();

        if (itemData.dropPrefab == null)
        {
            for (int i = 0; i < amount; i++)
            {
                Vector3 jitter = i == 0 ? Vector3.zero : (Vector3)(Random.insideUnitCircle * 0.25f);
                ItemDrop.SpawnRuntimeDropArc(itemData, 1, startPos, endPos + jitter, arcHeight, duration, itemContainer, player);
            }
            return;
        }

        for (int i = 0; i < amount; i++)
        {
            Vector3 jitter = i == 0 ? Vector3.zero : (Vector3)(Random.insideUnitCircle * 0.25f);
            GameObject dropObject = Instantiate(
                itemData.dropPrefab,
                startPos,
                Quaternion.identity
            );

            ItemDrop itemDrop = dropObject.GetComponent<ItemDrop>();
            if (itemDrop != null)
            {
                itemDrop.itemData = itemData;
                itemDrop.amount = 1;
                itemDrop.player = player;
                itemDrop.itemContainer = itemContainer;
                itemDrop.PlayDirectedArcDrop(startPos, endPos + jitter, arcHeight, duration);
            }
            else if (itemContainer != null)
            {
                itemContainer.AddItem(itemData, 1);
            }
        }
    }
}