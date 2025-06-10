using System.Collections.Generic;
using UnityEngine;

namespace ToyBox3D
{
    public class Render
    {
        public Mesh Mesh { get; }
        public Material Material { get; }
        public Matrix4x4 Matrix { get; set; }

        public Render(Mesh mesh, Material material, Matrix4x4 matrix)
        {
            Mesh = mesh;
            Material = material;
            Matrix = matrix;
        }

        public void Draw(Camera viewport, Matrix4x4 basis)
        {
            var renderParams = new RenderParams(Material)
            {
                camera = viewport
            };

            Matrix4x4 orientation = basis * Matrix;
            Graphics.RenderMesh(renderParams, Mesh, 0, orientation);
        }

        public void Destroy()
        {
            if (Mesh != null) Object.DestroyImmediate(Mesh);
            if (Material != null) Object.DestroyImmediate(Material);
        }
    }
}
