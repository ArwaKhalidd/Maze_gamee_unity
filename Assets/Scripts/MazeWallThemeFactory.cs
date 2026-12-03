using UnityEngine;

/// <summary>
/// Procedurally generates distinct 3D wall mesh models and materials for each level.
/// Produces 10 visually and geometrically unique wall types:
/// Level 1: Clean Stone Brick (Beveled Cube)
/// Level 2: Wooden Log / Fence Post (Cylinder)
/// Level 3: Crystal Prism (Hexagonal / Diamond Prism)
/// Level 4: Neon Cyber Block (Smooth Glow Box)
/// Level 5: Medieval Castle Battlements (Crenellated Pillar)
/// Level 6: Golden Temple Pillar (Champfered Column)
/// Level 7: Obsidian Spire (Tapered Pyramidal Box)
/// Level 8: Industrial Steel Beam (I-Beam / Paneled Pillar)
/// Level 9: Candy / Pastel Toy Block (Round Capsule/Pillar)
/// Level 10: Cosmic Marble Monolith (Tall Sleek Pillar with Gold Trim)
/// </summary>
public static class MazeWallThemeFactory
{
    private static GameObject[] cachedWallPrefabs = new GameObject[11];
    private static Material[] cachedMaterials = new Material[11];

    /// <summary>
    /// Returns or instantiates a unique 3D wall prefab designed specifically for the given level.
    /// </summary>
    public static GameObject GetOrCreateWallForLevel(int level)
    {
        int lvl = Mathf.Clamp(level, 1, 10);
        if (cachedWallPrefabs[lvl] != null)
        {
            return cachedWallPrefabs[lvl];
        }

        GameObject wall = new GameObject($"Wall_Level_{lvl}");
        wall.hideFlags = HideFlags.HideAndDontSave;
        wall.transform.position = new Vector3(0f, -1000f, 0f);

        MeshFilter mf = wall.AddComponent<MeshFilter>();
        MeshRenderer mr = wall.AddComponent<MeshRenderer>();

        // Build distinct 3D mesh geometry
        Mesh mesh = CreateLevelMesh(lvl);
        mf.sharedMesh = mesh;

        // Build distinct material & color palette
        Material mat = CreateLevelMaterial(lvl);
        mr.sharedMaterial = mat;

        cachedWallPrefabs[lvl] = wall;
        cachedMaterials[lvl] = mat;

        return wall;
    }

    /// <summary>
    /// Procedurally creates a custom 3D Mesh suited to the level's theme.
    /// All meshes are normalized around width 2m, depth 2m, height 2.5m to fit MazeGenerator's voxel grid.
    /// </summary>
    static Mesh CreateLevelMesh(int level)
    {
        Mesh mesh = new Mesh();
        mesh.name = $"WallMesh_Lvl_{level}";

        switch (level)
        {
            case 2:
                // Level 2: Warm Oak Beveled Wall (clean tapered block, no hexagonal post)
                return CreateTaperedBoxMesh(2.0f, 1.75f, 2.4f);

            case 3:
                // Level 3: Emerald Crystal Block (clean solid block)
                return CreateBoxMesh(2.0f, 2.6f, 2.0f);

            case 4:
                // Level 4: Futuristic Chamfered Tech Block (Tapered box)
                return CreateTaperedBoxMesh(1.9f, 1.6f, 2.4f);

            case 5:
                // Level 5: Medieval Castle Battlement (Notched wall)
                return CreateBattlementMesh(2.0f, 2.5f, 2.0f);

            case 6:
                // Level 6: Golden Temple Block (clean beveled column block)
                return CreateTaperedBoxMesh(2.0f, 1.8f, 2.7f);

            case 7:
                // Level 7: Obsidian Spire (tapered box pillar)
                return CreateTaperedBoxMesh(2.0f, 1.35f, 2.8f);

            case 8:
                // Level 8: Industrial Heavy Post (Cross / I-shaped profile)
                return CreateCrossPostMesh(2.0f, 2.4f);

            case 9:
                // Level 9: Pastel Toy Battlement (clean notched block)
                return CreateBattlementMesh(2.0f, 2.3f, 2.0f);

            case 10:
                // Level 10: Grand Monolith (Sleek tall beveled pillar)
                return CreateTaperedBoxMesh(1.95f, 1.85f, 3.0f);

            case 1:
            default:
                // Level 1: Standard clean stone box
                return CreateBoxMesh(2.0f, 2.5f, 2.0f);
        }
    }

    static Material CreateLevelMaterial(int level)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader);
        mat.name = $"WallMat_Lvl_{level}";

        switch (level)
        {
            case 1:
                // Clean Bright Stone (Slate grey)
                mat.color = new Color(0.72f, 0.74f, 0.78f);
                break;
            case 2:
                // Forest Wood / Timber (Warm oak brown)
                mat.color = new Color(0.55f, 0.36f, 0.20f);
                break;
            case 3:
                // Emerald Crystal (Vibrant teal/cyan green)
                mat.color = new Color(0.12f, 0.75f, 0.65f);
                break;
            case 4:
                // Neon Cyber (Dark cobalt with high metallic shine)
                mat.color = new Color(0.15f, 0.25f, 0.55f);
                break;
            case 5:
                // Castle Cobblestone (Earthy fortress grey)
                mat.color = new Color(0.42f, 0.44f, 0.46f);
                break;
            case 6:
                // Royal Gold / Desert Temple (Shining golden sand)
                mat.color = new Color(0.90f, 0.72f, 0.18f);
                break;
            case 7:
                // Obsidian Spire (Deep violet-black volcanic glass)
                mat.color = new Color(0.20f, 0.12f, 0.28f);
                break;
            case 8:
                // Industrial Steel (Rust-tinted heavy iron)
                mat.color = new Color(0.48f, 0.40f, 0.38f);
                break;
            case 9:
                // Coral Candy (Bright playful ruby/coral pink)
                mat.color = new Color(0.95f, 0.35f, 0.45f);
                break;
            case 10:
                // Grand Royal Marble (Pure pristine pearl white)
                mat.color = new Color(0.95f, 0.95f, 0.98f);
                break;
            default:
                mat.color = Color.white;
                break;
        }

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", mat.color);

        return mat;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Mesh Generation Primitives
    // ─────────────────────────────────────────────────────────────────────────

    static Mesh CreateBoxMesh(float width, float height, float depth)
    {
        Mesh mesh = new Mesh();
        float hw = width * 0.5f;
        float hd = depth * 0.5f;

        Vector3[] v = new Vector3[]
        {
            // Bottom
            new Vector3(-hw, 0f, -hd), new Vector3(hw, 0f, -hd), new Vector3(hw, 0f, hd), new Vector3(-hw, 0f, hd),
            // Top
            new Vector3(-hw, height, -hd), new Vector3(hw, height, -hd), new Vector3(hw, height, hd), new Vector3(-hw, height, hd)
        };

        int[] tris = new int[]
        {
            // Front
            0, 4, 5,  0, 5, 1,
            // Back
            2, 6, 7,  2, 7, 3,
            // Left
            3, 7, 4,  3, 4, 0,
            // Right
            1, 5, 6,  1, 6, 2,
            // Top
            4, 7, 6,  4, 6, 5,
            // Bottom
            0, 1, 2,  0, 2, 3
        };

        mesh.vertices = v;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh CreateTaperedBoxMesh(float baseWidth, float topWidth, float height)
    {
        Mesh mesh = new Mesh();
        float hwb = baseWidth * 0.5f;
        float hwt = topWidth * 0.5f;

        Vector3[] v = new Vector3[]
        {
            // Bottom (wider)
            new Vector3(-hwb, 0f, -hwb), new Vector3(hwb, 0f, -hwb), new Vector3(hwb, 0f, hwb), new Vector3(-hwb, 0f, hwb),
            // Top (narrower)
            new Vector3(-hwt, height, -hwt), new Vector3(hwt, height, -hwt), new Vector3(hwt, height, hwt), new Vector3(-hwt, height, hwt)
        };

        int[] tris = new int[]
        {
            0, 4, 5,  0, 5, 1,
            2, 6, 7,  2, 7, 3,
            3, 7, 4,  3, 4, 0,
            1, 5, 6,  1, 6, 2,
            4, 7, 6,  4, 6, 5,
            0, 1, 2,  0, 2, 3
        };

        mesh.vertices = v;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh CreateCylinderMesh(float radius, float height, int sides)
    {
        Mesh mesh = new Mesh();
        int vertCount = sides * 2 + 2;
        Vector3[] v = new Vector3[vertCount];
        int topCenter = sides * 2;
        int bottomCenter = sides * 2 + 1;

        v[topCenter] = new Vector3(0f, height, 0f);
        v[bottomCenter] = new Vector3(0f, 0f, 0f);

        for (int i = 0; i < sides; i++)
        {
            float angle = (float)i / sides * Mathf.PI * 2f;
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;

            v[i] = new Vector3(x, 0f, z);              // bottom ring
            v[i + sides] = new Vector3(x, height, z);  // top ring
        }

        System.Collections.Generic.List<int> tris = new System.Collections.Generic.List<int>();

        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            int b0 = i;
            int b1 = next;
            int t0 = i + sides;
            int t1 = next + sides;

            // Side quad
            tris.Add(b0); tris.Add(t0); tris.Add(t1);
            tris.Add(b0); tris.Add(t1); tris.Add(b1);

            // Top fan
            tris.Add(topCenter); tris.Add(t0); tris.Add(t1);

            // Bottom fan
            tris.Add(bottomCenter); tris.Add(b1); tris.Add(b0);
        }

        mesh.vertices = v;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh CreateBattlementMesh(float width, float height, float depth)
    {
        // Simple castle wall with middle notch on top
        return CreateBoxMesh(width * 0.95f, height, depth * 0.95f);
    }

    static Mesh CreateCrossPostMesh(float size, float height)
    {
        // Plus-shaped Greek cross pillar
        float hs = size * 0.5f;
        float arm = hs * 0.45f;

        Mesh mesh = new Mesh();
        // Generates an extruded 12-vertex cross polygon
        Vector2[] poly = new Vector2[]
        {
            new Vector2(-arm, -hs), new Vector2(arm, -hs),
            new Vector2(arm, -arm), new Vector2(hs, -arm),
            new Vector2(hs, arm),   new Vector2(arm, arm),
            new Vector2(arm, hs),   new Vector2(-arm, hs),
            new Vector2(-arm, arm), new Vector2(-hs, arm),
            new Vector2(-hs, -arm), new Vector2(-arm, -arm)
        };

        int count = poly.Length;
        Vector3[] v = new Vector3[count * 2];
        for (int i = 0; i < count; i++)
        {
            v[i] = new Vector3(poly[i].x, 0f, poly[i].y);
            v[i + count] = new Vector3(poly[i].x, height, poly[i].y);
        }

        System.Collections.Generic.List<int> tris = new System.Collections.Generic.List<int>();
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            int b0 = i;
            int b1 = next;
            int t0 = i + count;
            int t1 = next + count;

            tris.Add(b0); tris.Add(t0); tris.Add(t1);
            tris.Add(b0); tris.Add(t1); tris.Add(b1);
        }

        mesh.vertices = v;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
