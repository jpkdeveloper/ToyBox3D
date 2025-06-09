using System;
using UnityEngine;

namespace ToyBox3D
{
    public class GridRender
    {
        public Vector3 pos;

        private readonly ToyBox3D current;
        private Render cellGridRender;
        private Render quadrantGridRender;
        private Render[] selectedCellRenders = new Render[2];

        public GridRender(ToyBox3D current)
        {
            this.current = current;
            BuildCellGridRender();
            BuildQuadrantGridRender();
            BuildSelectedCell(Vector3Int.one);
        }

        #region Build Methods

        public void BuildCellGridRender()
        {
            Mesh mesh = ToyBox3DUtility.BuildGridLineMesh(
                new(current.CellScale.x, current.CellScale.z),
                new(100, 100),
                current.CellGridColor
            );

            Material material = cellGridRender == null
                ? new Material(Shader.Find("Custom/GridShader"))
                : cellGridRender.Material;

            cellGridRender = new Render(mesh, material, Matrix4x4.identity);
        }

        public void BuildQuadrantGridRender()
        {
            Vector2 quadrantSize = new(
                current.CellScale.x * current.QuadrantSize.x,
                current.CellScale.z * current.QuadrantSize.z
            );

            Mesh mesh = ToyBox3DUtility.BuildGridLineMesh(
                new(quadrantSize.x, quadrantSize.y),
                new(100, 100),
                current.QuadrantGridColor
            );

            Material material = quadrantGridRender == null
                ? new Material(Shader.Find("Custom/GridShader"))
                : quadrantGridRender.Material;

            quadrantGridRender = new Render(mesh, material, Matrix4x4.identity);
        }

        public void BuildSelectedCell(Vector3Int numCells)
        {
            Vector3 size = new(
                current.CellScale.x * numCells.x,
                current.CellScale.y * numCells.y,
                current.CellScale.z * numCells.z
            );

            float halfX = size.x * 0.5f;
            float halfZ = size.z * 0.5f;

            Vector3 bl = new(-halfX, 0, -halfZ);
            Vector3 br = new(halfX, 0, -halfZ);
            Vector3 tr = new(halfX, 0, halfZ);
            Vector3 tl = new(-halfX, 0, halfZ);

            Mesh baseQuad = ToyBox3DUtility.BuildQuadMesh(bl, br, tr, tl, current.SelectedCellColor);
            Mesh wireCube = ToyBox3DUtility.BuildWireCubeMesh(size, current.SelectedCellColor);

            Material baseMaterial = selectedCellRenders[0] == null
                ? new Material(Shader.Find("Custom/GridShader"))
                : selectedCellRenders[0].Material;

            Material wireMaterial = selectedCellRenders[1] == null
                ? new Material(Shader.Find("Custom/GridShader"))
                : selectedCellRenders[1].Material;

            selectedCellRenders[0] = new Render(baseQuad, baseMaterial, Matrix4x4.identity);
            selectedCellRenders[1] = new Render(wireCube, wireMaterial, Matrix4x4.identity);
        }

        #endregion

        #region Move Methods

        public void MoveCellGridRender(Vector3 pos)
        {
            float pivotX = Mathf.Floor(pos.x / current.CellScale.x) * current.CellScale.x;
            float pivotZ = Mathf.Floor(pos.z / current.CellScale.z) * current.CellScale.z;

            SetMatrixTransform(cellGridRender, new Vector3(pivotX, 0, pivotZ), Quaternion.identity);
        }

        public void MoveQuadrentGridRender(Vector3 pos)
        {
            Vector3 gridSize = current.GetGridSize();
            float pivotX = Mathf.Floor(pos.x / gridSize.x) * gridSize.x;
            float pivotZ = Mathf.Floor(pos.z / gridSize.z) * gridSize.z;

            SetMatrixTransform(quadrantGridRender, new Vector3(pivotX, 0, pivotZ), Quaternion.identity);
        }


        public void ModifySelectedCellRender(Vector3Int? pivot, Vector3Int size, Quaternion rot)
        {
            if (pivot.Value == null) return;
            
            Vector3 offset = new(
                size.x % 2 != 0 ? -0.5f : 0f,
                0f,
                size.z % 2 != 0 ? -0.5f : 0f
            );

            foreach (var render in selectedCellRenders)
            {
                SetMatrixTransform(render, pivot.Value + offset, rot);
            }
        }

        private void SetMatrixTransform(Render render, Vector3 position, Quaternion rotation)
        {
            Matrix4x4 matrix = Matrix4x4.TRS(position, rotation, Vector3.one);
            render.Matrix = matrix;
        }

        #endregion

        #region Draw Methods

        public void DrawCellGridRender(Camera viewport)
        {
            DrawRender(cellGridRender, viewport, 0.1f, 2501);
        }

        public void DrawQuadrantGridRender(Camera viewport)
        {
            DrawRender(quadrantGridRender, viewport, 0.5f, 2502);
        }

        public void DrawSelectedCellRender(Camera viewport)
        {
            foreach (var render in selectedCellRenders)
            {
                DrawRender(render, viewport, 0.1f, 2503);
            }
        }

        private void DrawRender(Render render, Camera viewport, float fadeMultiplier, int renderQueue)
        {
            render.Material.SetPass(0);
            render.Material.SetFloat("_FadeDistance", current.GridLength * fadeMultiplier);
            render.Material.SetVector("_FadeOrigin", render.Matrix.GetPosition());
            render.Material.renderQueue = renderQueue;

            var renderParams = new RenderParams(render.Material)
            {
                camera = viewport
            };

            Graphics.RenderMesh(renderParams, render.Mesh, 0, render.Matrix);
        }

        #endregion

        #region Cleanup

        public void Destroy()
        {
            cellGridRender?.Destroy();
            quadrantGridRender?.Destroy();

            foreach (var render in selectedCellRenders)
            {
                render?.Destroy();
            }
        }

        #endregion
    }
}
