#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ToyBox3D
{
    [InitializeOnLoad]
    [CustomEditor(typeof(ToyBox3D))]
    public class ToyBox3DEditor : Editor
    {
        private struct FrameContext
        {
            public Camera Camera;
            public Vector3 MouseIntersect;
            public Vector3 ForwardIntersect;
            public Vector3Int SelectedCell;
            public bool CanInsertBlock;
        }

        private ToyBox3D toyBox => (ToyBox3D)target;
        private ToyBoxBrowser browser;
        private GridRender gridRender;
        private Plane worldPlane;
        private VisualTreeAsset uxml;

        [NonSerialized]
        private BlockRotation blockRotation;

        [NonSerialized]
        private ToyBlock selectedBlock;

        [NonSerialized]
        private Vector3Int? lastCellSelection;
        private int currentLayer = 0;
        
        // Area selection
        private bool selecting = false;
        private Color selectedAreaColor;
        private Material selectedAreaMaterial;
        private Vector3 selectionStart;
        private Vector3 selectionEnd;
        private Vector3Int selectionStartGridIdx;
        private Vector3Int selectionEndGridIdx;
        private Render selectionRender;

        public override VisualElement CreateInspectorGUI()
        {
            // Load the UXML (assuming it's in Editor folder or Resources)
            uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Editor/ToyBoxInspector.uxml");


            // Create the root visual element
            VisualElement root = new();

            if (uxml != null)
            {
                uxml.CloneTree(root);
            }

            else
            {
                root.Add(new Label("UXML layout not found."));
            }

            return root;
        }

        private void OnEnable()
        {
            browser = EditorWindow.GetWindow<ToyBoxBrowser>();

            if (!EditorWindow.HasOpenInstances<ToyBoxBrowser>())
            {
                browser = ToyBoxBrowser.ShowWindow();
            }

            browser.Init(
                onClearCells: ClearAllCells,
                onRotateLeft: RotateBlockLeft,
                onRotateRight: RotateBlockRight,
                onBlockSelected: SelectToyBlock,
                onBlockDeselected: DeselectToyBlock,
                onLayerIncremented: () => ChangeLayer(currentLayer + 1),
                onLayerDecremented: () => ChangeLayer(currentLayer - 1),
                onLayerInput: (value) => ChangeLayer(value)
            );

            gridRender = new();

            ChangeLayer(0);

            gridRender.BuildQuadrantGridRender(
                toyBox.CellScale,
                toyBox.QuadrantSize,
                toyBox.QuadrantGridColor);

            gridRender.BuildCellGridRender(
                toyBox.CellScale,
                toyBox.CellGridColor);
            
            // TODO: Make these customisable?
            selectedAreaColor = new Color(0.2f, 0.2f, 0.5f, 0.5f);
            selectedAreaMaterial = new Material(Shader.Find("Custom/QuadShader"))
            {
                color = selectedAreaColor
            };
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
        }

        private void OnDisable()
        {
            gridRender?.Destroy();
        }

        void OnSceneGUI()
        {
            if (!toyBox || !TryGetActiveScene(out var sceneView)) return;

            var camera = sceneView.camera;
            Vector3 mouseIntersect = GetMouseIntersection(Event.current.mousePosition);
            Vector3 forwardIntersect = GetForwardIntersection(camera);
            Vector3Int selectedCell = toyBox.WorldToCell(mouseIntersect);
            selectedCell.y = currentLayer;

            bool isOccupied = true;

            if (selectedCell != lastCellSelection && selectedBlock)
            {
                if (toyBox.CanInsertBlock(selectedCell, selectedBlock.BlockSize, blockRotation))
                {
                    isOccupied = false;
                }

                lastCellSelection = selectedCell;
            }

            var context = new FrameContext
            {
                Camera = camera,
                MouseIntersect = mouseIntersect,
                ForwardIntersect = forwardIntersect,
                SelectedCell = selectedCell,
                CanInsertBlock = isOccupied,
            };

            HandleInput(context);
            HandleRender(context);

            SceneView.RepaintAll();
        }

        private void HandleInput(FrameContext ctx)
        {
            Event e = Event.current;
            bool used = false;
            
            // Common
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Q)
                {
                    RotateBlockRight();
                    used = true;
                }
                else if (e.keyCode == KeyCode.E)
                {
                    RotateBlockLeft();
                    used = true;
                }
                else if (e.keyCode == KeyCode.V && e.control)
                {
                    Paste();
                    used = true;
                }
            }
            
            // Tool specific
            if (browser.CurrentTool == ToolType.Paint)
            {
                if (e.type == EventType.MouseDown)
                {
                    if (e.button == 0)
                    {
                        ApplyEntryToCell(ctx);
                        used = true;
                    }
                }
            } else if (browser.CurrentTool == ToolType.Select)
            {
                if (e.type == EventType.KeyDown)
                {
                    if (e.keyCode == KeyCode.C && e.control)
                    {
                        Copy();
                        used = true;
                    }
                }
                else if (e.type == EventType.MouseDown)
                {
                    if (e.button == 0)
                    {
                        // Debug.LogFormat("Select start: {0}", ctx.MouseIntersect);
                        selectionStart = ctx.MouseIntersect;
                        selectionEnd = ctx.MouseIntersect;
                        selectionStartGridIdx = Vector3Int.FloorToInt(selectionStart);
                        selectionEndGridIdx = Vector3Int.FloorToInt(selectionEnd);

                        BuildSelectedAreaMesh(selectionStart, selectionEnd);

                        selecting = true;
                        used = true;
                    }
                }
                else if (e.type == EventType.MouseUp)
                {
                    if (e.button == 0)
                    {
                        selecting = false;
                        Debug.LogFormat("Selected area {0} -> {1}", selectionStartGridIdx, selectionEndGridIdx);

                        // TODO: Move this somewhere else
                        // Get selected assets
                        HashSet<ToyBox3D.BlockEntry> selected = new HashSet<ToyBox3D.BlockEntry>();
                        Vector3Int start = new Vector3Int(
                            Math.Min(selectionStartGridIdx.x, selectionEndGridIdx.x),
                            Math.Min(selectionStartGridIdx.y, selectionEndGridIdx.y),
                            Math.Min(selectionStartGridIdx.z, selectionEndGridIdx.z)
                        );
                        Vector3Int end = new Vector3Int(
                            Math.Max(selectionStartGridIdx.x, selectionEndGridIdx.x),
                            Math.Max(selectionStartGridIdx.y, selectionEndGridIdx.y),
                            Math.Max(selectionStartGridIdx.z, selectionEndGridIdx.z)
                        );
                        for (int x=start.x; x<=end.x; ++x)
                        {
                            for (int y=start.y; y<=end.y; ++y)
                            {
                                for (int z=start.z; z<=end.z; ++z)
                                {
                                    Vector3Int cell = new Vector3Int(x, y, z);
                                    foreach (ToyBox3D.BlockEntry entry in toyBox.GetBlockEntriesAtCell(cell))
                                    {
                                        selected.Add(entry);
                                    }
                                }
                            }
                        }
                        foreach (ToyBox3D.BlockEntry entry in selected)
                        {
                            Debug.LogFormat("{0} at {1}", entry.Asset.name, entry.Cell);
                        }
                        
                        used = true;
                    }
                }
                else if (e.type == EventType.MouseDrag)
                {
                    if (e.button == 0)
                    {
                        // Debug.LogFormat("Select drag: {0}", ctx.MouseIntersect);
                        selectionEnd = ctx.MouseIntersect;
                        Vector3Int idx = Vector3Int.FloorToInt(selectionEnd);
                        bool buildMesh = idx != selectionEndGridIdx;
                        selectionEndGridIdx = idx;
                        if (buildMesh)
                        {
                            BuildSelectedAreaMesh(selectionStart, selectionEnd);
                        }
                        used = true;
                    }
                }
            } else if (browser.CurrentTool == ToolType.Erase)
            {
                // TODO
            }

            if (e.type == EventType.ScrollWheel && e.shift)
            {
                Debug.Log(e.delta);
                if (e.delta.x > 0)
                {
                    ChangeLayer(currentLayer - 1);
                }
                else if (e.delta.x < 0)
                {
                    ChangeLayer(currentLayer + 1);
                }

                used = true;
                return;
            }

            // Only consume the event if it was actually used
            if (used)
            {
                e.Use();
            }
        }

        private bool ApplyEntryToCell(FrameContext ctx)
        {
            if (ctx.SelectedCell == null || !selectedBlock)
                return false;

            return toyBox.TryInsertBlock(ctx.SelectedCell, blockRotation, selectedBlock);
        }

        // private bool ClearEntryFromCell(FrameContext ctx)
        // {
        //     if (ctx.SelectedCell == null || ctx.SelectedBlock == null)
        //         return false;

        //     if (browser.CurrentTool != ToolType.Erase)
        //         return false;

        //     return toyBox.ClearCellBlock(ctx.SelectedCell.Value);
        // }

        private int ChangeLayer(int layer)
        {
            worldPlane = new(Vector3.up, -layer);
            browser.UpdateLayerDisplay(layer);
            return currentLayer = layer;
        }

        private void ClearAllCells()
        {
            Debug.Log("Clearing Cells");
            toyBox.ClearAllBlocks();
        }

        private Vector3 GetMouseIntersection(Vector3 mousePos)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(mousePos);
            Vector3 rayIntersect = Vector3.zero;

            if (worldPlane.Raycast(ray, out float mousePoint))
            {
                rayIntersect = ray.GetPoint(mousePoint);
            }

            return rayIntersect;
        }

        private Vector3 GetForwardIntersection(Camera camera)
        {
            Ray ray = new(camera.transform.position, camera.transform.forward);
            Vector3 forwardIntersect = Vector3.zero;

            if (worldPlane.Raycast(ray, out float cameraPoint))
            {
                forwardIntersect = ray.GetPoint(cameraPoint);
            }

            return forwardIntersect;
        }

        private bool TryGetActiveScene(out SceneView sceneView)
        {
            sceneView = SceneView.lastActiveSceneView;
            return sceneView;
        }

        private void HandleRender(FrameContext ctx)
        {
            Vector3 cellPivot = toyBox.GetClosestCellPivot(ctx.MouseIntersect);
            cellPivot.y = currentLayer;

            Vector3 quadrantPivot = toyBox.GetClosestQuadrantPivot(ctx.ForwardIntersect);
            quadrantPivot.y = currentLayer;

            gridRender.ModifyCellGridRender(cellPivot);
            gridRender.ModifyQuadrentGridRender(quadrantPivot);

            gridRender.DrawCellGridRender(ctx.Camera);
            gridRender.DrawQuadrantGridRender(ctx.Camera);

            if (selecting)
            {
                DrawSelectedAreaMesh();
            }

            if (browser.CurrentTool == ToolType.Paint)
            {
                if (selectedBlock)
                {
                    gridRender.ModifySelectedCellRender(
                        ctx.SelectedCell,
                        selectedBlock.BlockSize,
                        blockRotation);

                    gridRender.ModifySelectedToyBlock(
                        ctx.SelectedCell,
                        selectedBlock.BlockSize,
                        blockRotation);

                    gridRender.DrawSelectedCellRender(ctx.Camera);
                    gridRender.DrawSelectedToyBlock(ctx.Camera);

                    //DrawSelectedCells(ctx.SelectedCell.Value, selectedBlock.BlockSize, blockRotation);
                }
            } else if (browser.CurrentTool == ToolType.Select)
            {
                
            }
        }

        private void RotateBlockRight()
        {
            blockRotation = (BlockRotation)(((int)blockRotation + 90) % 360);
            Debug.Log(blockRotation);
        }

        private void RotateBlockLeft()
        {
            blockRotation = (BlockRotation)(((int)blockRotation + 270) % 360); // +270 == -90 mod 360
            Debug.Log(blockRotation);
        }

        private void BuildSelectedAreaMesh(Vector3 start, Vector3 end)
        {
            // Debug.LogFormat("Build mesh: {0} -> {1}", selectionStartGridIdx, selectionEndGridIdx);
            if (start.x <= end.x)
            {
                start.x = Mathf.Round(start.x - 0.5f);
                end.x = Mathf.Round(end.x + 0.5f);
            }
            else
            {
                start.x = Mathf.Round(start.x + 0.5f);
                end.x = Mathf.Round(end.x - 0.5f);
            }
            if (start.z <= end.z)
            {
                start.z = Mathf.Round(start.z - 0.5f);
                end.z = Mathf.Round(end.z + 0.5f);
            }
            else
            {
                start.z = Mathf.Round(start.z + 0.5f);
                end.z = Mathf.Round(end.z - 0.5f);
            }
            
            Vector3 centrePoint = start + (end - start) * 0.5f;
            Vector2 size = new Vector3(
                Mathf.Abs(end.x - start.x),
                Mathf.Abs(end.z - start.z)
            );
            Mesh mesh = ToyBox3DUtility.BuildQuadMesh(size, selectedAreaColor);
            selectionRender = new Render(mesh, selectedAreaMaterial, new Matrix(Matrix4x4.TRS(centrePoint, Quaternion.identity, Vector3.one)));
        }

        private void DrawSelectedAreaMesh()
        {
            selectionRender.Draw(SceneView.lastActiveSceneView.camera, new Matrix(Matrix4x4.identity));
        }

        private void Copy()
        {
            Debug.Log("Copy");
        }
        
        private void Paste()
        {
            Debug.Log("Paste");
        }

        private void SelectToyBlock(ToyBlock toyBlock)
        {
            selectedBlock = toyBlock;

            if (toyBlock != null)
            {
                gridRender.BuildSelectedCellRender(
                    toyBox.CellScale,
                    selectedBlock.BlockSize,
                    toyBox.SelectedCellColor);
                    
                gridRender.BuildSelectedBlockRender(selectedBlock);
            }
        }

        private void DeselectToyBlock()
        {
            selectedBlock = null;
        }

        private void DrawSelectedCells(Vector3Int baseCell, Vector3Int size, BlockRotation rotation)
        {
            Vector3 mid = baseCell + new Vector3(0.5f, 0.5f, 0.5f);

            for (int x = 0; x < size.x; x++)
            {
                for (int z = 0; z < size.z; z++)
                {
                    Vector3Int localOffset = new(
                        Mathf.FloorToInt(x - size.x / 2),
                        0,
                        Mathf.FloorToInt(z - size.z / 2)
                    );

                    Vector3Int rotatedSize = ToyBox3DUtility.RotateCellOffset(localOffset, rotation);

                    Vector3 finalPos = rotatedSize + mid;

                    Handles.color = Color.green;
                    Handles.DrawWireCube(finalPos, Vector3.one);
                }

            }
        }
    }
    
#endif
}