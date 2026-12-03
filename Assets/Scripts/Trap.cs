using UnityEngine;

/// <summary>
/// Supports 6 trap types: Spikes, RotatingBlade, Hammer, MovingWall, FireTrap, Hole.
/// Integrates with GameManager's 3-lives system.
/// </summary>
public class Trap : MonoBehaviour
{
    public enum TrapType
    {
        Spikes,
        RotatingBlade,
        Hammer,
        MovingWall,
        FireTrap,
        Hole
    }

    [Header("Trap Configuration")]
    public TrapType trapType = TrapType.Spikes;

    [Header("Movement / Animation")]
    public float rotateSpeed = 140f;
    public float moveSpeed = 2.5f;
    public float moveDistance = 1.0f;

    [Header("Fire Trap Timing")]
    public float fireActiveDuration = 2f;
    public float fireCooldownDuration = 2f;

    private Vector3 startPos;
    private bool isFireActive = true;
    private float fireTimer = 0f;
    private Renderer cachedRenderer;
    private Material activeMat;
    private Material inactiveMat;

    void Start()
    {
        startPos = transform.position;
        cachedRenderer = GetComponent<Renderer>();
        ApplyVisualForType();
    }

    /// <summary>Configures trap type and visuals at runtime when spawned.</summary>
    public void Configure(TrapType type, float speedMultiplier = 1f)
    {
        trapType = type;
        rotateSpeed *= speedMultiplier;
        moveSpeed *= speedMultiplier;
        startPos = transform.position;
        cachedRenderer = GetComponent<Renderer>();
        ApplyVisualForType();
    }

    void ApplyVisualForType()
    {
        if (cachedRenderer == null) return;

        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        activeMat = new Material(sh);

        switch (trapType)
        {
            case TrapType.Spikes:
                transform.localScale = new Vector3(1.1f, 0.25f, 1.1f);
                activeMat.color = new Color(0.85f, 0.12f, 0.12f);
                break;

            case TrapType.RotatingBlade:
                transform.localScale = new Vector3(1.8f, 0.2f, 0.35f);
                activeMat.color = new Color(0.75f, 0.78f, 0.85f);
                break;

            case TrapType.Hammer:
                transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
                activeMat.color = new Color(0.55f, 0.2f, 0.15f);
                break;

            case TrapType.MovingWall:
                transform.localScale = new Vector3(1.4f, 1.4f, 0.45f);
                activeMat.color = new Color(0.7f, 0.35f, 0.1f);
                break;

            case TrapType.FireTrap:
                transform.localScale = new Vector3(1.2f, 0.35f, 1.2f);
                activeMat.color = new Color(1f, 0.45f, 0.05f);
                inactiveMat = new Material(sh);
                inactiveMat.color = new Color(0.25f, 0.25f, 0.25f);
                break;

            case TrapType.Hole:
                transform.localScale = new Vector3(1.3f, 0.06f, 1.3f);
                activeMat.color = new Color(0.05f, 0.05f, 0.08f);
                break;
        }

        cachedRenderer.sharedMaterial = activeMat;
        EnsureEasyTriggerCollider();
    }

    void EnsureEasyTriggerCollider()
    {
        // Make sure flat traps (Hole, Spikes, RotatingBlade) still have a tall trigger box
        // so the player reliably hits them whenever stepping on or touching them.
        BoxCollider extraTrigger = GetComponent<BoxCollider>();
        if (extraTrigger == null)
            extraTrigger = gameObject.AddComponent<BoxCollider>();

        extraTrigger.isTrigger = true;
        float sy = Mathf.Max(0.05f, transform.localScale.y);
        float targetLocalHeight = Mathf.Max(1.2f, 1.5f / sy);
        extraTrigger.size = new Vector3(1.25f, targetLocalHeight, 1.25f);
    }

    void Update()
    {
        switch (trapType)
        {
            case TrapType.RotatingBlade:
                transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
                break;

            case TrapType.Hammer:
            case TrapType.MovingWall:
                float offset = Mathf.Sin(Time.time * moveSpeed) * moveDistance;
                transform.position = startPos + Vector3.right * offset;
                break;

            case TrapType.FireTrap:
                fireTimer += Time.deltaTime;
                float limit = isFireActive ? fireActiveDuration : fireCooldownDuration;
                if (fireTimer >= limit)
                {
                    fireTimer = 0f;
                    isFireActive = !isFireActive;
                    if (cachedRenderer != null)
                        cachedRenderer.sharedMaterial = isFireActive ? activeMat : inactiveMat;
                    transform.localScale = isFireActive
                        ? new Vector3(1.2f, 0.45f, 1.2f)
                        : new Vector3(1.2f, 0.1f, 1.2f);
                }
                break;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        TryDamagePlayer(other.gameObject);
    }

    void OnTriggerStay(Collider other)
    {
        if (trapType == TrapType.FireTrap && !isFireActive) return;
        TryDamagePlayer(other.gameObject);
    }

    void OnCollisionEnter(Collision collision)
    {
        TryDamagePlayer(collision.gameObject);
    }

    void TryDamagePlayer(GameObject hitObject)
    {
        if (trapType == TrapType.FireTrap && !isFireActive) return;

        if (hitObject.CompareTag("Player") || hitObject.GetComponent<PlayerMovement>() != null)
        {
            if (GameManager.Instance != null)
            {
                bool shouldRespawn = (trapType == TrapType.Hole);
                GameManager.Instance.LoseLife(respawnPlayer: shouldRespawn);
            }
        }
    }
}
