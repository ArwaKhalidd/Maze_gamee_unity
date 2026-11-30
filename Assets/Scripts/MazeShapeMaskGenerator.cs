using UnityEngine;

/// <summary>
/// Procedurally generates binary Texture2D masks for shapes not natively supported by MazeGenerator.
/// White pixels (> 0.5) = active maze cells; Black pixels = outside cells.
/// Reuses the MazeGenerator package's MazeShape.CustomMask feature without touching package code.
/// </summary>
public static class MazeShapeMaskGenerator
{
    public static Texture2D CreateShapeMask(string shapeType, int resolution = 64)
    {
        Texture2D texture = new Texture2D(resolution, resolution, TextureFormat.RGB24, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] colors = new Color[resolution * resolution];
        float half = (resolution - 1) * 0.5f;

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                // Normalized coordinates from -1 to 1 with (0,0) at center
                float nx = (x - half) / half;
                float ny = (y - half) / half;

                bool inside = false;

                switch (shapeType.ToLowerInvariant())
                {
                    case "triangle":
                        // Upward-pointing equilateral triangle
                        inside = (ny >= -0.7f) && (Mathf.Abs(nx) <= (0.8f - ny) * 0.65f);
                        break;

                    case "hexagon":
                        // Regular hexagon (flat-top or pointy-top)
                        float hx = Mathf.Abs(nx);
                        float hy = Mathf.Abs(ny);
                        inside = (hx <= 0.85f) && (hy <= 0.85f) && (hx * 0.5f + hy * 0.866f <= 0.85f);
                        break;

                    case "diamond":
                        // Diamond / Rhombus shape: |x| + |y| <= 1
                        inside = (Mathf.Abs(nx) + Mathf.Abs(ny)) <= 0.95f;
                        break;

                    case "spiral":
                        // S-shape / serpentine maze layout
                        float angle = Mathf.Atan2(ny, nx);
                        float r = Mathf.Sqrt(nx * nx + ny * ny);
                        if (r <= 0.95f)
                        {
                            // Spiral ribbon formula
                            float spiralPhase = (angle / (2f * Mathf.PI) + 1f) % 1f;
                            float distFromArm = Mathf.Abs((r * 2.5f - spiralPhase) % 1f - 0.5f);
                            inside = distFromArm < 0.35f || r < 0.25f;
                        }
                        break;

                    case "cross":
                        // Greek cross (+ shape)
                        float armWidth = 0.42f;
                        inside = (Mathf.Abs(nx) <= 0.9f && Mathf.Abs(ny) <= armWidth) ||
                                 (Mathf.Abs(ny) <= 0.9f && Mathf.Abs(nx) <= armWidth);
                        break;

                    case "complex":
                        // Donut / ring with central island connected by bridges
                        float rad = Mathf.Sqrt(nx * nx + ny * ny);
                        inside = (rad <= 0.95f && rad >= 0.45f) || (rad <= 0.28f) ||
                                 (Mathf.Abs(nx) <= 0.22f && rad <= 0.95f) ||
                                 (Mathf.Abs(ny) <= 0.22f && rad <= 0.95f);
                        break;

                    default:
                        // Fallback: full square
                        inside = true;
                        break;
                }

                colors[y * resolution + x] = inside ? Color.white : Color.black;
            }
        }

        texture.SetPixels(colors);
        texture.Apply();
        return texture;
    }
}
