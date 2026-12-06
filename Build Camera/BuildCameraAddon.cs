using UnityEngine;
using KSP.UI.Screens;

namespace BuildCamera
{
    /// <summary>
    /// Main KSP addon class that manages the Build Camera mod lifecycle.
    /// This addon detects when entering/leaving editor scenes (VAB/SPH)
    /// and manages the GUI and camera systems.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class BuildCameraAddon : MonoBehaviour
    {
        private static BuildCameraAddon Instance { get; set; }
        private BuildCameraGUI guiManager;
        private BuildCameraRenderer cameraRenderer;
        private bool editorActive = false;
        private bool eventHandlersRegistered = false;

        public void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(this);
                return;
            }
        }

        public void Start()
        {
            editorActive = true;
            Debug.Log("[BuildCamera] Addon started in editor scene");

            // Initialize camera renderer first
            cameraRenderer = gameObject.AddComponent<BuildCameraRenderer>();
            cameraRenderer.Initialize();

            // Create and initialize the GUI manager with access to the camera
            guiManager = gameObject.AddComponent<BuildCameraGUI>();
            guiManager.SetCameraRenderer(cameraRenderer);

            // Register event handlers for cleanup on scene transitions
            RegisterEventHandlers();
        }

        private void RegisterEventHandlers()
        {
            if (eventHandlersRegistered)
                return;

            // Subscribe to scene load/unload events to ensure cleanup
            GameEvents.onLevelWasLoaded.Add(OnLevelWasLoaded);
            GameEvents.onGUIApplicationLauncherDestroyed.Add(OnApplicationLauncherDestroyed);

            eventHandlersRegistered = true;
            Debug.Log("[BuildCamera] Event handlers registered");
        }

        private void UnregisterEventHandlers()
        {
            if (!eventHandlersRegistered)
                return;

            GameEvents.onLevelWasLoaded.Remove(OnLevelWasLoaded);
            GameEvents.onGUIApplicationLauncherDestroyed.Remove(OnApplicationLauncherDestroyed);

            eventHandlersRegistered = false;
            Debug.Log("[BuildCamera] Event handlers unregistered");
        }

        private void OnLevelWasLoaded(GameScenes scene)
        {
            // If we're leaving the editor scene, cleanup the camera system
            if (scene != GameScenes.EDITOR)
            {
                Debug.Log("[BuildCamera] Scene changed from editor, initiating cleanup");
                Cleanup();
            }
        }

        private void OnApplicationLauncherDestroyed()
        {
            // This can be called when the game is shutting down
            Debug.Log("[BuildCamera] Application launcher destroyed");
            Cleanup();
        }

        public void OnDestroy()
        {
            Cleanup();
        }

        private void Cleanup()
        {
            if (!editorActive)
                return; // Already cleaned up

            UnregisterEventHandlers();

            try
            {
                if (cameraRenderer != null)
                {
                    cameraRenderer.Cleanup();
                    Destroy(cameraRenderer);
                    cameraRenderer = null;
                }

                if (guiManager != null)
                {
                    Destroy(guiManager);
                    guiManager = null;
                }

                editorActive = false;
                Debug.Log("[BuildCamera] Addon cleaned up successfully");
            }
            catch (System.Exception cleanupEx)
            {
                Debug.LogError("[BuildCamera] Error during cleanup: " + cleanupEx.Message);
            }
        }

        public void Update()
        {
            if (!editorActive || guiManager == null)
                return;

            guiManager.UpdateInput();
        }
    }
}
