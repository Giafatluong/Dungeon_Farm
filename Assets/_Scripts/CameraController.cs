using UnityEngine;

public class CameraController : MonoBehaviour
{
    public GameObject player;
    public Vector3 offset = new Vector3(0, 1.5f, -10f);
    public bool isCinematicOverride = false;

    [Header("Camera Bounds")]
    public bool useBounds = false;
    public Vector2 boundsMin = new Vector2(-15f, -20.5f);
    public Vector2 boundsMax = new Vector2(53f, 20.5f);

    private Transform playerTransform;
    private Transform camTransform;
    private Camera cachedCamera;
    private float cachedTargetZ = -10f;
    private float nextSearchTime = 0f;

    private void Awake()
    {
        camTransform = transform;
        cachedCamera = GetComponent<Camera>();
        if (cachedCamera != null)
        {
            cachedCamera.transparencySortMode = TransparencySortMode.CustomAxis;
            cachedCamera.transparencySortAxis = new Vector3(0, 1, 0);
        }

        if (Mathf.Approximately(offset.z, 0f))
        {
            offset.z = -10f;
        }
        cachedTargetZ = offset.z;
    }

    private void Start()
    {
        ResolvePlayer();
        if (!isCinematicOverride && playerTransform != null)
        {
            Vector3 pPos = playerTransform.position;
            camTransform.position = ClampToBounds(new Vector3(pPos.x + offset.x, pPos.y + offset.y, cachedTargetZ));
        }
    }

    private void ResolvePlayer()
    {
        if (player == null)
        {
            PlayerMovement pm = PlayerMovement.Instance != null ? PlayerMovement.Instance : FindFirstObjectByType<PlayerMovement>();
            if (pm != null)
            {
                player = pm.gameObject;
                playerTransform = pm.transform;
            }
        }
        else if (playerTransform == null)
        {
            playerTransform = player.transform;
        }
    }

    private void LateUpdate()
    {
        if (isCinematicOverride) return;

        if (playerTransform == null)
        {
            if (PlayerMovement.Instance != null)
            {
                player = PlayerMovement.Instance.gameObject;
                playerTransform = PlayerMovement.Instance.transform;
            }
            else if (Time.time >= nextSearchTime)
            {
                nextSearchTime = Time.time + 1.0f;
                ResolvePlayer();
            }
        }

        if (playerTransform != null)
        {
            Vector3 pPos = playerTransform.position;
            camTransform.position = ClampToBounds(new Vector3(pPos.x + offset.x, pPos.y + offset.y, cachedTargetZ));
        }
    }

    public Vector3 ClampToBounds(Vector3 targetPos)
    {
        if (!useBounds) return targetPos;

        if (cachedCamera == null) cachedCamera = GetComponent<Camera>();
        float halfHeight = (cachedCamera != null && cachedCamera.orthographic) ? cachedCamera.orthographicSize : 0f;
        float halfWidth = halfHeight * (cachedCamera != null ? cachedCamera.aspect : (16f / 9f));

        float minX = boundsMin.x + halfWidth;
        float maxX = boundsMax.x - halfWidth;
        float minY = boundsMin.y + halfHeight;
        float maxY = boundsMax.y - halfHeight;

        float x = (minX > maxX) ? (boundsMin.x + boundsMax.x) * 0.5f : Mathf.Clamp(targetPos.x, minX, maxX);
        float y = (minY > maxY) ? (boundsMin.y + boundsMax.y) * 0.5f : Mathf.Clamp(targetPos.y, minY, maxY);
        return new Vector3(x, y, targetPos.z);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!useBounds) return;
        Gizmos.color = Color.cyan;
        Vector3 center = new Vector3((boundsMin.x + boundsMax.x) * 0.5f, (boundsMin.y + boundsMax.y) * 0.5f, 0f);
        Vector3 size = new Vector3(boundsMax.x - boundsMin.x, boundsMax.y - boundsMin.y, 0f);
        Gizmos.DrawWireCube(center, size);
    }
#endif
}
