using UnityEngine;

namespace BuildCamera
{
    /// <summary>
    /// Manages the Build Camera GUI window and keyboard input.
    /// Displays a draggable, resizable window with camera preview and controls.
    /// </summary>
    public class BuildCameraGUI : MonoBehaviour
    {
        private Rect windowRect = new Rect(50, 50, 500, 750);
        private bool showGUI = false;  // Start hidden, toggle with hotkey
        private bool cameraEnabled = true;
        private Vector2 scrollPosition = Vector2.zero;  // Scroll dla GUI

        private KeyCode toggleShortcut = KeyCode.B;
        private bool useAltModifier = true;

        private BuildCameraRenderer cameraRenderer;

        // Temporary storage for orbital parameters
        private float rotationSpeed = 1.0f;
        private float cameraDistance = 50.0f;
        private float cameraHeight = 0.0f;
        private Vector3 pivotPosition = Vector3.zero;
        private bool autoRotate = true;  // For Orbit Settings section

        // Mouse drag controls for preview
        private Rect previewRect = new Rect();
        private Vector2 lastMousePos = Vector2.zero;
        private bool isDraggingPreview = false;
        private const float mouseSensitivity = 0.05f;  // How much to move per pixel

        // Auto-save settings
        private Vector3 lastSavedPivot = Vector3.zero;
        private float lastSaveTime = 0f;
        private const float saveInterval = 1f;  // Save settings every 1 second if changed

        public void SetCameraRenderer(BuildCameraRenderer renderer)
        {
            cameraRenderer = renderer;
            Debug.Log("[BuildCamera] GUI: Camera renderer assigned");

            // Load saved settings into GUI variables
            if (cameraRenderer != null)
            {
                pivotPosition = cameraRenderer.GetPivotRelative();
                cameraDistance = cameraRenderer.GetCameraDistance();
                cameraHeight = cameraRenderer.GetCameraHeight();
                rotationSpeed = cameraRenderer.GetRotationSpeed();
                autoRotate = cameraRenderer.GetAutoRotateEnabled();
                lastSavedPivot = pivotPosition;
                Debug.Log("[BuildCamera] GUI: Settings loaded from renderer - pivot: " + pivotPosition + ", distance: " + cameraDistance + ", height: " + cameraHeight);
            }
        }

        public void OnGUI()
        {
            if (!showGUI)
                return;

            windowRect = GUI.Window(0, windowRect, DrawWindow, "Build Camera v0.1");
        }

        private void DrawWindow(int windowID)
        {
            GUILayout.BeginVertical();

            // Camera Status Section (zawsze widoczny)
            GUILayout.Label("Camera Status", GUI.skin.box);
            if (cameraRenderer != null && cameraRenderer.CameraReady)
            {
                GUILayout.Box("Status: READY", GUILayout.Height(25));
            }
            else
            {
                GUILayout.Box("Status: INITIALIZING...", GUILayout.Height(25));
            }

            GUILayout.Space(10);

            // Camera Preview Section (zawsze widoczny, bez scrolla!)
            GUILayout.Label("Camera Preview", GUI.skin.box);
            if (cameraRenderer != null && cameraRenderer.RenderTexture != null)
            {
                previewRect = GUILayoutUtility.GetRect(400, 300, GUILayout.ExpandWidth(true));
                GUI.DrawTexture(previewRect, cameraRenderer.RenderTexture, ScaleMode.StretchToFill);

                // Add debug info below preview
                if (cameraRenderer.IsStreamingToFFmpeg())
                {
                    GUILayout.Label("[STREAMING] STREAMING TO FFmpeg", GUI.skin.label);
                }
                else
                {
                    GUILayout.Label("⚫ Not streaming", GUI.skin.label);
                }
            }
            else
            {
                GUILayout.Box("RenderTexture not ready - " + 
                    (cameraRenderer == null ? "renderer null" : "texture null"), 
                    GUILayout.Height(300));
            }

            GUILayout.Space(10);

            // Scroll view dla reszty opcji
            scrollPosition = GUILayout.BeginScrollView(scrollPosition, GUILayout.Height(350));

            // FFmpeg Streaming Section
            GUILayout.Label("FFmpeg Streaming", GUI.skin.box);

            if (cameraRenderer != null)
            {
                bool isStreaming = cameraRenderer.IsStreamingToFFmpeg();
                bool pipeConnected = cameraRenderer.IsPipeConnected();

                if (GUILayout.Button(isStreaming ? "Stop FFmpeg Stream" : "Start FFmpeg Stream", 
                    GUILayout.Height(30)))
                {
                    Debug.Log("[BuildCamera] Button clicked, isStreaming=" + isStreaming);
                    if (!isStreaming)
                    {
                        Debug.Log("[BuildCamera] Calling StartStreamingToFFmpeg()");
                        cameraRenderer.StartStreamingToFFmpeg();
                        Debug.Log("[BuildCamera] StartStreamingToFFmpeg() returned, IsStreamingToFFmpeg=" + cameraRenderer.IsStreamingToFFmpeg());
                    }
                    else
                    {
                        Debug.Log("[BuildCamera] Calling StopStreamingToFFmpeg()");
                        cameraRenderer.StopStreamingToFFmpeg();
                    }
                }

                if (isStreaming)
                {
                    string status = pipeConnected ? "CONNECTED ✓" : "Waiting for connection...";
                    GUILayout.Label("Status: " + status, GUI.skin.label);
                }
                else
                {
                    GUILayout.Label("Status: Not streaming", GUI.skin.label);
                }

                GUILayout.Label("OBS Stream: tcp://127.0.0.1:1234", GUI.skin.label);
            }  // Zamknij if (cameraRenderer != null)

            GUILayout.Space(10);

            // Orbit Settings Section
            GUILayout.Label("Orbit Settings", GUI.skin.box);

            GUILayout.Label("Auto-Rotate:" + (autoRotate ? " ON" : " OFF"));
            autoRotate = GUILayout.Toggle(autoRotate, "Enable Auto-Rotation");
            if (cameraRenderer != null)
            {
                cameraRenderer.SetAutoRotate(autoRotate);
            }

            GUILayout.Label("Rotation Speed: " + rotationSpeed.ToString("F2"));
            rotationSpeed = GUILayout.HorizontalSlider(rotationSpeed, 0.1f, 5.0f);
            if (cameraRenderer != null)
            {
                cameraRenderer.SetRotationSpeed(rotationSpeed);
            }

            GUILayout.Label("Camera Distance: " + cameraDistance.ToString("F1"));
            cameraDistance = GUILayout.HorizontalSlider(cameraDistance, 10f, 200f);
            if (cameraRenderer != null)
            {
                cameraRenderer.SetCameraDistance(cameraDistance);
            }

            GUILayout.Label("Camera Height: " + cameraHeight.ToString("F1"));
            cameraHeight = GUILayout.HorizontalSlider(cameraHeight, -50f, 50f);
            if (cameraRenderer != null)
            {
                cameraRenderer.SetCameraHeight(cameraHeight);
            }

            GUILayout.Space(10);

            // Pivot Settings Section
            GUILayout.Label("Pivot Position", GUI.skin.box);

            GUILayout.Label("X: " + pivotPosition.x.ToString("F1"));
            pivotPosition.x = GUILayout.HorizontalSlider(pivotPosition.x, -100f, 100f);

            GUILayout.Label("Y: " + pivotPosition.y.ToString("F1"));
            pivotPosition.y = GUILayout.HorizontalSlider(pivotPosition.y, -100f, 100f);

            GUILayout.Label("Z: " + pivotPosition.z.ToString("F1"));
            pivotPosition.z = GUILayout.HorizontalSlider(pivotPosition.z, -100f, 100f);

            // Reset Pivot Button
            if (GUILayout.Button("Reset Pivot to (0, 0, 0)", GUILayout.Height(25)))
            {
                if (cameraRenderer != null)
                {
                    cameraRenderer.ResetPivot();
                    pivotPosition = Vector3.zero;
                    Debug.Log("[BuildCamera GUI] Pivot reset by button");
                }
            }

            if (cameraRenderer != null)
            {
                Vector3 currentRelative = cameraRenderer.GetPivotRelative();
                Vector3 currentAbsolute = cameraRenderer.GetPivotAbsolute();
                GUILayout.Label("Relative: " + currentRelative.ToString("F1"), GUI.skin.label);
                GUILayout.Label("Absolute: " + currentAbsolute.ToString("F1"), GUI.skin.label);
            }

            GUILayout.Space(10);

            // Instructions
            GUILayout.Label("Press Alt+B to toggle this window");
            GUILayout.Label("Camera continues rendering when GUI is closed");

            GUILayout.EndScrollView();  // Zamknij scroll view

            GUILayout.EndVertical();
            GUI.DragWindow(new Rect(0, 0, 10000, 20));
        }

        public void UpdateInput()
        {
            if (Input.GetKeyDown(toggleShortcut) && (useAltModifier ? Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) : true))
            {
                showGUI = !showGUI;
                Debug.Log("[BuildCamera] GUI toggled: " + (showGUI ? "ON" : "OFF"));
                Debug.Log("[BuildCamera] Camera continues rendering in background");
            }
        }

        public void Update()
        {
            // Always update pivot position, even when GUI is hidden
            if (cameraRenderer != null)
            {
                cameraRenderer.SetPivot(pivotPosition);

                // Auto-save settings if changed
                if (pivotPosition != lastSavedPivot && Time.time - lastSaveTime > saveInterval)
                {
                    cameraRenderer.SaveSettings();
                    lastSavedPivot = pivotPosition;
                    lastSaveTime = Time.time;
                }
            }
            else
            {
                Debug.LogError("[BuildCamera GUI] cameraRenderer is NULL in Update!");
            }

            // Handle mouse drag on preview
            HandlePreviewMouseDrag();
        }

        private void HandlePreviewMouseDrag()
        {
            // Check if mouse is over preview rect
            Vector2 mousePos = Input.mousePosition;
            mousePos.y = Screen.height - mousePos.y;  // Flip Y for GUI coords

            bool mouseOverPreview = previewRect.Contains(mousePos);

            // Left mouse button drag
            if (Input.GetMouseButton(0) && mouseOverPreview)
            {
                if (!isDraggingPreview)
                {
                    // Start drag
                    isDraggingPreview = true;
                    lastMousePos = mousePos;
                    Debug.Log("[BuildCamera GUI] Mouse drag START on preview");
                }
                else
                {
                    // Continue drag - calculate delta
                    Vector2 delta = mousePos - lastMousePos;
                    lastMousePos = mousePos;

                    // Map mouse movement to pivot changes
                    // X axis = left/right movement
                    // Y axis = up/down movement (invert for intuitive control)
                    Vector3 oldPivot = pivotPosition;
                    pivotPosition.x += delta.x * mouseSensitivity;
                    pivotPosition.z -= delta.y * mouseSensitivity;  // Invert Y so up = forward

                    // Clamp to reasonable range
                    pivotPosition.x = Mathf.Clamp(pivotPosition.x, -100f, 100f);
                    pivotPosition.z = Mathf.Clamp(pivotPosition.z, -100f, 100f);

                    Debug.Log("[BuildCamera GUI] Mouse moving: " + oldPivot + " -> " + pivotPosition);
                }
            }
            else
            {
                // Stop drag
                if (isDraggingPreview)
                {
                    isDraggingPreview = false;
                    Debug.Log("[BuildCamera GUI] Mouse drag END");
                }
            }

            // Middle mouse button to adjust height
            if (Input.GetMouseButton(2) && mouseOverPreview)
            {
                Vector3 oldPivot = pivotPosition;
                pivotPosition.y += Input.GetAxis("Mouse Y") * mouseSensitivity * 2f;
                pivotPosition.y = Mathf.Clamp(pivotPosition.y, -100f, 100f);
                Debug.Log("[BuildCamera GUI] Middle mouse: " + oldPivot + " -> " + pivotPosition);
            }
        }

        public void OnDestroy()
        {
            // Cleanup references to prevent crashes when changing scenes
            cameraRenderer = null;
        }
    }
}


