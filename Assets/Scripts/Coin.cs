using UnityEngine;

/// <summary>
/// Collectible coin that rotates in place, increases score when touched by the player,
/// and destroys itself after pickup.
/// Requires a Collider with "Is Trigger" enabled.
/// </summary>
public class Coin : MonoBehaviour
{
    [Header("Coin Settings")]
    [Tooltip("Rotation speed in degrees per second.")]
    public float rotateSpeed = 90f;

    [Tooltip("How many points this coin awards when collected.")]
    public int scoreValue = 1;

    private bool collected = false;

    void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        if (other.CompareTag("Player") || other.GetComponent<PlayerMovement>() != null)
        {
            collected = true;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.AddScore(scoreValue);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCoinSound();
            }

            Destroy(gameObject);
        }
    }
}
