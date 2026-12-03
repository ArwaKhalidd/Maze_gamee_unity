using UnityEngine;

/// <summary>
/// Collectible Power-Up item: Speed Boost (5s) or Coin Magnet (10s).
/// </summary>
public class PowerUp : MonoBehaviour
{
    public enum PowerUpType
    {
        SpeedBoost,
        CoinMagnet
    }

    [Header("Power-Up Settings")]
    public PowerUpType powerUpType = PowerUpType.SpeedBoost;
    public float speedMultiplier = 1.65f;
    public float speedDuration = 5f;
    public float magnetRadius = 8f;
    public float magnetDuration = 10f;
    public float rotateSpeed = 100f;

    private bool collected = false;

    void Awake()
    {
        SphereCollider triggerCol = gameObject.AddComponent<SphereCollider>();
        triggerCol.isTrigger = true;
        triggerCol.radius = 1.6f;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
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

        PlayerMovement player = hitObject.GetComponent<PlayerMovement>();
        if (player == null && !hitObject.CompareTag("Player")) return;
        if (player == null) player = FindObjectOfType<PlayerMovement>();

        collected = true;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayPowerUpSound();

        if (powerUpType == PowerUpType.SpeedBoost)
        {
            if (player != null)
                player.ActivateSpeedBoost(speedMultiplier, speedDuration);

            if (UIManager.Instance != null)
                UIManager.Instance.ShowMessage("Speed Boost!", 2f);
        }
        else if (powerUpType == PowerUpType.CoinMagnet)
        {
            if (player != null)
                player.ActivateCoinMagnet(magnetRadius, magnetDuration);

            if (UIManager.Instance != null)
                UIManager.Instance.ShowMessage("Coin Magnet Activated!", 2f);
        }

        Destroy(gameObject);
    }
}
