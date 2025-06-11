using System.Collections.Generic;
using UnityEngine;

namespace ToyBox3D
{
    public class Render
    {
        public Mesh Mesh { get; }
        public Material Material { get; }
        public Matrix Matrix { get; }

        public Render(Mesh mesh, Material material, Matrix matrix)
        {
            Mesh = mesh;
            Material = material;
            Matrix = matrix;
        }

        public void Draw(Camera viewport, Matrix offset)
        {
            var renderParams = new RenderParams(Material)
            {
                camera = viewport
            };

            Matrix4x4 orientation = (offset * Matrix).Value;

            Material.SetPass(0);
            Graphics.RenderMesh(renderParams, Mesh, 0, orientation);
        }

        public void Destroy()
        {
            if (Mesh != null) Object.DestroyImmediate(Mesh);
            if (Material != null) Object.DestroyImmediate(Material);
        }
    }

    public class RenderTransform
    {
        public Matrix Matrix;
        public Render[] Renders;

        public RenderTransform(Matrix matrix, Render[] renders)
        {
            Matrix = matrix;
            Renders = renders;
        }

        public void Draw(Camera viewport)
        {
            foreach (Render render in Renders)
            {
                render.Draw(viewport, Matrix);
            }
        }

        public void Destroy()
        {
            foreach (Render render in Renders)
            {
                render.Destroy();
            }
        }
    }

    public class Matrix
    {
        public Matrix4x4 Value;

        public Matrix(Matrix4x4 value)
        {
            Value = value;
        }

        public Vector3 Position
        {
            get => Value.GetColumn(3);
            set => Value.SetColumn(3, new Vector4(value.x, value.y, value.z, 1));
        }

        public Vector3 Scale
        {
            get
            {
                Vector3 x = Value.GetColumn(0);
                Vector3 y = Value.GetColumn(1);
                Vector3 z = Value.GetColumn(2);
                return new Vector3(x.magnitude, y.magnitude, z.magnitude);
            }
            set
            {
                Quaternion rot = Rotation;
                Vector3 pos = Position;
                Value = Matrix4x4.TRS(pos, rot, value);
            }
        }

        public Quaternion Rotation
        {
            get
            {
                Vector3 scale = Scale;

                Vector3 x = Value.GetColumn(0) / scale.x;
                Vector3 y = Value.GetColumn(1) / scale.y;
                Vector3 z = Value.GetColumn(2) / scale.z;

                Matrix4x4 rotMatrix = new();
                rotMatrix.SetColumn(0, new Vector4(x.x, x.y, x.z, 0));
                rotMatrix.SetColumn(1, new Vector4(y.x, y.y, y.z, 0));
                rotMatrix.SetColumn(2, new Vector4(z.x, z.y, z.z, 0));
                rotMatrix.SetColumn(3, new Vector4(0, 0, 0, 1));

                return Quaternion.LookRotation(rotMatrix.GetColumn(2), rotMatrix.GetColumn(1));
            }
            set
            {
                Vector3 scale = Scale;
                Vector3 pos = Position;
                Value = Matrix4x4.TRS(pos, value, scale);
            }
        }

        public static Matrix operator *(Matrix lhs, Matrix rhs)
        {
            return new Matrix(lhs.Value * rhs.Value);
        }

        public static Matrix4x4 operator *(Matrix lhs, Matrix4x4 rhs)
        {
            return lhs.Value * rhs;
        }

        public static Matrix4x4 operator *(Matrix4x4 lhs, Matrix rhs)
        {
            return lhs * rhs.Value;
        }
    }
}
