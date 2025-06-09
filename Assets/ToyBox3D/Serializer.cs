// using UnityEditor;
// using UnityEditor.SceneManagement;
// using UnityEngine;
// using UnityEngine.SceneManagement;

// namespace ToyBox3D
// {
//     [InitializeOnLoad]
//     public static class ToyBox3DSceneHandler
//     {
//         static ToyBox3DSceneHandler()
//         {
//             EditorSceneManager.sceneSaving += OnSceneSaving;
//             EditorSceneManager.sceneOpened += OnSceneOpened;
//             AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
//             EditorApplication.delayCall += OnEditorReady;
//         }

//         private static void OnEditorReady()
//         {
//             Debug.Log("[ToyBox3D] Editor ready after domain reload.");
//             Deserialize();
//         }

//         private static void OnSceneSaving(Scene scene, string path)
//         {
//             Debug.Log($"[ToyBox3D] Scene saving: {scene.name} -> {path}");
//             Serialize();
//         }

//         private static void OnBeforeAssemblyReload()
//         {
//             Debug.Log("[ToyBox3D] Before domain reload.");
//             Serialize();
//         }

//         private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
//         {
//             Debug.Log($"[ToyBox3D] Scene opened: {scene.name} (Mode: {mode})");
//             Deserialize();
//         }

//         private static void Serialize()
//         {
//             var toyBoxes = Object.FindObjectsByType<ToyBox3D>(FindObjectsSortMode.None);
//             foreach (var toyBox in toyBoxes)
//             {
//                 Debug.Log($"[ToyBox3D] Serializing: {toyBox.name}");
//                 EditorUtility.SetDirty(toyBox); 
//             }
//         }

//         private static void Deserialize()
//         {
//             var toyBoxes = Object.FindObjectsByType<ToyBox3D>(FindObjectsSortMode.None);
//             foreach (var toyBox in toyBoxes)
//             {
//                 Debug.Log($"[ToyBox3D] Deserializing: {toyBox.name}");
//                 toyBox.Deserialize();
//                 EditorUtility.SetDirty(toyBox); 
//             }
//         }
//     }
// }
