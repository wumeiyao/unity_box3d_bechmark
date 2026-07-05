using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.UI;

namespace Box3DUnity
{
    public sealed class PhysicsVisualLabController : MonoBehaviour
    {
        private enum EngineMode
        {
            None,
            Box3D,
            PhysX
        }

        private sealed class CubeRecord
        {
            public Transform visual;
            public ulong box3DBody;
            public Rigidbody rigidbody;
        }

        [Header("Simulation")]
        [SerializeField] private float simulationStep = 1f / 60f;
        [SerializeField] private int box3DSubSteps = 4;
        [SerializeField] private int box3DWorkerCount = 1;
        [SerializeField] private Vector3 gravity = new Vector3(0f, -10f, 0f);

        [Header("Spawn Defaults")]
        [SerializeField] private int cubeCount = 500;
        [SerializeField] private int columns = 10;
        [SerializeField] private float spawnHeight = 8f;
        [SerializeField] private float spacing = 1.08f;
        [SerializeField] private Vector3 cubeHalfExtents = new Vector3(0.5f, 0.5f, 0.5f);
        [SerializeField] private Vector3 groundHalfExtents = new Vector3(500f, 1f, 500f);

        [Header("Materials")]
        [SerializeField] private Material box3DMaterial;
        [SerializeField] private Material physXMaterial;
        [SerializeField] private Material groundMaterial;

        private readonly List<CubeRecord> _cubes = new List<CubeRecord>(1024);
        private readonly Stopwatch _stepWatch = new Stopwatch();
        private const int TransformStride = 7;

        private EngineMode _engineMode = EngineMode.None;
        private SimulationMode _previousSimulationMode;
        private bool _hasPreviousSimulationMode;
        private uint _box3DWorld;
        private GameObject _groundObject;
        private ulong _box3DGroundBody;
        private bool _paused;
        private long _stepCount;
        private double _lastStepMs;
        private double _rollingStepMs;
        private double _uiTimer;
        private ulong[] _box3DBodyBuffer = Array.Empty<ulong>();
        private float[] _box3DTransformBuffer = Array.Empty<float>();

        private Canvas _canvas;
        private GameObject _selectPanel;
        private GameObject _controlPanel;
        private Text _statsText;
        private InputField _countInput;
        private InputField _columnsInput;
        private InputField _heightInput;
        private InputField _spacingInput;
        private InputField _subStepsInput;
        private Button _pauseButton;
        private Font _font;

        private void Awake()
        {
            Application.targetFrameRate = 120;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureMaterials();
            SetupCameraAndLight();
            BuildUi();
            SetControlsVisible(false);
        }

        private void FixedUpdate()
        {
            if (_engineMode == EngineMode.None || _paused)
            {
                return;
            }

            StepSimulation();
        }

        private void Update()
        {
            _uiTimer += Time.unscaledDeltaTime;

            if (_uiTimer >= 0.1f)
            {
                _uiTimer = 0f;
                UpdateStats();
            }
        }

        private void OnDestroy()
        {
            ClearWorld();

            if (_hasPreviousSimulationMode)
            {
                Physics.simulationMode = _previousSimulationMode;
            }
        }

        private void SelectEngine(EngineMode engineMode)
        {
            ClearWorld();
            _engineMode = engineMode;
            _paused = false;
            _stepCount = 0;
            _lastStepMs = 0.0;
            _rollingStepMs = 0.0;

            if (!_hasPreviousSimulationMode)
            {
                _previousSimulationMode = Physics.simulationMode;
                _hasPreviousSimulationMode = true;
            }

            Physics.gravity = gravity;
            Physics.simulationMode = engineMode == EngineMode.PhysX ? SimulationMode.Script : _previousSimulationMode;

            if (engineMode == EngineMode.Box3D)
            {
                _box3DWorld = Box3DNative.CreateWorld(gravity.x, gravity.y, gravity.z, box3DWorkerCount);
            }

            CreateGround();
            _selectPanel.SetActive(false);
            SetControlsVisible(true);
            UpdateStats();
        }

        private void StepSimulation()
        {
            _stepWatch.Restart();

            if (_engineMode == EngineMode.Box3D)
            {
                Box3DNative.StepWorld(_box3DWorld, simulationStep, Mathf.Max(1, box3DSubSteps));
                SyncBox3DVisuals();
            }
            else if (_engineMode == EngineMode.PhysX)
            {
                Physics.Simulate(simulationStep);
            }

            _stepWatch.Stop();
            _lastStepMs = _stepWatch.Elapsed.TotalMilliseconds;
            _rollingStepMs = _stepCount == 0 ? _lastStepMs : Mathf.Lerp((float)_rollingStepMs, (float)_lastStepMs, 0.08f);
            _stepCount++;
        }

        private void SpawnFromUi()
        {
            cubeCount = Mathf.Clamp(ParseInt(_countInput, cubeCount), 1, 5000);
            columns = Mathf.Clamp(ParseInt(_columnsInput, columns), 1, 100);
            spawnHeight = Mathf.Clamp(ParseFloat(_heightInput, spawnHeight), 1f, 80f);
            spacing = Mathf.Clamp(ParseFloat(_spacingInput, spacing), 0.8f, 3f);
            box3DSubSteps = Mathf.Clamp(ParseInt(_subStepsInput, box3DSubSteps), 1, 16);

            _countInput.text = cubeCount.ToString();
            _columnsInput.text = columns.ToString();
            _heightInput.text = spawnHeight.ToString("0.##");
            _spacingInput.text = spacing.ToString("0.##");
            _subStepsInput.text = box3DSubSteps.ToString();

            SpawnCubes(cubeCount);
        }

        private void SpawnCubes(int count)
        {
            if (_engineMode == EngineMode.None)
            {
                return;
            }

            int perRow = Mathf.Max(1, columns);
            int spawned = 0;
            float halfGrid = (perRow - 1) * spacing * 0.5f;
            int layerCapacity = perRow * perRow;

            while (spawned < count)
            {
                int index = _cubes.Count + spawned;
                int layer = index / layerCapacity;
                int inLayer = index % layerCapacity;
                int x = inLayer % perRow;
                int z = inLayer / perRow;

                Vector3 position = new Vector3(
                    x * spacing - halfGrid + UnityEngine.Random.Range(-0.04f, 0.04f),
                    spawnHeight + layer * spacing,
                    z * spacing - halfGrid + UnityEngine.Random.Range(-0.04f, 0.04f));

                Quaternion rotation = Quaternion.Euler(
                    UnityEngine.Random.Range(-2f, 2f),
                    UnityEngine.Random.Range(-8f, 8f),
                    UnityEngine.Random.Range(-2f, 2f));

                _cubes.Add(CreateCube(position, rotation));
                spawned++;
            }

            UpdateStats();
        }

        private CubeRecord CreateCube(Vector3 position, Quaternion rotation)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = _engineMode == EngineMode.Box3D ? "Box3D Cube" : "PhysX Cube";
            cube.transform.SetParent(transform, false);
            cube.transform.SetPositionAndRotation(position, rotation);
            cube.transform.localScale = cubeHalfExtents * 2f;

            CubeRecord record = new CubeRecord { visual = cube.transform };

            MeshRenderer renderer = cube.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _engineMode == EngineMode.Box3D ? box3DMaterial : physXMaterial;

            if (_engineMode == EngineMode.Box3D)
            {
                Collider collider = cube.GetComponent<Collider>();

                if (collider != null)
                {
                    Destroy(collider);
                }

                record.box3DBody = Box3DNative.CreateBoxBody(
                    _box3DWorld,
                    (int)Box3DBodyType.Dynamic,
                    position.x,
                    position.y,
                    position.z,
                    rotation.x,
                    rotation.y,
                    rotation.z,
                    rotation.w,
                    cubeHalfExtents.x,
                    cubeHalfExtents.y,
                    cubeHalfExtents.z,
                    1f,
                    0.6f,
                    0f);
            }
            else
            {
                Rigidbody rigidbody = cube.AddComponent<Rigidbody>();
                rigidbody.mass = 1f;
                rigidbody.useGravity = true;
                rigidbody.interpolation = RigidbodyInterpolation.None;
                rigidbody.collisionDetectionMode = CollisionDetectionMode.Discrete;
                record.rigidbody = rigidbody;
            }

            return record;
        }

        private void CreateGround()
        {
            _groundObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _groundObject.name = _engineMode == EngineMode.Box3D ? "Box3D Ground" : "PhysX Ground";
            _groundObject.transform.SetParent(transform, false);
            _groundObject.transform.position = new Vector3(0f, -1f, 0f);
            _groundObject.transform.localScale = groundHalfExtents * 2f;
            _groundObject.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;

            if (_engineMode == EngineMode.Box3D)
            {
                Collider collider = _groundObject.GetComponent<Collider>();

                if (collider != null)
                {
                    Destroy(collider);
                }

                _box3DGroundBody = Box3DNative.CreateBoxBody(
                    _box3DWorld,
                    (int)Box3DBodyType.Static,
                    0f,
                    -1f,
                    0f,
                    0f,
                    0f,
                    0f,
                    1f,
                    groundHalfExtents.x,
                    groundHalfExtents.y,
                    groundHalfExtents.z,
                    1f,
                    0.6f,
                    0f);
            }
        }

        private void ClearCubes()
        {
            for (int i = 0; i < _cubes.Count; i++)
            {
                CubeRecord record = _cubes[i];

                if (_engineMode == EngineMode.Box3D && record.box3DBody != 0u)
                {
                    Box3DNative.DestroyBody(record.box3DBody);
                }

                if (record.visual != null)
                {
                    Destroy(record.visual.gameObject);
                }
            }

            _cubes.Clear();
            UpdateStats();
        }

        private void ResetWorld()
        {
            EngineMode mode = _engineMode;
            SelectEngine(mode);
        }

        private void ClearWorld()
        {
            ClearCubes();

            if (_groundObject != null)
            {
                Destroy(_groundObject);
                _groundObject = null;
            }

            _box3DGroundBody = 0u;

            if (_box3DWorld != 0u)
            {
                Box3DNative.DestroyWorld(_box3DWorld);
                _box3DWorld = 0u;
            }
        }

        private void SyncBox3DVisuals()
        {
            int cubeCountValue = _cubes.Count;

            if (cubeCountValue == 0)
            {
                return;
            }

            EnsureBox3DBuffers(cubeCountValue);

            for (int i = 0; i < _cubes.Count; i++)
            {
                CubeRecord record = _cubes[i];
                _box3DBodyBuffer[i] = record.visual != null ? record.box3DBody : 0u;
            }

            int syncedCount = Box3DNative.GetBodyTransforms(_box3DBodyBuffer, cubeCountValue, _box3DTransformBuffer, TransformStride);

            if (syncedCount <= 0)
            {
                return;
            }

            for (int i = 0; i < cubeCountValue; i++)
            {
                CubeRecord record = _cubes[i];

                if (record.visual == null || record.box3DBody == 0u)
                {
                    continue;
                }

                int offset = i * TransformStride;
                record.visual.SetPositionAndRotation(
                    new Vector3(
                        _box3DTransformBuffer[offset],
                        _box3DTransformBuffer[offset + 1],
                        _box3DTransformBuffer[offset + 2]),
                    new Quaternion(
                        _box3DTransformBuffer[offset + 3],
                        _box3DTransformBuffer[offset + 4],
                        _box3DTransformBuffer[offset + 5],
                        _box3DTransformBuffer[offset + 6]));
            }
        }

        private void EnsureBox3DBuffers(int bodyCount)
        {
            if (_box3DBodyBuffer.Length < bodyCount)
            {
                _box3DBodyBuffer = new ulong[bodyCount];
            }

            int transformCount = bodyCount * TransformStride;

            if (_box3DTransformBuffer.Length < transformCount)
            {
                _box3DTransformBuffer = new float[transformCount];
            }
        }

        private void TogglePause()
        {
            _paused = !_paused;
            SetButtonText(_pauseButton, _paused ? "Resume" : "Pause");
        }

        private void StepOnce()
        {
            if (_engineMode == EngineMode.None)
            {
                return;
            }

            bool previousPaused = _paused;
            _paused = false;
            StepSimulation();
            _paused = previousPaused;
            SetButtonText(_pauseButton, _paused ? "Resume" : "Pause");
            UpdateStats();
        }

        private void UpdateStats()
        {
            if (_statsText == null)
            {
                return;
            }

            int awake = 0;
            int contacts = -1;

            if (_engineMode == EngineMode.Box3D && _box3DWorld != 0u)
            {
                awake = Box3DNative.GetAwakeBodyCount(_box3DWorld);
                contacts = Box3DNative.GetContactCount(_box3DWorld);
            }
            else if (_engineMode == EngineMode.PhysX)
            {
                for (int i = 0; i < _cubes.Count; i++)
                {
                    if (_cubes[i].rigidbody != null && !_cubes[i].rigidbody.IsSleeping())
                    {
                        awake++;
                    }
                }
            }

            string contactText = contacts >= 0 ? contacts.ToString() : "n/a";
            _statsText.text =
                $"Engine: {_engineMode}\n" +
                $"Cubes: {_cubes.Count}\n" +
                $"Awake: {awake}\n" +
                $"Contacts: {contactText}\n" +
                $"Step: {_stepCount}\n" +
                $"Last: {_lastStepMs:0.000} ms\n" +
                $"Avg: {_rollingStepMs:0.000} ms";
        }

        private void BuildUi()
        {
            _canvas = CreateCanvas("Visual Lab UI");
            _selectPanel = CreatePanel("Engine Select", _canvas.transform, new Vector2(520f, 300f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0f));
            AddVerticalLayout(_selectPanel, 18f, 30, 30, 26, 30);

            CreateText(_selectPanel.transform, "Physics Visual Lab", 32, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, 460f, 52f);
            CreateButton(_selectPanel.transform, "Box3D", () => SelectEngine(EngineMode.Box3D), new Color(0.18f, 0.48f, 0.92f), 430f, 60f, 22);
            CreateButton(_selectPanel.transform, "Unity PhysX", () => SelectEngine(EngineMode.PhysX), new Color(0.94f, 0.55f, 0.18f), 430f, 60f, 22);

            _controlPanel = CreatePanel("Visual Lab Controls", _canvas.transform, new Vector2(430f, 760f), new Vector2(0f, 1f), new Vector2(234f, -394f));
            AddVerticalLayout(_controlPanel, 10f, 22, 22, 20, 22);

            CreateText(_controlPanel.transform, "Visual Stress Test", 26, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft, 380f, 36f);
            _countInput = CreateLabeledInput(_controlPanel.transform, "Count", cubeCount.ToString());
            _columnsInput = CreateLabeledInput(_controlPanel.transform, "Columns", columns.ToString());
            _heightInput = CreateLabeledInput(_controlPanel.transform, "Height", spawnHeight.ToString("0.##"));
            _spacingInput = CreateLabeledInput(_controlPanel.transform, "Spacing", spacing.ToString("0.##"));
            _subStepsInput = CreateLabeledInput(_controlPanel.transform, "Substeps", box3DSubSteps.ToString());

            CreateButton(_controlPanel.transform, "Spawn", SpawnFromUi, new Color(0.25f, 0.66f, 0.41f), 380f, 48f, 20);

            GameObject row = CreateRow(_controlPanel.transform, "Preset Row", 380f, 46f);
            CreateButton(row.transform, "+100", () => { _countInput.text = "100"; SpawnFromUi(); }, new Color(0.22f, 0.34f, 0.54f), 118f, 42f, 17);
            CreateButton(row.transform, "+500", () => { _countInput.text = "500"; SpawnFromUi(); }, new Color(0.22f, 0.34f, 0.54f), 118f, 42f, 17);
            CreateButton(row.transform, "+1000", () => { _countInput.text = "1000"; SpawnFromUi(); }, new Color(0.22f, 0.34f, 0.54f), 118f, 42f, 17);

            GameObject row2 = CreateRow(_controlPanel.transform, "Control Row", 380f, 46f);
            _pauseButton = CreateButton(row2.transform, "Pause", TogglePause, new Color(0.52f, 0.43f, 0.20f), 118f, 42f, 17);
            CreateButton(row2.transform, "Step", StepOnce, new Color(0.36f, 0.34f, 0.50f), 118f, 42f, 17);
            CreateButton(row2.transform, "Clear", ClearCubes, new Color(0.55f, 0.24f, 0.25f), 118f, 42f, 17);

            CreateButton(_controlPanel.transform, "Reset Engine", ResetWorld, new Color(0.34f, 0.34f, 0.38f), 380f, 44f, 18);

            _statsText = CreateText(_controlPanel.transform, string.Empty, 19, FontStyle.Normal, new Color(0.86f, 0.91f, 0.96f), TextAnchor.UpperLeft, 380f, 170f);
        }

        private void SetControlsVisible(bool visible)
        {
            if (_controlPanel != null)
            {
                _controlPanel.SetActive(visible);
            }
        }

        private Canvas CreateCanvas(string objectName)
        {
            GameObject canvasObject = new GameObject(objectName);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem");
                eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            return canvas;
        }

        private GameObject CreatePanel(string objectName, Transform parent, Vector2 size, Vector2 anchor, Vector2 anchoredPosition)
        {
            GameObject panel = new GameObject(objectName);
            panel.transform.SetParent(parent, false);
            Image image = panel.AddComponent<Image>();
            image.color = new Color(0.055f, 0.065f, 0.08f, 0.92f);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return panel;
        }

        private static void AddVerticalLayout(GameObject target, float spacingValue, int left, int right, int top, int bottom)
        {
            VerticalLayoutGroup layout = target.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacingValue;
            layout.padding = new RectOffset(left, right, top, bottom);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
        }

        private GameObject CreateRow(Transform parent, string objectName, float width, float height)
        {
            GameObject row = new GameObject(objectName);
            row.transform.SetParent(parent, false);
            RectTransform rect = row.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, height);
            HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlHeight = false;
            layout.childControlWidth = false;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = false;
            return row;
        }

        private Text CreateText(Transform parent, string text, int fontSize, FontStyle style, Color color, TextAnchor alignment, float width, float height)
        {
            GameObject textObject = new GameObject(text.Length > 0 ? text : "Text");
            textObject.transform.SetParent(parent, false);
            Text label = textObject.AddComponent<Text>();
            label.font = _font;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.color = color;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            RectTransform rect = label.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, height);
            return label;
        }

        private Button CreateButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick, Color color, float width, float height, int fontSize = 16)
        {
            GameObject buttonObject = new GameObject(label);
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.AddComponent<Image>();
            image.color = color;
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, height);
            CreateText(buttonObject.transform, label, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, width, height);
            return button;
        }

        private InputField CreateLabeledInput(Transform parent, string label, string value)
        {
            GameObject row = CreateRow(parent, label + " Row", 380f, 42f);
            CreateText(row.transform, label, 18, FontStyle.Bold, new Color(0.82f, 0.87f, 0.92f), TextAnchor.MiddleLeft, 150f, 38f);

            GameObject inputObject = new GameObject(label + " Input");
            inputObject.transform.SetParent(row.transform, false);
            Image image = inputObject.AddComponent<Image>();
            image.color = new Color(0.12f, 0.14f, 0.17f, 1f);
            InputField input = inputObject.AddComponent<InputField>();
            RectTransform inputRect = inputObject.GetComponent<RectTransform>();
            inputRect.sizeDelta = new Vector2(210f, 38f);

            Text text = CreateText(inputObject.transform, value, 18, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft, 194f, 36f);
            text.rectTransform.anchoredPosition = new Vector2(8f, 0f);
            Text placeholder = CreateText(inputObject.transform, string.Empty, 18, FontStyle.Normal, new Color(0.5f, 0.55f, 0.6f), TextAnchor.MiddleLeft, 194f, 36f);
            placeholder.rectTransform.anchoredPosition = new Vector2(8f, 0f);
            input.textComponent = text;
            input.placeholder = placeholder;
            input.text = value;
            return input;
        }

        private static void SetButtonText(Button button, string text)
        {
            if (button == null)
            {
                return;
            }

            Text label = button.GetComponentInChildren<Text>();

            if (label != null)
            {
                label.text = text;
            }
        }

        private static int ParseInt(InputField input, int fallback)
        {
            return input != null && int.TryParse(input.text, out int value) ? value : fallback;
        }

        private static float ParseFloat(InputField input, float fallback)
        {
            return input != null && float.TryParse(input.text, out float value) ? value : fallback;
        }

        private void EnsureMaterials()
        {
            if (box3DMaterial == null)
            {
                box3DMaterial = CreateMaterial("Box3D Blue", new Color(0.22f, 0.52f, 0.95f));
            }

            if (physXMaterial == null)
            {
                physXMaterial = CreateMaterial("PhysX Amber", new Color(0.95f, 0.58f, 0.20f));
            }

            if (groundMaterial == null)
            {
                groundMaterial = CreateMaterial("Lab Ground", new Color(0.33f, 0.36f, 0.38f));
            }
        }

        private static Material CreateMaterial(string materialName, Color color)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.name = materialName;
            material.color = color;
            return material;
        }

        private static void SetupCameraAndLight()
        {
            Camera camera = Camera.main;

            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            camera.transform.SetPositionAndRotation(new Vector3(70f, 46f, -80f), Quaternion.Euler(32f, -40f, 0f));
            camera.fieldOfView = 58f;
            camera.clearFlags = CameraClearFlags.Skybox;

            if (FindObjectOfType<Light>() == null)
            {
                GameObject lightObject = new GameObject("Directional Light");
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.15f;
                light.transform.rotation = Quaternion.Euler(50f, -25f, 0f);
            }
        }
    }
}
