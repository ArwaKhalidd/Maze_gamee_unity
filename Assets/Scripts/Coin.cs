using UnityEngine;

/// <summary>
/// Collectible coin that rotates in place, supports Coin Magnet attraction,
/// spawns burst particles on pickup, increases score, and destroys itself.
/// </summary>
public class Coin : MonoBehaviour
{
    [Header("Coin Settings")]
    [Tooltip("Rotation speed in degrees per second.")]
    public float rotateSpeed = 90f;

    [Tooltip("How many points this coin awards when collected.")]
    public int scoreValue = 1;

    [Tooltip("Speed at which the coin flies toward the player when Coin Magnet is active.")]
    public float magnetPullSpeed = 12f;

    private bool collected = false;
    private PlayerMovement cachedPlayer;

    void Awake()
    {
        SphereCollider triggerCol = gameObject.AddComponent<SphereCollider>();
        triggerCol.isTrigger = true;
        triggerCol.radius = 1.6f;
    }

    void Start()
    {
        cachedPlayer = FindObjectOfType<PlayerMovement>();
    }

    void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);

        // Coin Magnet attraction
        if (!collected && cachedPlayer != null && cachedPlayer.IsMagnetActive)
        {
            float dist = Vector3.Distance(transform.position, cachedPlayer.transform.position);
            if (dist <= cachedPlayer.MagnetRadius)
            {
                transform.position = Vector3.MoveTowards(
                    transform.position,
                    cachedPlayer.transform.position,
                    magnetPullSpeed * Time.deltaTime);
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        TryCollect(other.gameObject);
    }

    void OnTriggerStay(Collider other)
    {
        TryCollect(other.gameObject);
    }

    void OnCollisionEnter(Collision collision)
    {
        TryCollect(collision.gameObject);
    }

    void TryCollect(GameObject hitObject)
    {
        if (collected) return;
        if (!IsPlayer(hitObject)) return;

        collected = true;

        if (GameManager.Instance != null)
            GameManager.Instance.AddScore(scoreValue);

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCoinSound();

        SpawnPickupParticles();
        Destroy(gameObject);
    }

    void SpawnPickupParticles()
    {
        GameObject fx = new GameObject("CoinPickupFX");
        fx.transform.position = transform.position;

        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.4f;
        main.loop = false;
        main.startLifetime = 0.35f;
        main.startSpeed = 3.5f;
        main.startSize = 0.18f;
        main.startColor = new Color(1f, 0.85f, 0.1f);

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        ParticleSystemRenderer pr = fx.GetComponent<ParticleSystemRenderer>();
        if (pr != null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (sh != null)
            {
                Material m = new Material(sh);
                m.color = new Color(1f, 0.85f, 0.1f);
                pr.sharedMaterial = m;
            }
        }

        ps.Play();
        Destroy(fx, 1f);
    }

    static bool IsPlayer(GameObject go)
    {
        return go.CompareTag("Player")
            || go.GetComponent<PlayerMovement>() != null;
    }
}
