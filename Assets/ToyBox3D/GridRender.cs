using System;
using System.Collections.Generic;
using UnityEngine;

namespace ToyBox3D
{
    public class GridRender
    {
        private RenderTransform cellGridRender;
        private RenderTransform quadrantGridRender;
        private RenderTransform selectedCellRenders;
        private RenderTransform selectedBlockRenders;

        #region Build Methods

        public void BuildCellGridRender(Vector3 cellScale, Color color)
        {
            cellGridRender?.Destroy();

            Mesh mesh = ToyBox3DUtility.BuildGridLineMesh(
                new(cellScale.x, cellScale.z),
                new(100, 100),
                color
            );

            Material material = new(Shader.Find("Custom/GridShader"))
            {
                renderQueue = 2501
            };

            material.SetFloat("_FadeDistance", 200 * 0.1f);

            cellGridRender = new(
                new Matrix(Matrix4x4.identity),
                new[]
                {
                    new Render(mesh, material, new Matrix(Matrix4x4.identity)),
                }
            );
        }

        public void BuildQuadrantGridRender(Vector3 cellScale, Vector3 quadrantSize, Color color)
        {
            quadrantGridRender?.Destroy();

            Vector2 size = new(
                cellScale.x * quadrantSize.x,
                cellScale.z * quadrantSize.z
            );

            Mesh mesh = ToyBox3DUtility.BuildGridLineMesh(
                new(size.x, size.y),
                new(100, 100),
                color
            );

            Material material = new(Shader.Find("Custom/GridShader"))
            {
                renderQueue = 2502
            };

            material.SetFloat("_FadeDistance", 200 * 0.5f);

            quadrantGridRender = new RenderTransform(
                new Matrix(Matrix4x4.identity),
                new[]
                {
                    new Render(mesh, material, new Matrix(Matrix4x4.identity))
                }
            );
        }

        public void BuildSelectedCellRender(Vector3 cellScale, Vector3Int numCells, Color color)
        {
            selectedCellRenders?.Destroy();
            
            Vector3 size = new(
                cellScale.x * numCells.x,
                cellScale.y * numCells.y,
                cellScale.z * numCells.z
            );

            Mesh baseQuad = ToyBox3DUtility.BuildQuadMesh(new(size.x, size.z), color);
            Mesh wireCube = ToyBox3DUtility.BuildWireCubeMesh(size, color);

            Material baseMaterial = new(Shader.Find("Custom/QuadShader"))
            {
                color = color
            };

            baseMaterial.SetInt("_Cull", 0);
            baseMaterial.renderQueue = 2506;

            selectedCellRenders = new RenderTransform(
                new Matrix(Matrix4x4.identity),
                new[]
                {
                    new Render(baseQuad, baseMaterial, new(Matrix4x4.identity)),
                    new Render(wireCube, baseMaterial, new(Matrix4x4.identity))
                }
            );
        }

        public void BuildSelectedBlockRender(ToyBlock toyBlock)
        {
            selectedBlockRenders?.Destroy();

            var renderList = new List<Render>();

            MeshFilter[] meshFilters = toyBlock.GetComponentsInChildren<MeshFilter>(includeInactive: true);

            foreach (var mf in meshFilters)
            {
                MeshRenderer renderer = mf.GetComponent<MeshRenderer>();
                if (renderer == null || mf.sharedMesh == null)
                    continue;

                Mesh meshCopy = UnityEngine.Object.Instantiate(mf.sharedMesh);
                Material materialCopy = UnityEngine.Object.Instantiate(renderer.sharedMaterial);
                Matrix localToWorld = new(mf.transform.localToWorldMatrix)
                {
                    Position = mf.transform.position - toyBlock.Bounds
                };

                renderList.Add(new Render(meshCopy, materialCopy, localToWorld));
            }

            selectedBlockRenders = new RenderTransform(
                new Matrix(Matrix4x4.identity),
                renderList.ToArray()
            );
        }

        #endregion

        #region Modify Methods

        public void ModifyCellGridRender(Vector3 pos)
        {
            Render render = cellGridRender.Renders[0];
            render.Matrix.Position = pos;

            Material material = render.Material;
            material.SetVector("_FadeOrigin", pos);
        }

        public void ModifyQuadrentGridRender(Vector3 pos)
        {
            Render render = quadrantGridRender.Renders[0];
            render.Matrix.Position = pos;

            Material material = render.Material;
            material.SetVector("_FadeOrigin", pos);
        }

        public void ModifySelectedCellRender(Vector3Int cell, Vector3Int size, BlockRotation rot)
        {
            Vector3 offset = new(
                size.x % 2 != 0 ? -0.5f : 0f,
                0f,
                size.z % 2 != 0 ? -0.5f : 0f
            );

            // Pivot point
            Vector3 pivot = cell;

            Quaternion quat = Quaternion.Euler(0, (float)rot, 0);
            Vector3 basePos = cell - offset;

            //Rotate around pivot
            Vector3 rotatedPosition = quat * (basePos - pivot) + pivot;

            Vector3Int rotatedBlockOffset = ToyBox3DUtility.RotateBlockOffset(size, rot);
            rotatedPosition += (Vector3)rotatedBlockOffset;

            selectedCellRenders.Matrix.Position = rotatedPosition;
            selectedCellRenders.Matrix.Rotation = quat;
        }


        public void ModifySelectedToyBlock(Vector3Int cell, Vector3Int size, BlockRotation rot)
        {
            Vector3 offset = new(
                size.x % 2 != 0 ? -0.5f : 0f,
                0f,
                size.z % 2 != 0 ? -0.5f : 0f
            );

            // Pivot point
            Vector3 pivot = cell;

            Quaternion quat = Quaternion.Euler(0, (float)rot, 0);
            Vector3 basePos = cell - offset;

            //Rotate around pivot
            Vector3 rotatedPosition = quat * (basePos - pivot) + pivot;

            Vector3Int rotatedBlockOffset = ToyBox3DUtility.RotateBlockOffset(size, rot);
            rotatedPosition += (Vector3)rotatedBlockOffset;

            selectedBlockRenders.Matrix.Position = rotatedPosition;
            selectedBlockRenders.Matrix.Rotation = quat;
        }
        
        #endregion
        #region Draw Methods

        public void DrawCellGridRender(Camera viewport)
        {
            cellGridRender.Draw(viewport);
        }

        public void DrawQuadrantGridRender(Camera viewport)
        {
            quadrantGridRender.Draw(viewport);
        }

        public void DrawSelectedCellRender(Camera viewport)
        {
            selectedCellRenders.Draw(viewport);
        }

        public void DrawSelectedToyBlock(Camera viewport)
        {
            selectedBlockRenders.Draw(viewport);
        }

        #endregion

        #region Cleanup

        public void Destroy()
        {
            cellGridRender?.Destroy();
            quadrantGridRender?.Destroy();
            selectedCellRenders?.Destroy();
            selectedBlockRenders?.Destroy();
        }

        #endregion
    }
}