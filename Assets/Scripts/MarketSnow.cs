using UnityEngine;
using UnityEngine.Rendering;

public sealed class MarketSnow : MonoBehaviour
{
    [SerializeField] Material snow = null;
    [SerializeField, Range(500, 10000)] int count = 5200;
    const int Width = 40, Depth = 36, Height = 18, Cells = 5;
    readonly float[,] roofs = new float[Width * Cells, Depth * Cells];
    readonly System.Random random = new System.Random(812);
    Vector3[] centers, vertices;
    float[] sizes, speeds;
    Mesh flakes;
    Camera view;

    float Range(float max) => (float)random.NextDouble() * max;

    void Start()
    {
        view = Camera.main;
        foreach (var roof in FindObjectsByType<MeshRenderer>())
        {
            switch (roof.name)
            {
                case "Kiosk roof":
                case "Striped canvas":
                case "Front canvas roof":
                case "Rear canvas roof":
                case "Roof parapet":
                case "Painted entrance sign":
                    Cover(roof, .055f);
                    break;
                case "Concrete curb":
                case "Soil":
                case "Soil (1)":
                case "Soil (2)":
                    Cover(roof, .025f);
                    break;
            }
        }

        centers = new Vector3[count];
        vertices = new Vector3[count * 4];
        speeds = new float[count];
        sizes = new float[count];
        var normals = new Vector3[vertices.Length];
        var indices = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            centers[i] = new Vector3(Range(Width), Range(Height), Range(Depth));
            speeds[i] = 1.05f + Range(1.1f);
            sizes[i] = .009f + Range(.019f);
            int v = i * 4, k = i * 6;
            for (int j = 0; j < 4; j++) normals[v + j] = Vector3.up;
            indices[k] = indices[k + 3] = v;
            indices[k + 1] = v + 1;
            indices[k + 2] = indices[k + 4] = v + 2;
            indices[k + 5] = v + 3;
        }
        flakes = new Mesh { name = "Market snowfall" };
        flakes.MarkDynamic();
        flakes.vertices = vertices;
        flakes.normals = normals;
        flakes.triangles = indices;
        flakes.bounds = new Bounds(Vector3.up * 9, new Vector3(41, 19, 37));
        gameObject.AddComponent<MeshFilter>().sharedMesh = flakes;
        var renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = snow;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void Cover(MeshRenderer roof, float depth)
    {
        var cap = new GameObject("Snow cap");
        cap.transform.SetParent(roof.transform, false);
        float thickness = depth / roof.transform.lossyScale.y;
        cap.transform.localScale = new Vector3(1, thickness, 1);
        cap.transform.localPosition = Vector3.up * (.5f + thickness * .5f);
        cap.AddComponent<MeshFilter>().sharedMesh = roof.GetComponent<MeshFilter>().sharedMesh;
        cap.AddComponent<MeshRenderer>().sharedMaterial = snow;

        var bounds = roof.bounds;
        for (int x = 0; x < Width * Cells; x++)
        for (int z = 0; z < Depth * Cells; z++)
        {
            float wx = (x + .5f) / Cells - Width / 2f;
            float wz = (z + .5f) / Cells - Depth / 2f;
            if (wx >= bounds.min.x - .1f && wx <= bounds.max.x + .1f &&
                wz >= bounds.min.z - .1f && wz <= bounds.max.z + .1f)
                roofs[x,z] = Mathf.Max(roofs[x,z], bounds.max.y + depth);
        }
    }

    void LateUpdate()
    {
        if (!view) return;
        float dt = Time.deltaTime;
        var right = view.transform.right;
        var up = view.transform.up;
        var wind = .42f + .27f * Mathf.Sin(Time.time * .65f);
        var offset = new Vector3(Width / 2f, 0, Depth / 2f);
        for (int i = 0; i < count; i++)
        {
            var p = centers[i];
            p.x = Mathf.Repeat(p.x + wind * dt, Width);
            p.y -= speeds[i] * dt;
            p.z = Mathf.Repeat(p.z + .25f * dt, Depth);
            int x = Mathf.Min((int)(p.x * Cells), Width * Cells - 1);
            int z = Mathf.Min((int)(p.z * Cells), Depth * Cells - 1);
            if (p.y < .05f + roofs[x, z])
                p = new Vector3(Range(Width), Height, Range(Depth));
            centers[i] = p;
            p -= offset;
            var a = right * sizes[i];
            var b = up * sizes[i];
            int v = i * 4;
            vertices[v] = p - a;
            vertices[v + 1] = p + b;
            vertices[v + 2] = p + a;
            vertices[v + 3] = p - b;
        }
        flakes.SetVertices(vertices, 0, vertices.Length, MeshUpdateFlags.DontRecalculateBounds);
    }

    void OnDestroy()
    {
        if (flakes) Destroy(flakes);
    }
}
