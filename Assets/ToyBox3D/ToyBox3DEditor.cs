#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
            browser = ToyBoxBrowser.GetWindow<ToyBoxBrowser>();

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

            if (selectedCell != lastCellSelection && selectedBlock != null)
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

            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Q) // Shift+R
                {
                    RotateBlockRight();
                    e.Use();
  
                }
                else if (e.keyCode == KeyCode.E) // Shift+E
                {
                    RotateBlockLeft();
                    e.Use();
                }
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

                e.Use(); // Prevent Unity from also zooming the scene
                return;
            }

            // Only respond to left or right mouse button on mouse down or drag
            if (e.type != EventType.MouseDown && e.type != EventType.MouseDrag)
                return;

            bool used = false;

            switch (e.button)
            {
                case 0:
                    used = HandleLeftClick(e, ctx);
                    break;
                case 1:
                    used = HandleRightClick(e, ctx);
                    break;
            }

            // Only consume the event if it was actually used
            if (used)
                e.Use();
        }
        private bool HandleLeftClick(Event e, FrameContext ctx)
        {
            if (!IsValidClickEvent(e, out bool isCtrlClick))
                return false;

            if (isCtrlClick) { }
            //ClearEntryFromCell(ctx);
            else
                ApplyEntryToCell(ctx);

            return true;
        }

        private bool HandleRightClick(Event e, FrameContext ctx)
        {
            // Implement right-click behavior if needed
            return false;
        }

        private bool IsValidClickEvent(Event e, out bool isCtrlClick)
        {
            isCtrlClick = e.control;
            return e.button == 0 && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag);
        }

        private bool ApplyEntryToCell(FrameContext ctx)
        {
            if (ctx.SelectedCell == null || selectedBlock == null)
                return false;

            if (browser.CurrentTool != ToolType.Paint)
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
            return sceneView != null;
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

            if (selectedBlock != null)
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