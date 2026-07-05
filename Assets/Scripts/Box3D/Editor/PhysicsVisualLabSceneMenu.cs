#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Box3DUnity.Editor
{
    public static class PhysicsVisualLabSceneMenu
    {
        private const string ScenePath = "Assets/Scenes/VisualPhysicsLab.unity";

        [MenuItem("Box3D/Visual Lab/Create Or Open Visual Test Scene")]
        public static void CreateOrOpenVisualTestScene()
        {
            Scene scene;

            if (System.IO.File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                CreateCamera();
                CreateLight();
                CreateController();
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            EnsureControllerExists();
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Visual physics lab scene is ready. Press Play and choose Box3D or Unity PhysX.");
        }

        private static void EnsureControllerExists()
        {
            if (Object.FindObjectOfType<PhysicsVisualLabController>() != null)
            {
                return;
            }

            CreateController();
        }

        private static void CreateController()
        {
            GameObject controller = new GameObject("Physics Visual Lab");
            controller.AddComponent<PhysicsVisualLabController>();
            Selection.activeGameObject = controller;
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            camera.transform.SetPositionAndRotation(new Vector3(70f, 46f, -80f), Quaternion.Euler(32f, -40f, 0f));
            camera.fieldOfView = 58f;
        }

        private static void CreateLight()
        {
            GameObject lightObject = new GameObject("Directional Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.transform.rotation = Quaternion.Euler(50f, -25f, 0f);
        }
    }
}
#endif
