using UnityEngine;

public class Render
{

    public Render(Mesh mesh, Material material, Matrix4x4 matrix)
    {
        this.mesh = mesh;
        this.material = material;
        this.matrix = matrix;
    }

    private Mesh mesh;
    public Mesh Mesh
    {
        get => mesh;
        set
        {
            if (mesh != null) Object.DestroyImmediate(mesh);
            mesh = value;
        }
    }

    private Material material;
    public Material Material
    {
        get => material;
        set
        {
            if (material != null) Object.DestroyImmediate(material);
            material = value;
        }
    }

    private Matrix4x4 matrix = Matrix4x4.identity;
    public Matrix4x4 Matrix
    {
        get => matrix;
        set => matrix = value;
    }

    public void Destroy()
    {
        if (Mesh != null) Object.DestroyImmediate(mesh);
        if (Material != null) Object.DestroyImmediate(material);
    }
}