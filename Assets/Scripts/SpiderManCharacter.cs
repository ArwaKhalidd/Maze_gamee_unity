using UnityEngine;

/// <summary>
/// Builds a stylized 3D Spider-Man character model on the Player,
/// freezes Rigidbody tumbling, faces the movement direction, and animates walking/running.
/// </summary>
public class SpiderManCharacter : MonoBehaviour
{
    [Header("Size & Animation")]
    public float modelScale = 1.85f;
    public float walkSwingSpeed = 10f;
    public float walkSwingAngle = 35f;
    public float turnSpeed = 14f;

    private Transform modelRoot;
    private Transform leftArmPivot;
    private Transform rightArmPivot;
    private Transform leftLegPivot;
    private Transform rightLegPivot;
    private Rigidbody rb;
    private float walkCycle;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            transform.rotation = Quaternion.identity;
        }

        // Hide the default sphere mesh so Spider-Man is visible instead
        MeshRenderer rootRenderer = GetComponent<MeshRenderer>();
        if (rootRenderer != null)
            rootRenderer.enabled = false;

        BuildSpiderManModel();
    }

    void Update()
    {
        if (modelRoot == null) return;

        Vector3 horizontalVel = rb != null
            ? new Vector3(rb.velocity.x, 0f, rb.velocity.z)
            : Vector3.zero;

        float speed = horizontalVel.magnitude;

        if (speed > 0.2f)
        {
            // Face movement direction smoothly
            Quaternion targetRot = Quaternion.LookRotation(horizontalVel.normalized, Vector3.up);
            modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, targetRot, turnSpeed * Time.deltaTime);

            // Swing arms and legs
            walkCycle += Time.deltaTime * walkSwingSpeed * Mathf.Clamp(speed / 5f, 0.6f, 2f);
            float angle = Mathf.Sin(walkCycle) * walkSwingAngle;

            if (leftArmPivot != null)  leftArmPivot.localRotation  = Quaternion.Euler(angle, 0f, 0f);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(-angle, 0f, 0f);
            if (leftLegPivot != null)  leftLegPivot.localRotation  = Quaternion.Euler(-angle, 0f, 0f);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Euler(angle, 0f, 0f);

            // Subtle running bounce
            float bob = Mathf.Abs(Mathf.Sin(walkCycle)) * 0.05f;
            modelRoot.localPosition = new Vector3(0f, -0.5f + bob, 0f);
        }
        else
        {
            // Smoothly return to idle pose
            walkCycle = 0f;
            if (leftArmPivot != null)  leftArmPivot.localRotation  = Quaternion.Slerp(leftArmPivot.localRotation,  Quaternion.identity, 10f * Time.deltaTime);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, Quaternion.identity, 10f * Time.deltaTime);
            if (leftLegPivot != null)  leftLegPivot.localRotation  = Quaternion.Slerp(leftLegPivot.localRotation,  Quaternion.identity, 10f * Time.deltaTime);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.identity, 10f * Time.deltaTime);
            modelRoot.localPosition = new Vector3(0f, -0.5f, 0f);
        }
    }

    void BuildSpiderManModel()
    {
        Transform existing = transform.Find("SpiderManModel");
        if (existing != null) Destroy(existing.gameObject);

        GameObject root = new GameObject("SpiderManModel");
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        root.transform.localScale = Vector3.one * modelScale;
        modelRoot = root.transform;

        Material redMat   = CreateSuitMaterial(new Color(0.85f, 0.08f, 0.10f));
        Material blueMat  = CreateSuitMaterial(new Color(0.08f, 0.22f, 0.68f));
        Material blackMat = CreateSuitMaterial(new Color(0.06f, 0.06f, 0.08f));
        Material whiteMat = CreateSuitMaterial(new Color(0.96f, 0.97f, 1.00f));

        // ── Legs ─────────────────────────────────────────────────────────────
        leftLegPivot  = CreateLeg("LeftLeg",  new Vector3(-0.13f, 0.44f, 0f), blueMat, redMat);
        rightLegPivot = CreateLeg("RightLeg", new Vector3( 0.13f, 0.44f, 0f), blueMat, redMat);

        // ── Torso (Blue waist + Red chest + Black spider emblem) ─────────────
        CreatePart("Waist", PrimitiveType.Cube, modelRoot, new Vector3(0f, 0.54f, 0f), new Vector3(0.36f, 0.20f, 0.22f), blueMat);
        CreatePart("Chest", PrimitiveType.Cube, modelRoot, new Vector3(0f, 0.76f, 0f), new Vector3(0.42f, 0.28f, 0.24f), redMat);

        // Spider emblem on chest & back
        CreatePart("SpiderEmblemFront", PrimitiveType.Cube, modelRoot, new Vector3(0f, 0.76f,  0.125f), new Vector3(0.11f, 0.13f, 0.02f), blackMat);
        CreatePart("SpiderEmblemBack",  PrimitiveType.Cube, modelRoot, new Vector3(0f, 0.76f, -0.125f), new Vector3(0.11f, 0.13f, 0.02f), blackMat);

        // ── Arms ─────────────────────────────────────────────────────────────
        leftArmPivot  = CreateArm("LeftArm",  new Vector3(-0.28f, 0.86f, 0f), redMat, blueMat);
        rightArmPivot = CreateArm("RightArm", new Vector3( 0.28f, 0.86f, 0f), redMat, blueMat);

        // ── Head + Spider-Man Mask Lenses ────────────────────────────────────
        Transform head = CreatePart("Head", PrimitiveType.Sphere, modelRoot, new Vector3(0f, 1.07f, 0f), new Vector3(0.32f, 0.34f, 0.32f), redMat);

        // Left Eye (black outline + white lens)
        Transform leftEyeOut = CreatePart("LeftEyeOutline", PrimitiveType.Cube, head, new Vector3(-0.22f, 0.06f, 0.43f), new Vector3(0.28f, 0.18f, 0.08f), blackMat);
        leftEyeOut.localRotation = Quaternion.Euler(0f, -15f, -18f);
        CreatePart("LeftEyeWhite", PrimitiveType.Cube, leftEyeOut, new Vector3(0f, 0f, 0.18f), new Vector3(0.76f, 0.70f, 0.90f), whiteMat);

        // Right Eye (black outline + white lens)
        Transform rightEyeOut = CreatePart("RightEyeOutline", PrimitiveType.Cube, head, new Vector3(0.22f, 0.06f, 0.43f), new Vector3(0.28f, 0.18f, 0.08f), blackMat);
        rightEyeOut.localRotation = Quaternion.Euler(0f, 15f, 18f);
        CreatePart("RightEyeWhite", PrimitiveType.Cube, rightEyeOut, new Vector3(0f, 0f, 0.18f), new Vector3(0.76f, 0.70f, 0.90f), whiteMat);
    }

    Transform CreateLeg(string name, Vector3 pivotLocalPos, Material thighMat, Material bootMat)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(modelRoot, false);
        pivot.transform.localPosition = pivotLocalPos;

        CreatePart("Thigh", PrimitiveType.Cube, pivot.transform, new Vector3(0f, -0.11f, 0f), new Vector3(0.15f, 0.22f, 0.16f), thighMat);
        CreatePart("Boot",  PrimitiveType.Cube, pivot.transform, new Vector3(0f, -0.32f, 0.02f), new Vector3(0.15f, 0.22f, 0.20f), bootMat);
        return pivot.transform;
    }

    Transform CreateArm(string name, Vector3 pivotLocalPos, Material upperMat, Material forearmMat)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(modelRoot, false);
        pivot.transform.localPosition = pivotLocalPos;

        CreatePart("UpperArm", PrimitiveType.Cube, pivot.transform, new Vector3(0f, -0.10f, 0f), new Vector3(0.13f, 0.20f, 0.14f), upperMat);
        CreatePart("Forearm",  PrimitiveType.Cube, pivot.transform, new Vector3(0f, -0.28f, 0f), new Vector3(0.12f, 0.18f, 0.13f), forearmMat);
        CreatePart("Glove",    PrimitiveType.Sphere, pivot.transform, new Vector3(0f, -0.39f, 0f), new Vector3(0.12f, 0.12f, 0.12f), upperMat);
        return pivot.transform;
    }

    Transform CreatePart(string partName, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = partName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;

        Collider col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Renderer r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;

        return go.transform;
    }

    Material CreateSuitMaterial(Color color)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(sh);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        return mat;
    }
}
