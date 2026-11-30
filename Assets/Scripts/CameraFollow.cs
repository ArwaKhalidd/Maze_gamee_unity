using System.Collections;
using UnityEngine;

/// <summary>
/// Smooth follow camera with an optional cinematic intro sequence.
/// 
/// Sequence on Start:
/// 1. High-angle overview showing the entire maze for overviewDuration seconds.
/// 2. Smoothly interpolates (Lerp) towards the player at transitionSpeed.
/// 3. Once close, enables player movement and smoothly follows the player.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Target to follow (usually the Player).")]
    public Transform target;

    [Header("Follow Settings")]
    [Tooltip("Camera offset from the target during normal gameplay.")]
    public Vector3 offset = new Vector3(0f, 10f, -6f);
    [Tooltip("Smooth follow speed during normal gameplay.")]
    public float smoothSpeed = 8f;
    [Tooltip("Whether the camera continuously looks at the target.")]
    public bool lookAtTarget = true;

    [Header("Cinematic Intro")]
    [Tooltip("Enable or disable the cinematic intro sequence at the start of the scene.")]
    public bool playIntro = true;
    [Tooltip("How long (in seconds) the camera stays high showing the full maze.")]
    public float overviewDuration = 1.8f;
    [Tooltip("Speed multiplier for the camera flight down to the player.")]
    public float transitionSpeed = 1.8f;
    [Tooltip("Height of the camera during the overview shot.")]
    public float overviewHeight = 22f;
    [Tooltip("Backward offset of the camera during the overview shot.")]
    public float overviewBackOffset = 8f;

    /// <summary>
    /// True while the intro sequence is playing.
    /// </summary>
    public bool IsIntroPlaying { get; private set; }

    private PlayerMovement playerMovement;

    void Start()
    {
        if (playIntro)
        {
            StartCoroutine(CinematicIntroRoutine());
        }
        else
        {
            SnapToFollowPosition();
        }
    }

    void LateUpdate()
    {
        if (IsIntroPlaying)
        {
            return;
        }

        if (target == null)
        {
            return;
        }

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        if (lookAtTarget)
        {
            transform.LookAt(target);
        }
    }

    /// <summary>
    /// Coroutine that handles the cinematic intro camera sequence.
    /// </summary>
    IEnumerator CinematicIntroRoutine()
    {
        IsIntroPlaying = true;

        // 1. Find and disable player movement during intro
        if (target != null)
        {
            playerMovement = target.GetComponent<PlayerMovement>();
            if (playerMovement != null)
            {
                playerMovement.enabled = false;
            }
        }

        // 2. Position camera high above to see the entire maze
        Vector3 targetPos = target != null ? target.position : Vector3.zero;
        Vector3 highPosition = new Vector3(targetPos.x, overviewHeight, targetPos.z - overviewBackOffset);
        transform.position = highPosition;

        Vector3 lookPoint = target != null ? targetPos : Vector3.zero;
        transform.LookAt(lookPoint);

        // 3. Hold high view for overviewDuration
        yield return new WaitForSeconds(overviewDuration);

        // 4. Smoothly interpolate from high overview to normal follow position
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        float elapsed = 0f;

        // Transition duration calculated from transitionSpeed
        float travelDuration = Mathf.Max(0.5f, 3.5f / Mathf.Max(0.1f, transitionSpeed));

        while (elapsed < travelDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / travelDuration);

            // Smooth ease in and ease out curve
            float smoothT = Mathf.SmoothStep(0f, 1f, t);

            Vector3 currentDesiredPos = (target != null ? target.position : Vector3.zero) + offset;
            transform.position = Vector3.Lerp(startPos, currentDesiredPos, smoothT);

            if (lookAtTarget && target != null)
            {
                Quaternion targetRot = Quaternion.LookRotation(target.position - transform.position);
                transform.rotation = Quaternion.Slerp(startRot, targetRot, smoothT);
            }

            yield return null;
        }

        // 5. Intro finished: Enable player movement and switch to normal follow
        IsIntroPlaying = false;

        if (playerMovement != null)
        {
            playerMovement.enabled = true;
        }

        // Start gameplay timer and level time tracking now that gameplay has begun
        Timer timer = FindObjectOfType<Timer>();
        if (timer != null)
        {
            timer.StartTimer();
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.ResetLevelStats();
        }

        Debug.Log("[CameraFollow] Cinematic intro completed. Gameplay started!");
    }

    /// <summary>
    /// Instantly snaps the camera to the normal follow position (used when playIntro is false).
    /// </summary>
    public void SnapToFollowPosition()
    {
        if (target != null)
        {
            transform.position = target.position + offset;
            if (lookAtTarget)
            {
                transform.LookAt(target);
            }
        }
    }
}
