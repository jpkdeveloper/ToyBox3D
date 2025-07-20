#if UNITY_EDITOR
using System;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
#endif
using UnityEngine;

namespace ToyBox3D
{

    [DisallowMultipleComponent]
    [ExecuteAlways]
    [AddComponentMenu("")]
    public class ToyBlock : MonoBehaviour
    {
        [SerializeField] private Vector3Int blockSize = new(1, 1, 1);
        [SerializeField] private Vector3 bounds = Vector3.zero;
        [SerializeField] private Color wireColor = Color.green;
        [SerializeField][HideInInspector] private BlockRotation blockRotation;

        public Vector3 Bounds => bounds;
        public Color WireColor => wireColor;
        public Vector3Int BlockSize => blockSize;

        public void SetBounds(Vector3 bounds)
        {
            this.bounds = bounds;
        }

        void OnValidate()
        {
            blockSize.x = Mathf.Max(1, blockSize.x);
            blockSize.y = Mathf.Max(1, blockSize.y);
            blockSize.z = Mathf.Max(1, blockSize.z);
        }
    }
}