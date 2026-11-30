using System.Collections;
using UnityEngine;

/// <summary>
/// Locked barrier protecting the FinishZone until the player collects the level's key.
/// Animates smoothly upward when unlocked.
/// </summary>
public class LockedDoor : MonoBehaviour
{
    [Header("Door Animation")]
    public float openHeight = 3.5f;
    public float openDuration = 0.8f;

    public bool IsUnlocked { get; private set; }

    private Collider doorCollider;
    private Vector3 closedPosition;
    private Coroutine openRoutine;

    void Awake()
    {
        doorCollider = GetComponent<Collider>();
        closedPosition = transform.position;
    }

    /// <summary>Resets the door to locked state at a new FinishZone position.</summary>
    public void ResetAtPosition(Vector3 pos)
    {
        if (openRoutine != null) StopCoroutine(openRoutine);

        IsUnlocked = false;
        closedPosition = pos;
        transform.position = closedPosition;
        gameObject.SetActive(true);

        if (doorCollider == null) doorCollider = GetComponent<Collider>();
        if (doorCollider != null)
        {
            doorCollider.enabled = true;
            doorCollider.isTrigger = false;
        }
    }

    /// <summary>Unlocks the door and plays the smooth opening animation.</summary>
    public void Unlock()
    {
        if (IsUnlocked) return;
        IsUnlocked = true;

        if (doorCollider != null)
            doorCollider.enabled = false;

        openRoutine = StartCoroutine(OpenDoorRoutine());
    }

    IEnumerator OpenDoorRoutine()
    {
        Vector3 startPos = transform.position;
        Vector3 endPos = closedPosition + Vector3.up * openHeight;
        float elapsed = 0f;

        while (elapsed < openDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / openDuration));
            transform.position = Vector3.Lerp(startPos, endPos, t);
            yield return null;
        }

        gameObject.SetActive(false);
        openRoutine = null;
    }
}
