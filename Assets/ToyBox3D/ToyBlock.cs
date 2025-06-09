#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;

namespace ToyBox3D
{

    [ExecuteAlways]
    [RequireComponent(typeof(MeshRenderer), typeof(MeshFilter))]
    public class ToyBlock : MonoBehaviour
    {
        [SerializeField] private Vector3Int blockSize = new(1, 1, 1);
        public Vector3Int BlockSize => blockSize;
        [SerializeField] private Color wireColor = Color.green;
        private Material wireMaterial;
        private Mesh _wireCubeMesh;
        private Mesh _gridMesh;
        private Matrix4x4 cubeMatrix;
        private Matrix4x4 gridMatrix;

        private void OnEnable()
        {
#if UNITY_EDITOR
            SceneView.duringSceneGui += OnSceneGUI;

            BuildWireMesh();
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            SceneView.duringSceneGui -= OnSceneGUI;
            CleanUp();
#endif
        }

#if UNITY_EDITOR
        private void OnSceneGUI(SceneView sceneView)
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null || !stage.IsPartOfPrefabContents(gameObject))
                return;

            Graphics.DrawMesh(
                _wireCubeMesh,
                cubeMatrix,
                wireMaterial,
                0, // layer
                sceneView.camera
            );

            Graphics.DrawMesh(
                _gridMesh,
                gridMatrix,
                wireMaterial,
                0, // layer
                sceneView.camera
            );
        }

        private void BuildWireMesh()
        {
            CleanUp();

            _wireCubeMesh = ToyBox3DUtility.BuildWireCubeMesh(blockSize, wireColor);

            _gridMesh = ToyBox3DUtility.BuildGridLineMesh(
                Vector2.one,
                new(blockSize.x, blockSize.z),
                color: wireColor
            );

            Vector3 offset = new(
                blockSize.x % 2 != 0 ? -0.5f : 0f,
                0f,
                blockSize.z % 2 != 0 ? -0.5f : 0f
            );

            gridMatrix = Matrix4x4.TRS(
                offset,
                Quaternion.identity,
                Vector3.one
            );

            cubeMatrix = Matrix4x4.TRS(
                offset,
                Quaternion.identity, 
                Vector3.one 
            );



            Shader shader = Shader.Find("Unlit/Color"); // For URP
            if (shader == null)
                shader = Shader.Find("Standard"); // Fallback for built-in

            wireMaterial = new(shader)
            {
                color = wireColor
            };
        }


        void OnValidate()
        {
            blockSize.x = Mathf.Max(1, blockSize.x);
            blockSize.y = Mathf.Max(1, blockSize.y);
            blockSize.z = Mathf.Max(1, blockSize.z);

#if UNITY_EDITOR
            if (!Application.isPlaying && this != null)
                BuildWireMesh();
#endif
        }

        void CleanUp()
        {
            if (_wireCubeMesh != null)
                DestroyImmediate(_wireCubeMesh);
            if (wireMaterial != null)
                DestroyImmediate(wireMaterial);
            if (_gridMesh != null)
                DestroyImmediate(_gridMesh);
        }
#endif
    }
}