using UnityEditor;
using UnityEngine;
using ToyBox3D;
using UnityEditor.SceneManagement;

[CustomEditor(typeof(ToyBlock))]
public class ToyBlockEditor : Editor
{
    private Material wireMaterial;
    private Mesh wireCubeMesh;
    private Mesh gridMesh;

    private void OnEnable()
    {
        BuildWireMesh();
        Tools.hidden = true;
    }

    private void OnDisable()
    {
        CleanUp();
        Tools.hidden = false;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (GUILayout.Button("Rebuild Wire Mesh"))
        {
            BuildWireMesh();
            SceneView.RepaintAll();
        }
    }

    private void OnSceneGUI()
    {
        ToyBlock toyBlock = (ToyBlock)target;

        var stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (stage == null || !stage.IsPartOfPrefabContents(toyBlock.gameObject))
            return;

        SceneView sceneView = SceneView.currentDrawingSceneView;
        if (sceneView == null)
            return;


        Matrix4x4 matrix = Matrix4x4.TRS(toyBlock.Bounds, Quaternion.identity, Vector3.one);

        Camera cam = sceneView.camera;
        if (cam)
        {
            Graphics.DrawMesh(wireCubeMesh, matrix, wireMaterial, 0, cam);
            Graphics.DrawMesh(gridMesh, matrix, wireMaterial, 0, cam);
        }

        Handles.color = Color.yellow;
        Vector3 worldOffset = toyBlock.transform.position + toyBlock.Bounds;

        EditorGUI.BeginChangeCheck();
        Vector3 newHandlePos = Handles.PositionHandle(worldOffset, Quaternion.identity);
        if (EditorGUI.EndChangeCheck())
        {
            Undo.RecordObject(toyBlock, "Move Gizmo Offset");
            toyBlock.SetBounds(ToyBox3DUtility.RoundVector(newHandlePos - toyBlock.transform.position));
            BuildWireMesh();
            EditorUtility.SetDirty(toyBlock);
        }
    }


    private void BuildWireMesh()
    {
        var toyBlock = (ToyBlock)target;

        CleanUp();

        wireCubeMesh = ToyBox3DUtility.BuildWireCubeMesh(toyBlock.BlockSize, toyBlock.WireColor);
        gridMesh = ToyBox3DUtility.BuildGridLineMesh(Vector2.one, new Vector2Int(toyBlock.BlockSize.x, toyBlock.BlockSize.z), toyBlock.WireColor);

        Shader shader = Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
        wireMaterial = new Material(shader) { color = toyBlock.WireColor };
    }

    private void CleanUp()
    {
        if (wireCubeMesh) DestroyImmediate(wireCubeMesh);
        if (gridMesh) DestroyImmediate(gridMesh);
        if (wireMaterial) DestroyImmediate(wireMaterial);
    }

    
}
