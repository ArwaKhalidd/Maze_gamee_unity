using UnityEngine;

/// <summary>
/// Collectible Key item. Only one key spawns per level.
/// Collecting it unlocks the LockedDoor so the player can reach the FinishZone.
/// </summary>
public class KeyItem : MonoBehaviour
{
    public float rotateSpeed = 120f;
    public float bobAmplitude = 0.15f;
    public float bobSpeed = 3f;

    private Vector3 startPos;
    private bool collected = false;

    void Awake()
    {
        // Ensure a generous trigger collider so the key is collected immediately on touch
        SphereCollider triggerCol = gameObject.AddComponent<SphereCollider>();
        triggerCol.isTrigger = true;
        triggerCol.radius = 1.6f;
    }

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        float yOffset = Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        transform.position = startPos + Vector3.up * yOffset;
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
        if (!hitObject.CompareTag("Player") && hitObject.GetComponent<PlayerMovement>() == null) return;

        collected = true;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayKeySound();

        if (UIManager.Instance != null)
            UIManager.Instance.ShowMessage("Key Collected! Door Unlocked!", 2.5f);

        LockedDoor door = FindObjectOfType<LockedDoor>(true);
        if (door != null)
            door.Unlock();

        Destroy(gameObject);
    }
}
