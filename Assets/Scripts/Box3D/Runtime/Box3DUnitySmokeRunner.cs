using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Box3DUnity
{
    public sealed class Box3DUnitySmokeRunner : MonoBehaviour
    {
        [Header("Simulation")]
        [SerializeField] private Vector3 gravity = new Vector3(0f, -10f, 0f);
        [SerializeField, Min(1)] private int workerCount = 1;
        [SerializeField, Min(1)] private int subStepCount = 4;
        [SerializeField, Min(0.001f)] private float fixedStep = 1f / 60f;

        [Header("Scene")]
        [SerializeField] private Vector3 boxStartPosition = new Vector3(0f, 5f, 0f);
        [SerializeField] private Vector3 boxHalfExtents = new Vector3(0.5f, 0.5f, 0.5f);
        [SerializeField] private Vector3 groundPosition = new Vector3(0f, -1f, 0f);
        [SerializeField] private Vector3 groundHalfExtents = new Vector3(10f, 1f, 10f);
        [SerializeField] private Material boxMaterial;
        [SerializeField] private Material groundMaterial;

        private uint _worldHandle;
        private ulong _boxBodyHandle;
        private ulong _groundBodyHandle;
        private Transform _boxVisual;
        private Transform _groundVisual;
        private float _accumulator;
        private bool _isRunning;

        private void Awake()
        {
#if UNITY_EDITOR
            if (SessionState.GetBool("Box3DUnity.Benchmarks.AutoRunQuickSimulationBenchmark", false))
            {
                enabled = false;
                return;
            }
#endif

            EnsureCameraAndLight();
            StartSmokeTest();
        }

        private void FixedUpdate()
        {
            if (!_isRunning)
            {
                return;
            }

            _accumulator += Time.fixedDeltaTime;

            while (_accumulator >= fixedStep)
            {
                Box3DNative.StepWorld(_worldHandle, fixedStep, subStepCount);
                _accumulator -= fixedStep;
            }

            SyncBoxVisual();
        }

        private void OnDestroy()
        {
            if (_worldHandle != 0u)
            {
                Box3DNative.DestroyWorld(_worldHandle);
                _worldHandle = 0u;
            }
        }

        private void StartSmokeTest()
        {
            if (!Box3DNative.TryGetVersionString(out string version, out string error))
            {
                Debug.LogError($"Box3D native plugin is not available: {error}", this);
                enabled = false;
                return;
            }

            _worldHandle = Box3DNative.CreateWorld(gravity.x, gravity.y, gravity.z, workerCount);

            if (Box3DNative.WorldIsValid(_worldHandle) == 0)
            {
                Debug.LogError("Box3D failed to create a world.", this);
                enabled = false;
                return;
            }

            _groundBodyHandle = CreateBoxBody(Box3DBodyType.Static, groundPosition, Quaternion.identity, groundHalfExtents, 1f, 0.6f, 0f);
            _boxBodyHandle = CreateBoxBody(Box3DBodyType.Dynamic, boxStartPosition, Quaternion.identity, boxHalfExtents, 1f, 0.6f, 0f);

            if (_groundBodyHandle == 0u || _boxBodyHandle == 0u)
            {
                Debug.LogError("Box3D failed to create smoke-test bodies.", this);
                enabled = false;
                return;
            }

            _groundVisual = CreateVisual("Box3D Ground", groundPosition, groundHalfExtents * 2f, groundMaterial);
            _boxVisual = CreateVisual("Box3D Dynamic Box", boxStartPosition, boxHalfExtents * 2f, boxMaterial);

            _isRunning = true;
            Debug.Log($"Box3D {version} smoke runner started. Double precision: {Box3DNative.IsDoublePrecision() != 0}", this);
        }

        private ulong CreateBoxBody(
            Box3DBodyType bodyType,
            Vector3 position,
            Quaternion rotation,
            Vector3 halfExtents,
            float density,
            float friction,
            float restitution)
        {
            return Box3DNative.CreateBoxBody(
                _worldHandle,
                (int)bodyType,
                position.x,
                position.y,
                position.z,
                rotation.x,
                rotation.y,
                rotation.z,
                rotation.w,
                halfExtents.x,
                halfExtents.y,
                halfExtents.z,
                density,
                friction,
                restitution);
        }

        private Transform CreateVisual(string objectName, Vector3 position, Vector3 scale, Material material)
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = objectName;
            visual.transform.SetParent(transform, false);
            visual.transform.SetPositionAndRotation(position, Quaternion.identity);
            visual.transform.localScale = scale;

            Collider collider = visual.GetComponent<Collider>();

            if (collider != null)
            {
                Destroy(collider);
            }

            if (material != null && visual.TryGetComponent(out MeshRenderer renderer))
            {
                renderer.sharedMaterial = material;
            }

            return visual.transform;
        }

        private void SyncBoxVisual()
        {
            if (_boxVisual == null)
            {
                return;
            }

            int success = Box3DNative.GetBodyTransform(
                _boxBodyHandle,
                out float px,
                out float py,
                out float pz,
                out float rx,
                out float ry,
                out float rz,
                out float rw);

            if (success == 0)
            {
                return;
            }

            _boxVisual.SetPositionAndRotation(new Vector3(px, py, pz), new Quaternion(rx, ry, rz, rw));
        }

        private static void EnsureCameraAndLight()
        {
            if (Camera.main == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.transform.SetPositionAndRotation(new Vector3(6f, 5f, -8f), Quaternion.Euler(32f, -35f, 0f));
                camera.clearFlags = CameraClearFlags.Skybox;
            }

            if (FindObjectOfType<Light>() == null)
            {
                GameObject lightObject = new GameObject("Directional Light");
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.1f;
                light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
        }
    }
}
