using System;
using System.Collections.Generic;
using UnityEngine;

namespace ToyBox3D
{
    public class GridRender
    {
        private RenderTransform cellsRender;
        private RenderTransform quadrantRender;
        private RenderTransform highlightedCells;
        private RenderTransform toyBlockRenders;

        #region Build Methods

        public void BuildCellsRender(Vector3 cellScale, Color color)
        {
            cellsRender?.Destroy();

            int lines = 100;

            Mesh mesh = ToyBox3DUtility.BuildGridLineMesh(
                new(cellScale.x, cellScale.z),
                new(lines, lines),
                color
            );

            Material material = new(Shader.Find("Custom/GridShader"))
            {
                renderQueue = 2501
            };

            material.SetFloat("_FadeDistance", 200 * 0.1f);

            Vector3 pivotOffset = new(
            lines /2 * cellScale.x,
            0,
            lines /2 * cellScale.z);

            Matrix matrix = new(Matrix4x4.identity)
            {
                Position = -pivotOffset
            };

            cellsRender = new RenderTransform(
                new Matrix(Matrix4x4.identity),
                new[]
                {
                    new RenderTransform(
                        mesh,
                        material,
                        matrix
                    ),
                }
            );
        }

        public void BuildQuadrantRender(Vector3 cellScale, Vector3 quadrantSize, Color color)
        {
            quadrantRender?.Destroy();

            Vector2 size = new(
                cellScale.x * quadrantSize.x,
                cellScale.z * quadrantSize.z
            );

            int lines = 100;

            Mesh mesh = ToyBox3DUtility.BuildGridLineMesh(
                new(size.x, size.y),
                new(lines, lines),
                color
            );

            Material material = new(Shader.Find("Custom/GridShader"))
            {
                renderQueue = 2502
            };

            material.SetFloat("_FadeDistance", 200);

            Vector3 pivotOffset = new(
            lines /2 * cellScale.x * quadrantSize.x,
            0,
            lines /2 * cellScale.z * quadrantSize.z);

            Matrix matrix = new(Matrix4x4.identity)
            {
                Position = -pivotOffset
            };

            quadrantRender = new RenderTransform(
                new Matrix(Matrix4x4.identity),
                new[]
                {
                    new RenderTransform(
                        mesh,
                        material,
                        matrix
                    ),
                }
            );
        }

        public void BuildHighlightedCells(Vector3 cellScale, Vector3Int numCells, Color color)
        {
            highlightedCells?.Destroy();
            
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

            highlightedCells = new RenderTransform(
                new Matrix(Matrix4x4.identity),
                new[]
                {
                    new RenderTransform(
                        baseQuad,
                        baseMaterial,
                        new Matrix(Matrix4x4.identity)
                    ),
                    
                    new RenderTransform(
                        wireCube,
                        baseMaterial,
                        new Matrix(Matrix4x4.identity)
                    )
                }
            );
        }

        public void BuildToyBlockPreview(ToyBlock toyBlock)
        {
            toyBlockRenders?.Destroy();

            var renderList = new List<RenderTransform>();

            MeshFilter[] meshFilters = toyBlock.GetComponentsInChildren<MeshFilter>(includeInactive: true);

            foreach (var mf in meshFilters)
            {
                MeshRenderer renderer = mf.GetComponent<MeshRenderer>();
                if (renderer == null || mf.sharedMesh == null)
                    continue;

                Mesh meshCopy = UnityEngine.Object.Instantiate(mf.sharedMesh);
                Material materialCopy = UnityEngine.Object.Instantiate(renderer.sharedMaterial);

                Matrix matrix = new(Matrix4x4.identity)
                {
                    Position = renderer.transform.localPosition - toyBlock.Bounds,
                    Rotation = renderer.transform.localRotation,
                    Scale = renderer.transform.localScale,
                };

                renderList.Add(new RenderTransform(meshCopy, materialCopy, matrix));
            }

            toyBlockRenders = new RenderTransform(
                new Matrix(Matrix4x4.identity),
                renderList.ToArray()
            );
        }

        #endregion

        #region Modify Methods

        public void ModifyCellsRender(Vector3 pos)
        {
            cellsRender.Matrix.Position = pos;
            Material material = cellsRender.Children[0].Material;
            material.SetVector("_FadeOrigin", pos);
        }

        public void ModifyQuadrentRender(Vector3 pos)
        {
            quadrantRender.Matrix.Position = pos;

            Material material = quadrantRender.Children[0].Material;
            material.SetVector("_FadeOrigin", pos);
        }

        public void ModifyHighlightedCells(Vector3Int cell, Vector3Int size, BlockRotation rot)
        {
            Vector3 centerOffset = ToyBox3DUtility.GetCenterCellIndex(size);
            centerOffset.y = 0;

            Vector3 shiftedOffset = ToyBox3DUtility.GetShiftedBlockOffset(size, rot);
            Quaternion rotQuat = Quaternion.Euler(0, (float)rot, 0);
            Vector3 rotatedOffset = rotQuat * centerOffset;

            Vector3 blockOrigin = cell - rotatedOffset;

            highlightedCells.Matrix.Position = blockOrigin - shiftedOffset;
            highlightedCells.Matrix.Rotation = rotQuat;
        }

        public void ModifyToyBlockRenders(Vector3Int cell, Vector3Int blockSize, BlockRotation rotation)
        {
            // Vector3 offset = new(
            //     blockSize.x % 2 != 0 ? -0.5f : 0f,
            //     0f,
            //     blockSize.z % 2 != 0 ? -0.5f : 0f
            // );

            // // Rotation quaternion
            // Quaternion quat = Quaternion.Euler(0, (float)rotation, 0);

            // // Get the local pivot (center cell in block's local space)
            Vector3 basePivot = ToyBox3DUtility.GetCenterCellIndex(blockSize);
            basePivot.y = 0;

            Vector3 basePosition = cell - basePivot;
            // // Offset from pivot to origin in local space (for mesh centering)
            // Vector3 visualOffset = ToyBox3DUtility.CellPivotOffset(blockSize, Vector3.one); // assuming 1x1x1 cell size

            // Vector3Int shift = ToyBox3DUtility.GetShiftedBlockOffset(blockSize, rotation);

            // // Rotate the block around the clicked cell (pivot)
            // Vector3 rotatedPosition = quat * (basePosition - (Vector3)cell) + (Vector3)cell;

            // // Apply to your render matrix
            toyBlockRenders.Matrix.Position = basePosition;
            // toyBlockRenders.Matrix.Rotation = quat;
        }
        
        #endregion
        #region Draw Methods

        public void DrawCellGridRender(Camera viewport)
        {
            cellsRender.Draw(viewport);
        }

        public void DrawQuadrantGridRender(Camera viewport)
        {
            quadrantRender.Draw(viewport);
        }

        public void DrawHighlightedCells(Camera viewport)
        {
            highlightedCells.Draw(viewport);
        }

        public void DrawToyBlockRender(Camera viewport)
        {
            toyBlockRenders.Draw(viewport);
        }

        #endregion

        #region Cleanup

        public void Destroy()
        {
            cellsRender?.Destroy();
            quadrantRender?.Destroy();
            highlightedCells?.Destroy();
            toyBlockRenders?.Destroy();
        }

        #endregion
    }
}