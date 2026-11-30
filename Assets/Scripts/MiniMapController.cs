using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Simple top-down MiniMap rendered in the top-right corner of the HUD.
/// Shows the maze layout and the player's current position.
/// </summary>
public class MiniMapController : MonoBehaviour
{
    [Header("MiniMap Settings")]
    public Transform player;
    public float cameraHeight = 45f;
    public float orthoSize = 16f;
    public Vector2 mapSize = new Vector2(160f, 160f);

    private Camera miniMapCam;
    private RenderTexture renderTexture;
    private RawImage miniMapImage;
    private Transform playerMarker;

    void Start()
    {
        if (SceneManager.GetActiveScene().name == "MainMenu" || FindObjectOfType<MainMenu>() != null)
        {
            Destroy(gameObject);
            return;
        }

        if (player == null)
        {
            PlayerMovement pm = FindObjectOfType<PlayerMovement>();
            if (pm != null) player = pm.transform;
        }

        SetupMiniMapCamera();
        SetupMiniMapUI();
        SetupPlayerMarker();
    }

    void LateUpdate()
    {
        if (player == null || miniMapCam == null) return;

        // Follow player from directly above
        Vector3 camPos = player.position;
        camPos.y = cameraHeight;
        miniMapCam.transform.position = camPos;

        if (playerMarker != null)
        {
            playerMarker.position = new Vector3(player.position.x, 4f, player.position.z);
        }
    }

    void SetupMiniMapCamera()
    {
        renderTexture = new RenderTexture(256, 256, 16);
        renderTexture.Create();

        GameObject camGO = new GameObject("MiniMapCamera");
        camGO.transform.SetParent(transform, false);
        camGO.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        miniMapCam = camGO.AddComponent<Camera>();
        miniMapCam.orthographic = true;
        miniMapCam.orthographicSize = orthoSize;
        miniMapCam.targetTexture = renderTexture;
        miniMapCam.clearFlags = CameraClearFlags.SolidColor;
        miniMapCam.backgroundColor = new Color(0.08f, 0.08f, 0.12f, 1f);
        miniMapCam.depth = -10;
    }

    void SetupMiniMapUI()
    {
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        // Border background in top-right corner below TimerText
        GameObject borderGO = new GameObject("MiniMapPanel");
        borderGO.transform.SetParent(canvas.transform, false);
        RectTransform borderRect = borderGO.AddComponent<RectTransform>();
        borderRect.anchorMin = new Vector2(1f, 1f);
        borderRect.anchorMax = new Vector2(1f, 1f);
        borderRect.pivot = new Vector2(1f, 1f);
        borderRect.anchoredPosition = new Vector2(-20f, -75f);
        borderRect.sizeDelta = mapSize + new Vector2(8f, 8f);

        Image borderImg = borderGO.AddComponent<Image>();
        borderImg.color = new Color(1f, 1f, 1f, 0.7f);

        GameObject rawGO = new GameObject("MiniMapImage");
        rawGO.transform.SetParent(borderGO.transform, false);
        RectTransform rawRect = rawGO.AddComponent<RectTransform>();
        rawRect.anchorMin = Vector2.zero;
        rawRect.anchorMax = Vector2.one;
        rawRect.offsetMin = new Vector2(4f, 4f);
        rawRect.offsetMax = new Vector2(-4f, -4f);

        miniMapImage = rawGO.AddComponent<RawImage>();
        miniMapImage.texture = renderTexture;
    }

    void SetupPlayerMarker()
    {
        if (player == null) return;

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "MiniMapPlayerMarker";
        marker.transform.localScale = new Vector3(1.1f, 0.2f, 1.1f);

        Collider col = marker.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = marker.GetComponent<Renderer>();
        if (r != null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            if (sh != null)
            {
                Material m = new Material(sh);
                m.color = new Color(0.1f, 0.9f, 1f);
                r.sharedMaterial = m;
            }
        }

        playerMarker = marker.transform;
    }

    void OnDestroy()
    {
        if (renderTexture != null)
            renderTexture.Release();
    }
}
