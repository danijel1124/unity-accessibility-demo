using UAP;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AccessibilityDemo
{
    /// <summary>
    /// F1, F2 and F3 switch between the native uGUI, the native UI Toolkit and the UAP test scene,
    /// from any scene. Created once at startup and kept across scene loads.
    /// </summary>
    public class SceneSwitcher : MonoBehaviour
    {
        const string UapScene = "UapTest";

        static readonly (Key key, string scene)[] Scenes =
        {
            (Key.F1, "NativeA11yTest"),
            (Key.F2, "UitkA11yTest"),
            (Key.F3, UapScene),
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            var switcher = new GameObject(nameof(SceneSwitcher));
            DontDestroyOnLoad(switcher);
            switcher.AddComponent<SceneSwitcher>();
            ApplyUapState(SceneManager.GetActiveScene());
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;

        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            foreach (var (key, scene) in Scenes)
            {
                if (keyboard[key].wasPressedThisFrame && SceneManager.GetActiveScene().name != scene)
                    SceneManager.LoadScene(scene);
            }
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyUapState(scene);

        // UAP's manager outlives its scene; in the native scenes it must neither speak nor take keys.
        static void ApplyUapState(Scene scene) => UAP_AccessibilityManager.EnableAccessibility(scene.name == UapScene);
    }
}
