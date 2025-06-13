using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace ToyBox3D
{
    public class ToyBoxBrowser : EditorWindow
    {
        public static ToyBoxBrowser ShowWindow() => GetWindow<ToyBoxBrowser>("ToyBox");

        private VisualTreeAsset mainUXML;
        private VisualTreeAsset prefabEntryTemplate;
        private ScrollView scrollView;
        private VisualElement selectedEntry;

        private Dictionary<VisualElement, ToyBlock> toyBlockPreviewDict;
        // Store callbacks for each VisualElement to unsubscribe properly
        private Dictionary<VisualElement, EditorApplication.CallbackFunction> previewCallbacks;

        private Button paintBrushButton;
        private Button eraseBrushButton;
        private Button selectToolButton;

        private Button rotateLeftButton;
        private Button rotateRightButton;


        private IntegerField layerTextField;
        private Button layerUpButton;
        private Button layerDownButton;

        private Button clearCellsButton;

        private ToolType currentTool = ToolType.Select;
        public ToolType CurrentTool => currentTool;

        private ToolbarPopupSearchField searchField;
        private ToyBlockCollection selectedCollection;

        public event Action OnClearCells;
        public event Action OnRotateBlockLeft;
        public event Action OnRotateBlockRight;
        public event Action<ToyBlock> OnBlockSelected;
        public event Action OnBlockDeselected;
        public event Action OnLayerIncremented;
        public event Action OnLayerDecremented;
        public event Action<int> OnLayerInput;

        private int currentLayer = 0;

        public void Init(
            Action onClearCells = null,
            Action onRotateLeft = null,
            Action onRotateRight = null,
            Action<ToyBlock> onBlockSelected = null,
            Action onBlockDeselected = null,
            Action onLayerIncremented = null,
            Action onLayerDecremented = null,
            Action<int> onLayerInput = null)
        {
            if (onClearCells != null)
                OnClearCells += onClearCells;

            if (onRotateLeft != null)
                OnRotateBlockLeft += onRotateLeft;

            if (onRotateRight != null)
                OnRotateBlockRight += onRotateRight;

            if (onBlockSelected != null)
                OnBlockSelected += onBlockSelected;

            if (onBlockDeselected != null)
                OnBlockDeselected += onBlockDeselected;

            if (onLayerIncremented != null)
                OnLayerIncremented += onLayerIncremented;

            if (onLayerDecremented != null)
                OnLayerDecremented += onLayerDecremented;

            if (onLayerInput != null)
                OnLayerInput += onLayerInput;
        }

        private void OnEnable()
        {
            mainUXML = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Editor/ToyBoxBrowser.uxml");
            prefabEntryTemplate = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Editor/ToyBoxBlockEntry.uxml");
            toyBlockPreviewDict = new Dictionary<VisualElement, ToyBlock>();
            previewCallbacks = new Dictionary<VisualElement, EditorApplication.CallbackFunction>();
        }

        private void OnDisable()
        {
            // Unsubscribe all preview callbacks to avoid leaks
            foreach (var callback in previewCallbacks.Values)
            {
                EditorApplication.update -= callback;
            }
            previewCallbacks.Clear();
        }

        public void UpdateLayerDisplay(int value)
        {
            if (layerTextField != null)
            {
                layerTextField.value = value;
            }

            currentLayer = value;
        }

        public void CreateGUI()
        {
            SetupWindow();
            SetupToolbar();
            PopulateBlocks();
        }

        private void SetupWindow()
        {
            VisualElement root = mainUXML.CloneTree();
            root.style.flexGrow = 1;
            rootVisualElement.Add(root);

            scrollView = rootVisualElement.Q<ScrollView>("PrefabScrollView");
            scrollView.Clear();

            string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/ToyBox3D/ToyBlocks" });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject gameObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (gameObject == null || !gameObject.TryGetComponent(out ToyBlock toyBlock)) continue;

                VisualElement entry = prefabEntryTemplate.CloneTree();
                VisualElement visualElement = entry.Q<VisualElement>("PrefabElement");

                // Subscribe to EditorApplication.update with a stored callback to unsubscribe later
                EditorApplication.CallbackFunction callback = null;
                callback = () =>
                {
                    if (TryAwaitPreview(gameObject, visualElement))
                    {
                        EditorApplication.update -= callback;
                        previewCallbacks.Remove(visualElement);
                    }
                };
                previewCallbacks[visualElement] = callback;
                EditorApplication.update += callback;

                entry.Q<Label>("LabelText").text = toyBlock.name;
                scrollView.Add(entry);
                toyBlockPreviewDict[entry] = toyBlock;

                entry.RegisterCallback<ClickEvent>(evt =>
                {
                    SelectEntry(entry);
                });
            }


            Slider sizeSlider = root.Q<Slider>("PrefabSizeSlider");
            sizeSlider.RegisterValueChangedCallback(evt =>
            {
                const float PREFAB_MIN_SCALE = 0.4f;
                const float LABEL_MIN_SCALE = 0.8f;
                const float LABEL_TEXT_SIZE = 14f;

                float sliderValue = evt.newValue;
                float t = sliderValue / 100f;

                float prefabScale = Mathf.Lerp(PREFAB_MIN_SCALE, 1f, t);
                float labelScale = Mathf.Lerp(LABEL_MIN_SCALE, 1f, t);

                foreach (var kvp in toyBlockPreviewDict)
                {
                    VisualElement entry = kvp.Key;
                    var prefabElement = entry.Q<VisualElement>("EntryElement");

                    float maxWidth = prefabElement.resolvedStyle.maxWidth.value;
                    float newWidth = maxWidth * prefabScale;
                    float newHeight = maxWidth * prefabScale;

                    prefabElement.style.width = newWidth;
                    prefabElement.style.height = newHeight;

                    var labelElement = entry.Q<Label>("LabelText");
                    labelElement.style.fontSize = labelScale * LABEL_TEXT_SIZE;
                }
            });
        }

        private void SetupToolbar()
        {
            paintBrushButton = rootVisualElement.Q<Button>("PaintBrush");
            eraseBrushButton = rootVisualElement.Q<Button>("EraseBrush");
            selectToolButton = rootVisualElement.Q<Button>("SelectTool");

            paintBrushButton.clicked += () => SetActiveTool(ToolType.Paint);
            eraseBrushButton.clicked += () => SetActiveTool(ToolType.Erase);
            selectToolButton.clicked += () => SetActiveTool(ToolType.Select);
            SetActiveTool(currentTool);

            rotateLeftButton = rootVisualElement.Q<Button>("RotateLeft");
            rotateRightButton = rootVisualElement.Q<Button>("RotateRight");

            layerTextField = rootVisualElement.Q<IntegerField>("LayerText");
            layerUpButton = rootVisualElement.Q<Button>("LayerUp");
            layerDownButton = rootVisualElement.Q<Button>("LayerDown");

            //searchField = rootVisualElement.Q<ToolbarPopupSearchField>("CollectionSearch");

            //searchField.value = "Search me";
            //searchField.menu.AppendAction("Action 1", action => Debug.Log("Action 1"));
            //searchField.menu.AppendAction("Action 2", action => Debug.Log("Action 2"));
            //searchField.RegisterValueChangedCallback(evt => Debug.Log("New search value: " + evt.newValue));
            // searchField.RegisterCallback<ClickEvent>(evt =>
            // {
            //     ShowCollectionSearchPopup();
            // });

            clearCellsButton = rootVisualElement.Q<Button>("ClearCells");


            clearCellsButton.clicked += () => OnClearCells?.Invoke();
            rotateLeftButton.clicked += () => OnRotateBlockLeft?.Invoke();
            rotateRightButton.clicked += () => OnRotateBlockRight?.Invoke();

            layerUpButton.clicked += () => OnLayerIncremented?.Invoke();
            layerDownButton.clicked += () => OnLayerDecremented?.Invoke();

            layerTextField.RegisterValueChangedCallback(evt =>
            {
                if (int.TryParse(evt.newValue.ToString(), out int value))
                {
                    OnLayerInput?.Invoke(value);
                }
            });

            UpdateLayerDisplay(currentLayer);
                        
            // refreshButton = rootVisualElement.Q<Button>("RefreshButton");
            // if (refreshButton != null)
            // {
            //     refreshButton.clicked += () => PopulatePrefabs();
            // }
        }

        private void PopulateBlocks()
        {
            if (scrollView == null)
                return;

            scrollView.Clear();
            toyBlockPreviewDict.Clear();

            // Unsubscribe previous preview callbacks when repopulating blocks
            foreach (var callback in previewCallbacks.Values)
            {
                EditorApplication.update -= callback;
            }
            previewCallbacks.Clear();

            string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { "Assets/ToyBox3D/ToyBlocks" });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject gameObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (gameObject == null || !gameObject.TryGetComponent(out ToyBlock toyBlock)) continue;

                VisualElement entry = prefabEntryTemplate.CloneTree();
                VisualElement visualElement = entry.Q<VisualElement>("PrefabElement");

                EditorApplication.CallbackFunction callback = null;
                callback = () =>
                {
                    if (TryAwaitPreview(gameObject, visualElement))
                    {
                        EditorApplication.update -= callback;
                        previewCallbacks.Remove(visualElement);
                    }
                };
                previewCallbacks[visualElement] = callback;
                EditorApplication.update += callback;

                entry.Q<Label>("LabelText").text = toyBlock.name;
                scrollView.Add(entry);
                toyBlockPreviewDict[entry] = toyBlock;

                entry.RegisterCallback<ClickEvent>(evt =>
                {
                    SelectEntry(entry);
                });
            }
        }

        private void SetActiveTool(ToolType tool)
        {
            currentTool = tool;

            paintBrushButton.RemoveFromClassList("active-tool");
            eraseBrushButton.RemoveFromClassList("active-tool");
            selectToolButton.RemoveFromClassList("active-tool");

            switch (tool)
            {
                case ToolType.Paint:
                    paintBrushButton.AddToClassList("active-tool");
                    break;
                case ToolType.Erase:
                    eraseBrushButton.AddToClassList("active-tool");
                    break;
                case ToolType.Select:
                    selectToolButton.AddToClassList("active-tool");
                    break;
            }
        }


        private void SelectEntry(VisualElement entry)
        {
            if (entry == null) return;

            if (!toyBlockPreviewDict.TryGetValue(entry, out ToyBlock toyBlock))
            {
                return;
            }

            DeselectEntry();
            selectedEntry = entry;

            var prefabElement = entry.Q<VisualElement>("PrefabElement");
            var labelSpace = entry.Q<VisualElement>("LabelSpace");

            prefabElement?.AddToClassList("selected-entry");
            labelSpace?.AddToClassList("selected-entry");

            prefabElement?.MarkDirtyRepaint();
            labelSpace?.MarkDirtyRepaint();

            OnBlockSelected?.Invoke(toyBlock);
        }

        private void DeselectEntry()
        {
            if (selectedEntry == null)
                return;

            OnBlockDeselected?.Invoke();
            
            var prefabElement = selectedEntry.Q<VisualElement>("PrefabElement");
            var labelSpace = selectedEntry.Q<VisualElement>("LabelSpace");

            prefabElement?.RemoveFromClassList("selected-entry");
            labelSpace?.RemoveFromClassList("selected-entry");

            prefabElement?.MarkDirtyRepaint();
            labelSpace?.MarkDirtyRepaint();

            selectedEntry = null;
        }


        private bool TryAwaitPreview(GameObject prefab, VisualElement visualElement)
        {
            Texture2D preview = AssetPreview.GetAssetPreview(prefab);
            if (preview != null)
            {
                visualElement.style.backgroundImage = new StyleBackground(preview);
                return true; // preview ready, unsubscribe
            }
            return false; // preview not ready yet
        }
    }
}
