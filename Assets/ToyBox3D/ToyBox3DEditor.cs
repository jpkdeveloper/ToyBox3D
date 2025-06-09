#if UNITY_EDITOR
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
            public Vector3Int? SelectedCell;
            public ToyBlock SelectedBlock;
            public BlockRotation BlockRotation;
        }//


        private ToyBox3D toyBox => (ToyBox3D)target;
        private ToyBoxBrowser browser;
        private GridRender render;
        private Plane worldPlane;
        private VisualTreeAsset uxml;
        private BlockRotation blockRotation;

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
            browser = ToyBoxBrowser.ShowWindow();

            browser.Init(
                onClearCells: () => ClearAllCells(),
                onRotateLeft: () => RotateBlockLeft(),
                onRotateRight: () => RotateBlockRight()
            );

            render = new(toyBox);

            worldPlane = new(Vector3.up, Vector3.zero);
            render.BuildQuadrantGridRender();
            render.BuildCellGridRender();
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
        }

        private void OnDisable()
        {
            render?.Destroy();
        }



        void OnSceneGUI()
        {
            if (!toyBox || !TryGetActiveScene(out var sceneView)) return;

            var camera = sceneView.camera;
            Vector3 mouseIntersect = GetMouseIntersection(Event.current.mousePosition);
            Vector3 forwardIntersect = GetForwardIntersection(camera);
            Vector3Int selectedCell = GetSelectedCell(mouseIntersect);
            browser.TryGetSelectedEntry(out var block);

            var context = new FrameContext
            {
                Camera = camera,
                MouseIntersect = mouseIntersect,
                ForwardIntersect = forwardIntersect,
                SelectedCell = selectedCell,
                SelectedBlock = block,
                BlockRotation = blockRotation,
            };

            HandleRebuild(context);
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
            if (ctx.SelectedCell == null || ctx.SelectedBlock == null)
                return false;

            if (browser.CurrentTool != ToolType.Paint)
                return false;

            return toyBox.TryInsertBlock(ctx.SelectedCell.Value, ctx.BlockRotation, ctx.SelectedBlock);
        }

        // private bool ClearEntryFromCell(FrameContext ctx)
        // {
        //     if (ctx.SelectedCell == null || ctx.SelectedBlock == null)
        //         return false;

        //     if (browser.CurrentTool != ToolType.Erase)
        //         return false;

        //     return toyBox.ClearCellBlock(ctx.SelectedCell.Value);
        // }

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

        private Vector3Int GetSelectedCell(Vector3 mouseIntersect)
        {
            int x = Mathf.FloorToInt(mouseIntersect.x / toyBox.CellScale.x);
            int y = 0;
            int z = Mathf.FloorToInt(mouseIntersect.z / toyBox.CellScale.z);

            return new Vector3Int(x, y, z);
        }

        private void HandleRebuild(FrameContext ctx)
        {
            // // //TODO: Make a 3D wire grid setup for this
            if (ctx.SelectedBlock != null)
            {
                render.BuildSelectedCell(ctx.SelectedBlock.BlockSize);
            }

            else render.BuildSelectedCell(Vector3Int.one);
        }

        private void HandleRender(FrameContext ctx)
        {
            //Quaternion currentRot = ToyBox3DUtility.RotateCellOffset(ctx.BlockRotation);

            render.MoveQuadrentGridRender(ctx.ForwardIntersect);
            render.MoveCellGridRender(ctx.MouseIntersect);
            render.DrawQuadrantGridRender(ctx.Camera);
            render.DrawCellGridRender(ctx.Camera);

            if (ctx.SelectedBlock != null)
            {
                render.ModifySelectedCellRender(ctx.SelectedCell, ctx.SelectedBlock.BlockSize, Quaternion.identity);
                //render.DrawSelectedCellRender(ctx.Camera);
                DrawSelectedCells(ctx.SelectedCell.Value, ctx.SelectedBlock.BlockSize, ctx.BlockRotation);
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