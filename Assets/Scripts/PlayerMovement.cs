using System.Collections;
using UnityEngine;

/// <summary>
/// Smooth WASD Rigidbody movement for the rolling sphere player.
/// Also handles fall detection, Speed Boost, and Coin Magnet power-ups.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 8f;
    public float acceleration = 16f;

    [Header("Safety")]
    [Tooltip("If the player falls below this Y coordinate, lose 1 life and respawn.")]
    public float fallThresholdY = -2f;

    public bool IsMagnetActive { get; private set; }
    public float MagnetRadius { get; private set; } = 7f;

    private Rigidbody rb;
    private Vector3 moveInput;
    private float baseMoveSpeed;
    private Coroutine speedRoutine;
    private Coroutine magnetRoutine;
    private ParticleSystem speedParticles;
    private ParticleSystem magnetParticles;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.drag = 0f;
            rb.angularDrag = 0f;
        }

        // Zero-friction collider so Spider-Man glides smoothly along walls without snagging
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            PhysicMaterial smoothMat = new PhysicMaterial("PlayerSmooth");
            smoothMat.dynamicFriction = 0f;
            smoothMat.staticFriction = 0f;
            smoothMat.bounciness = 0f;
            smoothMat.frictionCombine = PhysicMaterialCombine.Minimum;
            smoothMat.bounceCombine = PhysicMaterialCombine.Minimum;
            col.material = smoothMat;

            if (col is SphereCollider sc && sc.radius > 0.42f)
                sc.radius = 0.42f;
        }

        baseMoveSpeed = moveSpeed;

        if (GetComponent<SpiderManCharacter>() == null)
            gameObject.AddComponent<SpiderManCharacter>();
    }

    void Update()
    {
        // Safety fall check
        if (transform.position.y < fallThresholdY)
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPlaying)
            {
                GameManager.Instance.LoseLife(respawnPlayer: true);
            }
            return;
        }

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        moveInput = new Vector3(horizontal, 0f, vertical);
        if (moveInput.magnitude > 1f)
        {
            moveInput.Normalize();
        }
    }

    void FixedUpdate()
    {
        if (rb == null || rb.isKinematic) return;

        Vector3 targetVelocity = moveInput * moveSpeed;
        Vector3 currentHorizontal = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
        Vector3 smoothVelocity = Vector3.Lerp(currentHorizontal, targetVelocity, acceleration * Time.fixedDeltaTime);
        Vector3 velocityChange = smoothVelocity - currentHorizontal;

        rb.AddForce(velocityChange, ForceMode.VelocityChange);
    }

    // ── Power-Ups ────────────────────────────────────────────────────────────

    public void ActivateSpeedBoost(float multiplier, float duration)
    {
        if (speedRoutine != null) StopCoroutine(speedRoutine);
        speedRoutine = StartCoroutine(SpeedBoostRoutine(multiplier, duration));
    }

    public void ActivateCoinMagnet(float radius, float duration)
    {
        if (magnetRoutine != null) StopCoroutine(magnetRoutine);
        magnetRoutine = StartCoroutine(CoinMagnetRoutine(radius, duration));
    }

    IEnumerator SpeedBoostRoutine(float multiplier, float duration)
    {
        if (baseMoveSpeed <= 0f) baseMoveSpeed = 6f;
        moveSpeed = baseMoveSpeed * multiplier;

        if (speedParticles == null)
            speedParticles = CreateAuraParticles("SpeedAura", new Color(0.2f, 0.85f, 1f));
        speedParticles.Play();

        yield return new WaitForSeconds(duration);

        moveSpeed = baseMoveSpeed;
        if (speedParticles != null) speedParticles.Stop();
        speedRoutine = null;
    }

    IEnumerator CoinMagnetRoutine(float radius, float duration)
    {
        MagnetRadius = radius;
        IsMagnetActive = true;

        if (magnetParticles == null)
            magnetParticles = CreateAuraParticles("MagnetAura", new Color(1f, 0.45f, 0.9f));
        magnetParticles.Play();

        yield return new WaitForSeconds(duration);

        IsMagnetActive = false;
        if (magnetParticles != null) magnetParticles.Stop();
        magnetRoutine = null;
    }

    ParticleSystem CreateAuraParticles(string objName, Color color)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.zero;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.45f;
        main.startSpeed = 1.5f;
        main.startSize = 0.2f;
        main.startColor = color;
        main.loop = true;
        main.playOnAwake = false;

        var emission = ps.emission;
        emission.rateOverTime = 20f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.5f;

        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        if (pr != null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (sh != null)
            {
                Material m = new Material(sh);
                m.color = color;
                pr.sharedMaterial = m;
            }
        }

        ps.Stop();
        return ps;
    }
}
