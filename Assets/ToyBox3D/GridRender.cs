using System;
using System.Collections.Generic;
using UnityEngine;

namespace ToyBox3D
{
    public class GridRender
    {
        private Render cellGridRender;
        private Render quadrantGridRender;
        private List<Render> selectedCellRenders = new();
        private List<Render> selectedBlockRenders = new();

        #region Build Methods

        public void BuildCellGridRender(Vector3 cellScale, Color color)
        {
            Mesh mesh = ToyBox3DUtility.BuildGridLineMesh(
                new(cellScale.x, cellScale.z),
                new(100, 100),
                color
            );

            Material material = cellGridRender == null
                ? new Material(Shader.Find("Custom/GridShader"))
                : cellGridRender.Material;

            cellGridRender = new Render(mesh, material, Matrix4x4.identity);
        }

        public void BuildQuadrantGridRender(Vector3 cellScale, Vector3 quadrantSize, Color color)
        {
            Vector2 size = new(
                cellScale.x * quadrantSize.x,
                cellScale.z * quadrantSize.z
            );

            Mesh mesh = ToyBox3DUtility.BuildGridLineMesh(
                new(size.x, size.y),
                new(100, 100),
                color
            );

            Material material = quadrantGridRender == null
                ? new Material(Shader.Find("Custom/GridShader"))
                : quadrantGridRender.Material;

            quadrantGridRender = new Render(mesh, material, Matrix4x4.identity);
        }

        public void BuildSelectedCellRender(Vector3 cellScale, Vector3Int numCells, Color color)
        {

            foreach (Render render in selectedCellRenders)
            {
                render.Destroy();
            }

            selectedCellRenders.Clear();
            
            Vector3 size = new(
                cellScale.x * numCells.x,
                cellScale.y * numCells.y,
                cellScale.z * numCells.z
            );

            float halfX = size.x * 0.5f;
            float halfZ = size.z * 0.5f;

            Vector3 bl = new(-halfX, 0, -halfZ);
            Vector3 br = new(halfX, 0, -halfZ);
            Vector3 tr = new(halfX, 0, halfZ);
            Vector3 tl = new(-halfX, 0, halfZ);

            Mesh baseQuad = ToyBox3DUtility.BuildQuadMesh(bl, br, tr, tl, color);
            Mesh wireCube = ToyBox3DUtility.BuildWireCubeMesh(size, color);

            Material baseMaterial = new(Shader.Find("Custom/GridShader"));
            Material wireMaterial = new(Shader.Find("Custom/GridShader"));

            selectedCellRenders.Add(new(baseQuad, baseMaterial, Matrix4x4.identity));
            selectedCellRenders.Add(new(wireCube, wireMaterial, Matrix4x4.identity));
        }

        public void BuildSelectedBlockRender(ToyBlock toyBlock)
        {
            foreach (Render render in selectedBlockRenders)
            {
                render.Destroy();
            }

            selectedBlockRenders.Clear();

            MeshFilter[] meshFilters = toyBlock.GetComponentsInChildren<MeshFilter>(includeInactive: true);

            foreach (var mf in meshFilters)
            {
                MeshRenderer renderer = mf.GetComponent<MeshRenderer>();
                if (renderer == null || mf.sharedMesh == null)
                    continue;

                Mesh meshCopy = UnityEngine.Object.Instantiate(mf.sharedMesh);
                Material materialCopy = UnityEngine.Object.Instantiate(renderer.sharedMaterial);
                Matrix4x4 localToWorld = mf.transform.localToWorldMatrix;

                selectedBlockRenders.Add(new Render(meshCopy, materialCopy, localToWorld));
            }
        }


        #endregion

        public void ModifySelectedBlockRender(Vector3Int? pivot, Vector3Int size, BlockRotation rotation)
        {
            if (pivot == null) return;

            Vector3 pivotPos = pivot.Value + new Vector3(0.5f, 0f, 0.5f); // Center of cell

            Vector3 offset = new(
                size.x % 2 != 0 ? -1f : 0f,
                0f,
                size.z % 2 != 0 ? -1f : 0f
            );

            float angle = (float)rotation;
            Quaternion rot = Quaternion.Euler(0f, angle, 0f);

            foreach (var render in selectedBlockRenders)
            {
                Vector3 originalLocalPos = render.Matrix.GetPosition();

                // Simulate RotateAround: move to pivot space, rotate, move back
                Vector3 preRotOffset = originalLocalPos - pivotPos;
                Vector3 rotatedOffset = rot * preRotOffset;
                Vector3 rotatedPosition = pivotPos + rotatedOffset;

                // Apply rotated block offset
                Vector3Int rotatedBlockOffset = ToyBox3DUtility.RotateBlockOffset(size, rotation);
                rotatedPosition += (Vector3)rotatedBlockOffset - offset;

                //SetMatrixTransform(render, rotatedPosition, rot);
            }
        }


        #region Draw Methods

        public void DrawCellGridRender(Camera viewport, Vector3 pos)
        {
            Matrix4x4 basis = Matrix4x4.TRS(
                pos,
                Quaternion.identity,
                Vector3.one
            );

            Material material = cellGridRender.Material;
            Matrix4x4 matrix = cellGridRender.Matrix;

            material.SetPass(0);
            material.SetFloat("_FadeDistance", 200 * 0.1f);
            material.SetVector("_FadeOrigin", pos);
            material.renderQueue = 2501;

            cellGridRender.Draw(viewport, basis);
        }

        public void DrawQuadrantGridRender(Camera viewport, Vector3 pos)
        {

            Matrix4x4 basis = Matrix4x4.TRS(
                pos,
                Quaternion.identity,
                Vector3.one
            );

            Material material = quadrantGridRender.Material;
            Matrix4x4 matrix = quadrantGridRender.Matrix;

            material.SetPass(0);
            material.SetFloat("_FadeDistance", 200 * 0.5f);
            material.SetVector("_FadeOrigin", pos);
            material.renderQueue = 2502;

            quadrantGridRender.Draw(viewport, basis);
        }

        public void DrawSelectedCellRender(Camera viewport, Vector3Int pivot, Vector3Int size, Quaternion rot)
        {
            Vector3 offset = new(
                size.x % 2 != 0 ? -0.5f : 0f,
                0f,
                size.z % 2 != 0 ? -0.5f : 0f
            );

            Matrix4x4 basis = Matrix4x4.TRS(
                pivot + offset,
                rot,
                Vector3.one
            );

            foreach (var render in selectedCellRenders)
            {

                Material material = render.Material;
                Matrix4x4 matrix = render.Matrix;

                material.SetPass(0);
                material.SetFloat("_FadeDistance", 200 * 0.1f);
                material.SetVector("_FadeOrigin", matrix.GetPosition());
                material.renderQueue = 2503;

                render.Draw(viewport, basis);
            }
        }

        public void DrawSelectedToyBlock(Camera viewport, Matrix4x4 basis)
        {
            foreach (var render in selectedBlockRenders)
            {
                render.Draw(viewport, basis);
            }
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

            foreach (var render in selectedBlockRenders)
            {
                render?.Destroy();
            }
        }

        #endregion
    }
}
