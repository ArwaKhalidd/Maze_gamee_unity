using UnityEngine;

/// <summary>
/// Builds a clean, detailed 3D Spider-Man character model on the Player
/// with smooth capsule/sphere anatomy, iconic spider emblem, mask lenses & webbing,
/// web-shooters, and smooth running animation.
/// </summary>
public class SpiderManCharacter : MonoBehaviour
{
    [Header("Size & Animation")]
    public float modelScale = 2.25f;
    public float walkSwingSpeed = 10f;
    public float walkSwingAngle = 38f;
    public float turnSpeed = 14f;

    private Transform modelRoot;
    private Transform upperBodyPivot;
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
            Quaternion targetRot = Quaternion.LookRotation(horizontalVel.normalized, Vector3.up);
            modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, targetRot, turnSpeed * Time.deltaTime);

            walkCycle += Time.deltaTime * walkSwingSpeed * Mathf.Clamp(speed / 5f, 0.7f, 2.2f);
            float angle = Mathf.Sin(walkCycle) * walkSwingAngle;

            if (leftArmPivot != null)  leftArmPivot.localRotation  = Quaternion.Euler(angle, 0f, 8f);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Euler(-angle, 0f, -8f);
            if (leftLegPivot != null)  leftLegPivot.localRotation  = Quaternion.Euler(-angle, 0f, 0f);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Euler(angle, 0f, 0f);

            // Slight heroic forward lean while running
            if (upperBodyPivot != null)
                upperBodyPivot.localRotation = Quaternion.Slerp(upperBodyPivot.localRotation, Quaternion.Euler(8f, 0f, 0f), 10f * Time.deltaTime);

            float bob = Mathf.Abs(Mathf.Sin(walkCycle)) * 0.04f;
            modelRoot.localPosition = new Vector3(0f, -0.5f + bob, 0f);
        }
        else
        {
            walkCycle = 0f;
            Quaternion idleLeftArm  = Quaternion.Euler(0f, 0f, 10f);
            Quaternion idleRightArm = Quaternion.Euler(0f, 0f, -10f);

            if (leftArmPivot != null)  leftArmPivot.localRotation  = Quaternion.Slerp(leftArmPivot.localRotation,  idleLeftArm, 10f * Time.deltaTime);
            if (rightArmPivot != null) rightArmPivot.localRotation = Quaternion.Slerp(rightArmPivot.localRotation, idleRightArm, 10f * Time.deltaTime);
            if (leftLegPivot != null)  leftLegPivot.localRotation  = Quaternion.Slerp(leftLegPivot.localRotation,  Quaternion.identity, 10f * Time.deltaTime);
            if (rightLegPivot != null) rightLegPivot.localRotation = Quaternion.Slerp(rightLegPivot.localRotation, Quaternion.identity, 10f * Time.deltaTime);
            if (upperBodyPivot != null) upperBodyPivot.localRotation = Quaternion.Slerp(upperBodyPivot.localRotation, Quaternion.identity, 10f * Time.deltaTime);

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

        Material redMat   = CreateSuitMaterial(new Color(0.86f, 0.07f, 0.11f), 0.45f);
        Material blueMat  = CreateSuitMaterial(new Color(0.07f, 0.22f, 0.72f), 0.40f);
        Material blackMat = CreateSuitMaterial(new Color(0.05f, 0.05f, 0.07f), 0.30f);
        Material whiteMat = CreateSuitMaterial(new Color(0.97f, 0.98f, 1.00f), 0.65f);

        // ── Pelvis & Legs ────────────────────────────────────────────────────
        CreatePart("Pelvis", PrimitiveType.Sphere, modelRoot, new Vector3(0f, 0.48f, 0f), new Vector3(0.32f, 0.20f, 0.22f), blueMat);
        CreatePart("BeltTrim", PrimitiveType.Cylinder, modelRoot, new Vector3(0f, 0.54f, 0f), new Vector3(0.33f, 0.03f, 0.22f), redMat);

        leftLegPivot  = CreateLeg("LeftLeg",  new Vector3(-0.11f, 0.47f, 0f), blueMat, redMat);
        rightLegPivot = CreateLeg("RightLeg", new Vector3( 0.11f, 0.47f, 0f), blueMat, redMat);

        // ── Upper Body Pivot (Torso + Arms + Head) ───────────────────────────
        GameObject upperGO = new GameObject("UpperBody");
        upperGO.transform.SetParent(modelRoot, false);
        upperGO.transform.localPosition = new Vector3(0f, 0.55f, 0f);
        upperBodyPivot = upperGO.transform;

        // Athletic V-tapered torso: blue lower abs/sides + red chest/shoulders
        CreatePart("Abs", PrimitiveType.Capsule, upperBodyPivot, new Vector3(0f, 0.08f, 0f), new Vector3(0.29f, 0.14f, 0.20f), blueMat);
        CreatePart("SideRibL", PrimitiveType.Capsule, upperBodyPivot, new Vector3(-0.12f, 0.18f, 0f), new Vector3(0.14f, 0.14f, 0.19f), blueMat);
        CreatePart("SideRibR", PrimitiveType.Capsule, upperBodyPivot, new Vector3( 0.12f, 0.18f, 0f), new Vector3(0.14f, 0.14f, 0.19f), blueMat);

        CreatePart("Chest", PrimitiveType.Sphere, upperBodyPivot, new Vector3(0f, 0.23f, 0.01f), new Vector3(0.40f, 0.26f, 0.25f), redMat);
        CreatePart("ChestStripe", PrimitiveType.Capsule, upperBodyPivot, new Vector3(0f, 0.14f, 0.01f), new Vector3(0.22f, 0.16f, 0.23f), redMat);

        // Detailed Spider Emblem on Chest & Back
        BuildSpiderEmblem(upperBodyPivot, new Vector3(0f, 0.23f,  0.128f), Quaternion.identity, blackMat, 1f);
        BuildSpiderEmblem(upperBodyPivot, new Vector3(0f, 0.23f, -0.118f), Quaternion.Euler(0f, 180f, 0f), redMat, 1.15f);

        // Neck
        CreatePart("Neck", PrimitiveType.Cylinder, upperBodyPivot, new Vector3(0f, 0.37f, 0f), new Vector3(0.11f, 0.06f, 0.11f), redMat);

        // Arms
        leftArmPivot  = CreateArm("LeftArm",  new Vector3(-0.22f, 0.30f, 0f), redMat, blueMat, blackMat);
        rightArmPivot = CreateArm("RightArm", new Vector3( 0.22f, 0.30f, 0f), redMat, blueMat, blackMat);

        // ── Sculpted Head + Iconic Spider-Man Mask ───────────────────────────
        Transform head = CreatePart("Head", PrimitiveType.Sphere, upperBodyPivot, new Vector3(0f, 0.51f, 0.01f), new Vector3(0.25f, 0.28f, 0.26f), redMat);

        // Crisp mask webbing accent lines (vertical nose/forehead & brow)
        Transform webVert = CreatePart("MaskWebCenter", PrimitiveType.Cube, head, new Vector3(0f, 0.05f, 0.49f), new Vector3(0.025f, 0.65f, 0.03f), blackMat);
        webVert.localRotation = Quaternion.Euler(-8f, 0f, 0f);
        Transform webBrow = CreatePart("MaskWebBrow", PrimitiveType.Cube, head, new Vector3(0f, 0.18f, 0.47f), new Vector3(0.62f, 0.025f, 0.03f), blackMat);
        webBrow.localRotation = Quaternion.Euler(-12f, 0f, 0f);

        // Expressive Spider-Man Eyes (angled black frame + crisp white lens)
        CreateMaskEye(head, isRight: false, blackMat, whiteMat);
        CreateMaskEye(head, isRight: true,  blackMat, whiteMat);
    }

    void CreateMaskEye(Transform head, bool isRight, Material blackMat, Material whiteMat)
    {
        float side = isRight ? 1f : -1f;
        GameObject eyeRoot = new GameObject(isRight ? "RightEye" : "LeftEye");
        eyeRoot.transform.SetParent(head, false);
        eyeRoot.transform.localPosition = new Vector3(side * 0.20f, 0.05f, 0.42f);
        eyeRoot.transform.localRotation = Quaternion.Euler(-6f, side * 22f, side * 24f);

        // Outer black rim
        CreatePart("Rim", PrimitiveType.Sphere, eyeRoot.transform, Vector3.zero, new Vector3(0.32f, 0.19f, 0.09f), blackMat);
        // Inner white lens
        CreatePart("Lens", PrimitiveType.Sphere, eyeRoot.transform, new Vector3(0f, 0f, 0.025f), new Vector3(0.24f, 0.13f, 0.07f), whiteMat);
    }

    void BuildSpiderEmblem(Transform parent, Vector3 localPos, Quaternion localRot, Material mat, float scale)
    {
        GameObject emblem = new GameObject("SpiderEmblem");
        emblem.transform.SetParent(parent, false);
        emblem.transform.localPosition = localPos;
        emblem.transform.localRotation = localRot;
        emblem.transform.localScale = Vector3.one * scale;

        // Spider body
        CreatePart("Body", PrimitiveType.Sphere, emblem.transform, Vector3.zero, new Vector3(0.038f, 0.060f, 0.015f), mat);
        CreatePart("Head", PrimitiveType.Sphere, emblem.transform, new Vector3(0f, 0.035f, 0f), new Vector3(0.024f, 0.024f, 0.015f), mat);

        // 4 pairs of spider legs
        float[] legAngles = { 55f, 25f, -20f, -55f };
        float[] legY      = { 0.024f, 0.012f, -0.006f, -0.020f };

        for (int i = 0; i < legAngles.Length; i++)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Transform leg = CreatePart($"Leg_{i}_{s}", PrimitiveType.Cube, emblem.transform,
                    new Vector3(s * 0.036f, legY[i], 0f),
                    new Vector3(0.055f, 0.009f, 0.010f), mat);
                leg.localRotation = Quaternion.Euler(0f, 0f, s * legAngles[i]);
            }
        }
    }

    Transform CreateLeg(string name, Vector3 pivotLocalPos, Material blueMat, Material redMat)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(modelRoot, false);
        pivot.transform.localPosition = pivotLocalPos;

        CreatePart("Hip",   PrimitiveType.Sphere,  pivot.transform, new Vector3(0f, -0.02f, 0f), new Vector3(0.14f, 0.14f, 0.14f), blueMat);
        CreatePart("Thigh", PrimitiveType.Capsule, pivot.transform, new Vector3(0f, -0.13f, 0f), new Vector3(0.14f, 0.12f, 0.14f), blueMat);
        CreatePart("Knee",  PrimitiveType.Sphere,  pivot.transform, new Vector3(0f, -0.24f, 0f), new Vector3(0.12f, 0.12f, 0.12f), redMat);
        CreatePart("Boot",  PrimitiveType.Capsule, pivot.transform, new Vector3(0f, -0.34f, 0f), new Vector3(0.12f, 0.12f, 0.13f), redMat);
        CreatePart("Foot",  PrimitiveType.Capsule, pivot.transform, new Vector3(0f, -0.44f, 0.035f), new Vector3(0.12f, 0.08f, 0.16f), redMat).localRotation = Quaternion.Euler(90f, 0f, 0f);
        return pivot.transform;
    }

    Transform CreateArm(string name, Vector3 pivotLocalPos, Material redMat, Material blueMat, Material blackMat)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(upperBodyPivot, false);
        pivot.transform.localPosition = pivotLocalPos;

        CreatePart("Shoulder",   PrimitiveType.Sphere,  pivot.transform, Vector3.zero,                 new Vector3(0.13f, 0.13f, 0.13f), redMat);
        CreatePart("Bicep",      PrimitiveType.Capsule, pivot.transform, new Vector3(0f, -0.10f, 0f),  new Vector3(0.11f, 0.10f, 0.11f), redMat);
        CreatePart("Elbow",      PrimitiveType.Sphere,  pivot.transform, new Vector3(0f, -0.19f, 0f),  new Vector3(0.10f, 0.10f, 0.10f), blueMat);
        CreatePart("Forearm",    PrimitiveType.Capsule, pivot.transform, new Vector3(0f, -0.28f, 0f),  new Vector3(0.10f, 0.10f, 0.10f), blueMat);
        CreatePart("WebShooter", PrimitiveType.Cylinder,pivot.transform, new Vector3(0f, -0.34f, 0f),  new Vector3(0.11f, 0.018f,0.11f), blackMat);
        CreatePart("Glove",      PrimitiveType.Sphere,  pivot.transform, new Vector3(0f, -0.40f, 0f),  new Vector3(0.11f, 0.12f, 0.11f), redMat);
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

    Material CreateSuitMaterial(Color color, float smoothness)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(sh);
        mat.color = color;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
        return mat;
    }
}
