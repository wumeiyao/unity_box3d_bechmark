#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Box3DUnity.Editor
{
    public static class Box3DSmokeSceneMenu
    {
        [MenuItem("Box3D/Setup Smoke Test Scene")]
        public static void SetupSmokeTestScene()
        {
            Box3DUnitySmokeRunner existingRunner = Object.FindObjectOfType<Box3DUnitySmokeRunner>();
            GameObject runnerObject;

            if (existingRunner != null)
            {
                runnerObject = existingRunner.gameObject;
            }
            else
            {
                runnerObject = new GameObject("Box3D Smoke Runner");
                runnerObject.AddComponent<Box3DUnitySmokeRunner>();
                Undo.RegisterCreatedObjectUndo(runnerObject, "Create Box3D Smoke Runner");
            }

            EnsureCamera();
            EnsureLight();

            Selection.activeGameObject = runnerObject;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Box3D smoke test scene is ready. Press Play to run the native plugin smoke test.");
        }

        private static void EnsureCamera()
        {
            if (Camera.main != null)
            {
                return;
            }

            GameObject cameraObject = new GameObject("Main Camera");
            Undo.RegisterCreatedObjectUndo(cameraObject, "Create Main Camera");
            cameraObject.tag = "MainCamera";

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(6f, 5f, -8f), Quaternion.Euler(32f, -35f, 0f));
        }

        private static void EnsureLight()
        {
            if (Object.FindObjectOfType<Light>() != null)
            {
                return;
            }

            GameObject lightObject = new GameObject("Directional Light");
            Undo.RegisterCreatedObjectUndo(lightObject, "Create Directional Light");

            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
    }
}
#endif
