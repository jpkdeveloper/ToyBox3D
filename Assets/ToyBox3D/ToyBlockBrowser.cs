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
        private VisualTreeAsset blockEntryTemplate;
        private VisualTreeAsset directoryEntryTemplate;

        private ScrollView scrollView;
        private VisualElement selectedEntry;

        private Dictionary<VisualElement, ToyBlock> toyBlockPreviewDict;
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

        private ToolbarSearchField searchField;
        private ToolbarSearchField blockSearchField;
        private VisualElement searchResultsContainer;
        private List<string> allToyBlockDirs;

        private int currentLayer = 0;

        public event Action OnClearCells;
        public event Action OnRotateBlockLeft;
        public event Action OnRotateBlockRight;
        public event Action<ToyBlock> OnBlockSelected;
        public event Action OnBlockDeselected;
        public event Action OnLayerIncremented;
        public event Action OnLayerDecremented;
        public event Action<int> OnLayerInput;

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
            LoadAssets();
            toyBlockPreviewDict = new Dictionary<VisualElement, ToyBlock>();
            previewCallbacks = new Dictionary<VisualElement, EditorApplication.CallbackFunction>();
        }

        private void OnDisable()
        {
            UnsubscribePreviewCallbacks();
        }

        public void CreateGUI()
        {
            SetupWindow();
            SetupToolbar();
        }

        public void UpdateLayerDisplay(int value)
        {
            if (layerTextField != null)
            {
                layerTextField.value = value;
            }
            currentLayer = value;
        }

        // ---------- Setup Methods ----------

        private void LoadAssets()
        {
            mainUXML = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Editor/ToyBoxBrowser.uxml");
            blockEntryTemplate = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Editor/BlockEntry.uxml");
            directoryEntryTemplate = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Editor/DirectoryEntry.uxml");
        }

        private void SetupWindow()
        {
            VisualElement root = mainUXML.CloneTree();
            root.style.flexGrow = 1;
            rootVisualElement.Add(root);

            scrollView = rootVisualElement.Q<ScrollView>("PrefabScrollView");
            scrollView.Clear();

            allToyBlockDirs = GetToyBlockDirectories();

            SetupSizeSlider(root);
        }

        private void SetupSizeSlider(VisualElement root)
        {
            Slider sizeSlider = root.Q<Slider>("PrefabSizeSlider");
            sizeSlider.RegisterValueChangedCallback(evt =>
            {
                const float PREFAB_MIN_SCALE = 0.4f;
                const float LABEL_MIN_SCALE = 0.8f;
                const float LABEL_TEXT_SIZE = 14f;

                float t = evt.newValue / 100f;

                float prefabScale = Mathf.Lerp(PREFAB_MIN_SCALE, 1f, t);
                float labelScale = Mathf.Lerp(LABEL_MIN_SCALE, 1f, t);

                foreach (var kvp in toyBlockPreviewDict)
                {
                    VisualElement entry = kvp.Key;
                    var prefabElement = entry.Q<VisualElement>("BlockEntry");

                    float maxWidth = prefabElement.resolvedStyle.maxWidth.value;
                    float newSize = maxWidth * prefabScale;

                    prefabElement.style.width = newSize;
                    prefabElement.style.height = newSize;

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

            searchField = rootVisualElement.Q<ToolbarSearchField>("CollectionSearchField");
            searchResultsContainer = rootVisualElement.Q<VisualElement>("CollectionSearchResults");
            searchResultsContainer.style.display = DisplayStyle.None;

            blockSearchField = rootVisualElement.Q<ToolbarSearchField>("BlockSearchField");

            clearCellsButton = rootVisualElement.Q<Button>("ClearCells");

            RegisterToolbarCallbacks();
        }

        private void RegisterToolbarCallbacks()
        {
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

            blockSearchField.RegisterValueChangedCallback(evt =>
            {
                FilterBlockEntries(evt.newValue);
            });

            //TODO: some state logic need to figure out
            searchField.RegisterValueChangedCallback(evt =>
            {
                PopulateDirectoryResults(evt.newValue);
            });

            searchField.RegisterCallback<FocusInEvent>(_ =>
            {
                PopulateDirectoryResults(searchField.value);
            });

            searchField.RegisterCallback<FocusOutEvent>(_ =>
            {
                Debug.Log("CALLED");
                EditorApplication.delayCall += () =>
                {
                    var focused = rootVisualElement.panel?.focusController?.focusedElement;

                    if (!HierarchyFocus(searchResultsContainer, focused))
                    {
                        searchResultsContainer.Clear();
                        searchResultsContainer.style.display = DisplayStyle.None;
                        Debug.Log("EXIT");
                    }
                };
            });
        }


        // ---------- Populate Methods ----------

        private void PopulateBlockEntries(string directoryPath)
        {
            if (scrollView == null)
                return;

            scrollView.Clear();
            toyBlockPreviewDict.Clear();
            UnsubscribePreviewCallbacks();

            string[] guids = AssetDatabase.FindAssets("t:GameObject", new[] { directoryPath });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject gameObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (gameObject == null || !gameObject.TryGetComponent(out ToyBlock toyBlock)) continue;

                VisualElement entry = blockEntryTemplate.CloneTree();
                VisualElement visualElement = entry.Q<VisualElement>("BlockImage");

                AddBlockPreviewCallback(gameObject, visualElement);

                entry.Q<Label>("LabelText").text = toyBlock.name;
                scrollView.Add(entry);
                toyBlockPreviewDict[entry] = toyBlock;

                entry.RegisterCallback<ClickEvent>(_ => SelectBlockEntry(entry));
            }

            FilterBlockEntries(blockSearchField?.value ?? string.Empty);
        }

        private void AddBlockPreviewCallback(GameObject prefab, VisualElement visualElement)
        {
            EditorApplication.CallbackFunction callback = null;
            callback = () =>
            {
                if (TryAwaitPreview(prefab, visualElement))
                {
                    EditorApplication.update -= callback;
                    previewCallbacks.Remove(visualElement);
                }
            };
            previewCallbacks[visualElement] = callback;
            EditorApplication.update += callback;
        }

        private void PopulateDirectoryResults(string filter)
        {
            searchResultsContainer.Clear();

            bool hasResults = false;

            foreach (string dir in allToyBlockDirs)
            {
                if (string.IsNullOrEmpty(filter) || dir.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hasResults = true;

                    VisualElement entry = directoryEntryTemplate.Instantiate();
                    Button button = entry.Q<Button>("DirectoryEntry");
                    button.text = dir;

                    button.RegisterCallback<ClickEvent>(_ =>
                    {
                        searchField.value = dir;
                        PopulateBlockEntries(dir);
                        searchResultsContainer.style.display = DisplayStyle.None;
                    });

                    searchResultsContainer.Add(entry);
                }
            }

            searchResultsContainer.style.display = hasResults ? DisplayStyle.Flex : DisplayStyle.None;
        }

        // ---------- Selection Methods ----------

        private void SelectBlockEntry(VisualElement entry)
        {
            if (entry == null) return;
            if (!toyBlockPreviewDict.TryGetValue(entry, out ToyBlock toyBlock)) return;

            DeselectBlockEntry();

            selectedEntry = entry;

            var prefabElement = entry.Q<VisualElement>("BlockEntry");
            var labelSpace = entry.Q<VisualElement>("LabelSpace");

            prefabElement?.AddToClassList("selected-entry");
            labelSpace?.AddToClassList("selected-entry");

            prefabElement?.MarkDirtyRepaint();
            labelSpace?.MarkDirtyRepaint();

            OnBlockSelected?.Invoke(toyBlock);
        }

        private void DeselectBlockEntry()
        {
            if (selectedEntry == null)
                return;

            OnBlockDeselected?.Invoke();

            var prefabElement = selectedEntry.Q<VisualElement>("BlockEntry");
            var labelSpace = selectedEntry.Q<VisualElement>("LabelSpace");

            prefabElement?.RemoveFromClassList("selected-entry");
            labelSpace?.RemoveFromClassList("selected-entry");

            prefabElement?.MarkDirtyRepaint();
            labelSpace?.MarkDirtyRepaint();

            selectedEntry = null;
        }

        // ---------- Helper Methods ----------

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

        private List<string> GetToyBlockDirectories()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab");
            HashSet<string> directories = new();

            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null && prefab.GetComponent<ToyBlock>() != null)
                {
                    string dir = System.IO.Path.GetDirectoryName(path);
                    directories.Add(dir);
                }
            }

            List<string> result = new(directories);
            result.Sort();
            return result;
        }

        private void UnsubscribePreviewCallbacks()
        {
            foreach (var callback in previewCallbacks.Values)
            {
                EditorApplication.update -= callback;
            }
            previewCallbacks.Clear();
        }

        private bool TryAwaitPreview(GameObject prefab, VisualElement visualElement)
        {
            Texture2D preview = AssetPreview.GetAssetPreview(prefab);
            if (preview != null)
            {
                visualElement.style.backgroundImage = new StyleBackground(preview);
                return true;
            }
            return false;
        }

        private void FilterBlockEntries(string filter)
        {
            foreach (var kvp in toyBlockPreviewDict)
            {
                VisualElement entry = kvp.Key;
                ToyBlock toyBlock = kvp.Value;

                bool matches = string.IsNullOrEmpty(filter) || 
                            toyBlock.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;

                entry.style.display = matches ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private bool HierarchyFocus(VisualElement root, Focusable focused)
        {
            var stack = new Stack<VisualElement>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                var current = stack.Pop();

                if (current == focused)
                    return true;

                for (int i = 0; i < current.childCount; i++)
                {
                    stack.Push(current[i]);
                }
            }

            return false;
        }
    }
}
