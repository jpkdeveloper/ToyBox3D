using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using System;
using UnityEditor.SceneManagement;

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
            public Vector3Int PivotCell;
            public BlockRotation Rotation;
            public ToyBlock Asset;

            public BlockEntry(Vector3Int PivotCell, BlockRotation rotation, ToyBlock asset)
            {
                this.PivotCell = PivotCell;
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
        [HideInInspector, SerializeField] private List<BlockEntry> blockEntries;
        private readonly Dictionary<Vector3Int, List<BlockEntry>> occupiedCells = new();

        [NonSerialized]
        private bool initialized = false;

        void OnEnable()
        {
            Deserialize();
        }

        public List<BlockEntry> GetBlockEntriesAtCell(Vector3Int cell)
        {
            if (occupiedCells.TryGetValue(cell, out List<ToyBox3D.BlockEntry> blocks))
            {
                return blocks;
            }
            else
            {
                return new List<BlockEntry>();
            }
        }

        /// <summary>
        /// Inserts a block at the origin cell with given size.
        /// </summary>
        public bool TryInsertBlock(Vector3Int selectedCell, BlockRotation rotation, ToyBlock prefab)
        {
            if (!PrefabUtility.IsPartOfPrefabAsset(prefab)) return false;
            if (!CanInsertBlock(selectedCell, prefab.BlockSize, rotation)) return false;

            ToyBlock instance = (ToyBlock)PrefabUtility.InstantiatePrefab(prefab, transform);
            //instance.gameObject.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector | HideFlags.NotEditable;
            instance.transform.SetParent(transform, false);


            Vector3Int centerCellIndex = ToyBox3DUtility.GetCenterCellIndex(prefab.BlockSize);
            centerCellIndex.y = 0;
            Vector3Int rotatedOffset = ToyBox3DUtility.GetShiftedBlockOffset(prefab.BlockSize, rotation);

            Vector3 worldPosCell = selectedCell - centerCellIndex;
            Vector3 offset = prefab.Bounds - prefab.transform.position;

            instance.transform.position = worldPosCell - offset;
            instance.transform.RotateAround(selectedCell, Vector3.up, (int)rotation);
            instance.transform.position += rotatedOffset;

            var entry = new BlockEntry(selectedCell, rotation, instance);
            
            if (!RegisterBlockEntry(entry))
            {
                DestroyImmediate(instance);
            }

            return true;
        }

        public bool CanInsertBlock(Vector3Int originCell, Vector3Int size, BlockRotation rotation)
        {
            foreach (var cell in ComputeBlockCells(originCell, size, rotation))
            {
                if (occupiedCells.ContainsKey(cell))
                    return false;
            }
            return true;
        }

        private bool RegisterBlockEntry(BlockEntry entry)
        {
            if (entry == null || entry.Asset == null)
            {
                Debug.LogError("Null BlockEntry or Asset");
                return false;
            }

            if (PrefabUtility.IsPartOfPrefabAsset(entry.Asset))
            {
                Debug.LogError("Tried to register a prefab asset, not an instance.");
                return false;
            }

            foreach (var cell in ComputeBlockCells(entry.PivotCell, entry.Asset.BlockSize, entry.Rotation))
            {
                if (!occupiedCells.ContainsKey(cell))
                    occupiedCells[cell] = new List<BlockEntry>();

                occupiedCells[cell].Add(entry);
            }

            blockEntries.Add(entry);

            EditorUtility.SetDirty(this);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            return true;
        }

        public bool ClearCellBlock(Vector3Int cellPos)
        {
            if (!occupiedCells.TryGetValue(cellPos, out var entriesAtCell) || entriesAtCell.Count == 0)
                return false;

            var uniqueEntries = new HashSet<BlockEntry>(entriesAtCell);

            foreach (var entry in uniqueEntries)
            {
                if (entry == null || entry.Asset == null)
                    continue;

                if (!PrefabUtility.IsPartOfPrefabAsset(entry.Asset))
                {
                    DestroyImmediate(entry.Asset.gameObject);
                }

                Vector3Int size = entry.Asset.BlockSize;

                foreach (var worldCell in ComputeBlockCells(entry.PivotCell, size, entry.Rotation))
                {
                    if (occupiedCells.TryGetValue(worldCell, out var list))
                    {
                        list.Remove(entry);
                        if (list.Count == 0)
                        {
                            occupiedCells.Remove(worldCell);
                        }
                    }
                }

                blockEntries.Remove(entry);
            }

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

        private IEnumerable<Vector3Int> ComputeBlockCells(
            Vector3Int pivotCell,
            Vector3Int size,
            BlockRotation rotation)
        {
            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    for (int z = 0; z < size.z; z++)
                    {
                        Vector3Int localOffset = new(
                            Mathf.FloorToInt(x - size.x / 2),
                            y,
                            Mathf.FloorToInt(z - size.z / 2)
                        );

                        Vector3Int rotatedOffset = ToyBox3DUtility.GetRotatedCellOffset(localOffset, rotation);
                        yield return pivotCell + rotatedOffset;
                    }
                }
            }
        }
        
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
                RegisterBlockEntry(entry);
            }

            initialized = true;
        }//
    }
#endif
}