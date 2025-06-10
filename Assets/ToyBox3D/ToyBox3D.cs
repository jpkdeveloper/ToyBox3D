using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System;

namespace ToyBox3D
{

#if UNITY_EDITOR
    [DisallowMultipleComponent]
    [ExecuteAlways]
    [AddComponentMenu("")]
    [HideInInspector]
    public class ToyBox3D : MonoBehaviour
    {
        [Serializable]
        public class BlockEntry
        {
            public Vector3Int Cell;
            public BlockRotation Rotation;
            public ToyBlock Asset;

            public BlockEntry(Vector3Int cell, BlockRotation rotation, ToyBlock asset)
            {
                Cell = cell;
                Rotation = rotation;
                Asset = asset;
            }
        }

        public Vector3 CellScale => cellScale;
        public Vector3Int QuadrantSize => quadrantSize;
        public Color QuadrantGridColor => quadrantGridColor;
        public Color CellGridColor => cellGridColor;
        public Color SelectedCellColor => selectedCellColor;

        [HideInInspector, SerializeField] private Vector3 cellScale = Vector3.one;
        [HideInInspector, SerializeField] private Vector3Int quadrantSize = Vector3Int.one;
        [HideInInspector, SerializeField] private Color quadrantGridColor = Color.blue;
        [HideInInspector, SerializeField] private Color cellGridColor = Color.black;
        [HideInInspector, SerializeField] private Color selectedCellColor = Color.black;
        [HideInInspector, SerializeField] private List<BlockEntry> blockEntries = new();
        private Dictionary<Vector3Int, List<BlockEntry>> occupiedCells = new();

        [NonSerialized]
        private bool initialized = false;

        void OnEnable()
        {
            Deserialize();
        }

        /// <summary>
        /// Inserts a block at the origin cell with given size.
        /// </summary>
        public bool TryInsertBlock(Vector3Int originCell, BlockRotation blockRotation, ToyBlock toyBlock)
        {
            if (!PrefabUtility.IsPartOfPrefabAsset(toyBlock)) return false;
            if (!CanInsertBlock(originCell, toyBlock.BlockSize, blockRotation)) return false;

            ToyBlock newBlock = (ToyBlock)PrefabUtility.InstantiatePrefab(toyBlock, transform);
            RegisterBlock(new(originCell, blockRotation, newBlock));
            return true;
        }

        public bool CanInsertBlock(Vector3Int originCell, Vector3Int size, BlockRotation rotation)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    for (int z = 0; z < size.z; z++)
                    {
                        Vector3Int localOffset = new(
                            Mathf.FloorToInt(x - size.x / 2),
                            0,
                            Mathf.FloorToInt(z - size.z / 2)
                        );

                        // Rotate local offset by block rotation
                        Vector3Int rotatedOffset = ToyBox3DUtility.RotateCellOffset(localOffset, rotation);

                        Vector3Int worldPos = originCell + rotatedOffset;

                        if (occupiedCells.ContainsKey(worldPos))
                            return false;
                    }
                }
            }

            return true;
        }

        private bool RegisterBlock(BlockEntry blockEntry)
        {
            if (blockEntry == null || blockEntry.Asset == null)
            {
                Debug.LogError("Null entry");
                return false;
            }

            ToyBlock asset = blockEntry.Asset;

            // Don't register prefab assets, only instances
            if (PrefabUtility.IsPartOfPrefabAsset(asset))
                return false;

            // Get prefab asset source to read original offset (not used here, actually)
            GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(asset.gameObject);
            Vector3Int size = blockEntry.Asset.BlockSize;

            // Register occupied cells
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    for (int z = 0; z < size.z; z++)
                    {
                        Vector3Int localOffset = new(
                            Mathf.FloorToInt(x - size.x / 2),
                            0,
                            Mathf.FloorToInt(z - size.z / 2)
                        );

                        Vector3Int rotate = ToyBox3DUtility.RotateCellOffset(localOffset, blockEntry.Rotation);
                        Vector3Int worldCell = blockEntry.Cell + rotate;

                        if (!occupiedCells.ContainsKey(worldCell))
                            occupiedCells[worldCell] = new List<BlockEntry>();

                        occupiedCells[worldCell].Add(blockEntry);
                    }
                }
            }

            blockEntries.Add(blockEntry);

            Vector3 offset = new(
                size.x % 2 != 0 ? -1f : 0f,
                0f,
                size.z % 2 != 0 ? -1f : 0f
            );

            asset.transform.position = blockEntry.Cell + source.transform.localPosition - offset;

            asset.transform.RotateAround(blockEntry.Cell + new Vector3(0.5f, 0, 0.5f), Vector3.up, (int)blockEntry.Rotation);
            Vector3Int rotatedOffset = ToyBox3DUtility.RotateBlockOffset(size, blockEntry.Rotation);
            asset.transform.position += rotatedOffset;

            return true;
        }

        public void ClearAllBlocks()
        {

            foreach (var entry in blockEntries)
            {
                if (entry.Asset != null && !PrefabUtility.IsPartOfPrefabAsset(entry.Asset))
                {
                    DestroyImmediate(entry.Asset.gameObject);
                }
            }

            blockEntries.Clear();
            occupiedCells.Clear();
            initialized = false;
        }


        //
        /// <summary>
        /// Removes the block at the given cell (if any).
        /// </summary>
        // public bool ClearCellBlock(Vector3Int cellPos)
        // {
        //     if (_occupiedCells.TryGetValue(cellPos, out var origin))
        //     {
        //         if (serializedBlocks.TryGetValue(origin, out var data))
        //         {
        //             if (data != null)
        //                 DestroyImmediate(data.gameObject);

        //             // Remove from serialized dictionary
        //             serializedBlocks.Remove(origin);

        //             // Remove all occupied cells for this block
        //             for (int x = 0; x < data.BlockSize.x; x++)
        //                 for (int y = 0; y < data.BlockSize.y; y++)
        //                     for (int z = 0; z < data.BlockSize.z; z++)
        //                     {
        //                         var pos = origin + new Vector3Int(x, y, z);
        //                         _occupiedCells.Remove(pos);
        //                     }

        //             return true;
        //         }
        //     }
        //     return false;
        // }

        public Vector3 GridToWorld(Vector3Int cell)
        {
            return transform.position + Vector3.Scale(cell, CellScale);
        }

        public Vector3Int GetQuadrantIndex(Vector3Int cellPos)
        {
            return new Vector3Int(
                Mathf.FloorToInt((float)cellPos.x / QuadrantSize.x),
                Mathf.FloorToInt((float)cellPos.y / QuadrantSize.y),
                Mathf.FloorToInt((float)cellPos.z / QuadrantSize.z)
            );
        }

        public Vector3 GetCellWorldCenter(Vector3Int cellIndex)
        {
            Vector3 worldPos = GridToWorld(cellIndex);
            return new Vector3(
                worldPos.x + CellScale.x * 0.5f,
                worldPos.y + CellScale.x * 0.5f,
                worldPos.z + CellScale.z * 0.5f
            );
        }

        public Vector3 GetGridSize()
        {
            float x = QuadrantSize.x * CellScale.x;
            float y = QuadrantSize.y * CellScale.y;
            float z = QuadrantSize.z * CellScale.z;

            return new(x, y, z);
        }

        public Vector3 GetClosestCellPivot(Vector3 worldPos)
        {
            float x = Mathf.Floor(worldPos.x / CellScale.x) * CellScale.x;
            float y = Mathf.Floor(worldPos.y / CellScale.y) * CellScale.y;
            float z = Mathf.Floor(worldPos.z / CellScale.z) * CellScale.z;

            return new Vector3(x, y, z);
        }

        public Vector3 GetClosestQuadrantPivot(Vector3 worldPos)
        {
            Vector3 gridSize = GetGridSize();
            float x = Mathf.Floor(worldPos.x / gridSize.x) * gridSize.x;
            float y = Mathf.Floor(worldPos.x / gridSize.y) * gridSize.y;
            float z = Mathf.Floor(worldPos.z / gridSize.z) * gridSize.z;

            return new Vector3(x, y, z);
        }

        private void OnValidate()
        {
            quadrantSize.x = Mathf.Max(1, quadrantSize.x);
            quadrantSize.y = Mathf.Max(1, quadrantSize.y);
            quadrantSize.z = Mathf.Max(1, quadrantSize.z);

            cellScale.x = Mathf.Max(0.1f, cellScale.x);
            cellScale.y = Mathf.Max(0.1f, cellScale.y);
            cellScale.z = Mathf.Max(0.1f, cellScale.z);
        }

        public Vector3 CellToWorld(Vector3Int cell)
        {
            return new Vector3(
                cell.x * CellScale.x,
                cell.y * CellScale.y,
                cell.z * CellScale.z
            );
        }

        public Vector3Int WorldToCell(Vector3 worldPos)
        {
            int x = Mathf.FloorToInt(worldPos.x / CellScale.x);
            int y = Mathf.FloorToInt(worldPos.y / CellScale.y);
            int z = Mathf.FloorToInt(worldPos.z / CellScale.z);

            return new Vector3Int(x, y, z);
        }

        public void Deserialize()
        {
            if (initialized) return;

            var copy = new List<BlockEntry>(blockEntries);
            blockEntries.Clear();
            occupiedCells.Clear();

            foreach (BlockEntry entry in copy)
            {
                RegisterBlock(entry);
            }

            initialized = true;
        }
    }
#endif
}