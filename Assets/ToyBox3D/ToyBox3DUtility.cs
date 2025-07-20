using System.Collections.Generic;
using UnityEngine;

namespace ToyBox3D
{
    public enum BlockRotation
    {
        Rotation0 = 0,
        Rotation90 = 90,
        Rotation180 = 180,
        Rotation270 = 270,
    }

    public enum ToolType
    {
        Paint,
        Erase,
        Select
    }

    public static class ToyBox3DUtility
    {
        public static Mesh BuildQuadMesh(Vector2 size, Color color)
        {
            List<Vector3> verts = new();
            List<int> tris = new();
            List<Color> colors = new();

            // Pivot is now at bottom-left (0,0,0)
            Vector3 bl = new(0, 0, 0);
            Vector3 br = new(size.x, 0, 0);
            Vector3 tr = new(size.x, 0, size.y);
            Vector3 tl = new(0, 0, size.y);

            verts.Add(bl);
            verts.Add(br);
            verts.Add(tr);
            verts.Add(tl);

            for (int i = 0; i < 4; i++)
                colors.Add(color);

            tris.Add(0); tris.Add(1); tris.Add(2);
            tris.Add(0); tris.Add(2); tris.Add(3);

            Mesh mesh = new();
            mesh.SetVertices(verts);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();

            return mesh;
        }

        public static Mesh BuildGridLineMesh(Vector2 cellSize, Vector2 numLines, Color color)
        {
            List<Vector3> verts = new();
            List<int> indices = new();
            List<Color> colors = new();
            int index = 0;

            float totalWidth = cellSize.x * numLines.x;
            float totalDepth = cellSize.y * numLines.y;

            float minX = 0f; // Changed from -0.5 * width
            float minZ = 0f; // Changed from -0.5 * depth

            // Vertical lines
            for (int i = 0; i <= numLines.x; i++)
            {
                float x = minX + i * cellSize.x;
                verts.Add(new Vector3(x, 0, minZ));
                verts.Add(new Vector3(x, 0, minZ + totalDepth));

                colors.Add(color);
                colors.Add(color);

                indices.Add(index++);
                indices.Add(index++);
            }

            // Horizontal lines
            for (int i = 0; i <= numLines.y; i++)
            {
                float z = minZ + i * cellSize.y;
                verts.Add(new Vector3(minX, 0, z));
                verts.Add(new Vector3(minX + totalWidth, 0, z));

                colors.Add(color);
                colors.Add(color);

                indices.Add(index++);
                indices.Add(index++);
            }

            Mesh mesh = new();
            mesh.SetVertices(verts);
            mesh.SetIndices(indices, MeshTopology.Lines, 0);
            mesh.SetColors(colors);
            mesh.RecalculateBounds();

            return mesh;
        }

        public static Mesh BuildWireCubeMesh(Vector3 size, Color color)
        {
            List<Vector3> verts = new();
            List<int> indices = new();
            List<Color> colors = new();

            // No half offset — start from (0, 0, 0)
            Vector3[] corners = new Vector3[8]
            {
                new Vector3(0, 0, 0),                       // 0: Bottom-left-front
                new Vector3(size.x, 0, 0),                  // 1: Bottom-right-front
                new Vector3(size.x, 0, size.z),             // 2: Bottom-right-back
                new Vector3(0, 0, size.z),                  // 3: Bottom-left-back
                new Vector3(0, size.y, 0),                  // 4: Top-left-front
                new Vector3(size.x, size.y, 0),             // 5: Top-right-front
                new Vector3(size.x, size.y, size.z),        // 6: Top-right-back
                new Vector3(0, size.y, size.z)              // 7: Top-left-back
            };

            verts.AddRange(corners);

            for (int i = 0; i < corners.Length; i++)
                colors.Add(color);

            void AddEdge(int a, int b)
            {
                indices.Add(a);
                indices.Add(b);
            }

            // Bottom square edges
            AddEdge(0, 1);
            AddEdge(1, 2);
            AddEdge(2, 3);
            AddEdge(3, 0);

            // Top square edges
            AddEdge(4, 5);
            AddEdge(5, 6);
            AddEdge(6, 7);
            AddEdge(7, 4);

            // Vertical edges
            AddEdge(0, 4);
            AddEdge(1, 5);
            AddEdge(2, 6);
            AddEdge(3, 7);

            Mesh mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetIndices(indices.ToArray(), MeshTopology.Lines, 0);
            mesh.SetColors(colors);
            mesh.RecalculateBounds();

            return mesh;
        }


        public static Vector3Int GetRotatedCellOffset(Vector3Int size, BlockRotation rotation)
        {

            return rotation switch
            {
                BlockRotation.Rotation0 => size,
                BlockRotation.Rotation90 => new Vector3Int(size.z, size.y, size.x),
                BlockRotation.Rotation180 => size,
                BlockRotation.Rotation270 => new Vector3Int(size.z, size.y, size.x),
                _ => size
            };
        }

        public static Vector3Int GetShiftedBlockOffset(Vector3Int size, BlockRotation rotation)
        {
            if (size.x % 2 != 0 && size.z % 2 == 0)
            {
                return rotation switch
                {
                    BlockRotation.Rotation0 => new Vector3Int(0, 0, 0),
                    BlockRotation.Rotation90 => new Vector3Int(0, 0, 0),
                    BlockRotation.Rotation180 => new Vector3Int(0, 0, -1),
                    BlockRotation.Rotation270 => new Vector3Int(-1, 0, 0),
                    _ => new Vector3Int(0, 0, 0)
                };
            }
            else if (size.x % 2 == 0 && size.z % 2 == 0)
            {
                return rotation switch
                {
                    BlockRotation.Rotation0 => new Vector3Int(0, 0, 0),
                    BlockRotation.Rotation90 => new Vector3Int(0, 0, -1),
                    BlockRotation.Rotation180 => new Vector3Int(-1, 0, -1),
                    BlockRotation.Rotation270 => new Vector3Int(-1, 0, 0),
                    _ => new Vector3Int(0, 0, 0)
                };
            }
            else if (size.x % 2 == 0 && size.z % 2 != 0)
            {
                return rotation switch
                {
                    BlockRotation.Rotation0 => new Vector3Int(0, 0, 0),
                    BlockRotation.Rotation90 => new Vector3Int(0, 0, -1),
                    BlockRotation.Rotation180 => new Vector3Int(-1, 0, 0),
                    BlockRotation.Rotation270 => new Vector3Int(0, 0, 0),
                    _ => new Vector3Int(0, 0, 0)
                };
            }
            else //(size.x % 2 != 0 && size.z % 2 != 0)
            {
                return Vector3Int.zero;
            }
        }

        public static Vector3 RoundVector(Vector3 v, int decimals = 2)
        {
            return new Vector3(
                (float)System.Math.Round(v.x, decimals),
                (float)System.Math.Round(v.y, decimals),
                (float)System.Math.Round(v.z, decimals)
            );
        }

        public static Vector3Int GetCenterCellIndex(Vector3Int size)
        {
            return new Vector3Int(
                Mathf.FloorToInt((size.x - 1) / 2f),
                Mathf.FloorToInt((size.y - 1) / 2f),
                Mathf.FloorToInt((size.z - 1) / 2f)
            );
        }

        public static Vector3 CellPivotOffset(Vector3Int size, Vector3 cellSize)
        {
            return new Vector3(
                size.x % 2 != 0 ? -cellSize.x / 2f : 0f,
                size.y % 2 != 0 ? -cellSize.y / 2f : 0f,
                size.z % 2 != 0 ? -cellSize.z / 2f : 0f
            );
        }


    }
}