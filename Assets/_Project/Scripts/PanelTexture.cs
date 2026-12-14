using UnityEngine;

// Unity stretches one picture over each side of a cube, so a long wall
// would get very wide panels. This measures the sides in meters instead,
// so the panels are the same size on every block.
public static class PanelTexture
{
    public static void Fit(GameObject block)
    {
        Mesh mesh = block.GetComponent<MeshFilter>().mesh;
        Vector3[] points = mesh.vertices;
        Vector3[] normals = mesh.normals;
        Vector2[] uvs = new Vector2[points.Length];

        for (int i = 0; i < points.Length; i++)
        {
            Vector3 meters = block.transform.TransformPoint(points[i]);

            if (Mathf.Abs(normals[i].y) > 0.5f)
                uvs[i] = new Vector2(meters.z, meters.x);   // top and bottom
            else if (Mathf.Abs(normals[i].x) > 0.5f)
                uvs[i] = new Vector2(meters.z, meters.y);   // left and right
            else
                uvs[i] = new Vector2(meters.x, meters.y);   // front and back
        }

        mesh.uv = uvs;
        mesh.RecalculateTangents();
    }
}
