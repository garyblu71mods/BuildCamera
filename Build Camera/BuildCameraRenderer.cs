using UnityEngine;
using KSP.UI.Screens;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;

namespace BuildCamera
{
    /// <summary>
    /// Manages rendering of the independent Build Camera.
    /// Creates a separate Unity Camera that renders to a RenderTexture
    /// without interfering with the standard editor camera.
    /// Streams output to FFmpeg via subprocess stdin.
    /// </summary>
    public class BuildCameraRenderer : MonoBehaviour
    {
        private Camera buildCamera;
        private RenderTexture renderTexture;

        private int textureWidth = 1280;
        private int textureHeight = 720;

        private Vector3 pivotPoint = Vector3.zero;
        private Vector3 pivotOffsetFromVessel = Vector3.zero;
        private float cameraDistance = 30f;  // Closer view
        private float cameraHeight = 5f;     // Slightly elevated
        private float rotationSpeed = 10f;
        private bool autoRotateEnabled = true;

        private Transform editorCamera;

        // FFmpeg subprocess for streaming
        private Process ffmpegProcess;
        private Stream ffmpegInputStream;
        private bool streamingToFFmpeg = false;
        private int frameCounter = 0;

        // Performance optimization - cache texture and time-based frame skipping
        private Texture2D cachedScreenshot;
        private byte[] rgbDataCache;
        private float lastStreamTime = 0f;      // Time of last frame sent to FFmpeg
        private const float streamFrameInterval = 1f / 30f;  // 30 FPS = 0.0333s per frame

        public RenderTexture RenderTexture => renderTexture;
        public bool CameraReady => buildCamera != null && renderTexture != null;

        public void Initialize()
        {
            UnityEngine.Debug.Log("[BuildCamera] Initializing camera renderer...");

            // Load settings before initialization
            LoadSettings();

            CreateCamera();
            CreateRenderTexture();
            FindEditorCamera();
            // Vessel tracking removed - pivot is now world-space only

            if (buildCamera != null && renderTexture != null)
            {
                UnityEngine.Debug.Log("[BuildCamera] Camera enabled: " + buildCamera.enabled);

                if (buildCamera.targetTexture == renderTexture)
                {
                    UnityEngine.Debug.Log("[BuildCamera] Camera renderer initialized successfully");
                    UnityEngine.Debug.Log("[BuildCamera] RenderTexture assigned: " + (buildCamera.targetTexture != null));
                }
            }
            else
            {
                UnityEngine.Debug.LogError("[BuildCamera] Failed to initialize camera renderer");
            }
        }

        public void CreateCamera()
        {
            GameObject cameraObj = new GameObject("BuildCamera_IndependentCamera");
            buildCamera = cameraObj.AddComponent<Camera>();

            buildCamera.clearFlags = CameraClearFlags.Skybox;  // Renderuj skybox!
            buildCamera.backgroundColor = Color.black;
            buildCamera.orthographic = false;
            buildCamera.fieldOfView = 60f;
            buildCamera.nearClipPlane = 0.01f;
            buildCamera.farClipPlane = 5000f;

            // Render wszystko OPRÓCZ UI
            int cullingMask = ~0; // Wszystkie layer
            cullingMask &= ~(1 << LayerMask.NameToLayer("UI"));
            cullingMask &= ~(1 << LayerMask.NameToLayer("UIDetail"));

            buildCamera.cullingMask = cullingMask;
            UnityEngine.Debug.Log("[BuildCamera] Camera culling mask: " + buildCamera.cullingMask.ToString("X"));
            UnityEngine.Debug.Log("[BuildCamera] Independent camera created");
        }

        public void CreateRenderTexture()
        {
            renderTexture = new RenderTexture(textureWidth, textureHeight, 16, RenderTextureFormat.ARGB32);
            renderTexture.filterMode = FilterMode.Bilinear;
            renderTexture.antiAliasing = 1;
            renderTexture.Create(); // Explicitly create the texture

            if (buildCamera != null)
            {
                buildCamera.targetTexture = renderTexture;
                buildCamera.Render(); // Force initial render
            }

            UnityEngine.Debug.Log("[BuildCamera] Render texture created (optimized): " + textureWidth + "x" + textureHeight + " (ARGB32)");
        }

        private void FindEditorCamera()
        {
            Camera[] allCameras = FindObjectsOfType<Camera>();
            foreach (Camera cam in allCameras)
            {
                if (cam.name == "Main Camera" || cam.name.Contains("Editor"))
                {
                    editorCamera = cam.transform;
                    UnityEngine.Debug.Log("[BuildCamera] Found editor camera at: " + editorCamera.name);
                    break;
                }
            }

            if (editorCamera == null)
            {
                UnityEngine.Debug.LogWarning("[BuildCamera] Could not find main editor camera");
            }
        }

        public void LateUpdate()
        {
            if (buildCamera == null || !buildCamera.isActiveAndEnabled)
                return;

            UpdateCameraPosition();

            // Stream to FFmpeg if active
            if (streamingToFFmpeg && ffmpegProcess != null && !ffmpegProcess.HasExited)
            {
                StreamFrameToFFmpeg();
            }
        }

        private void StreamFrameToFFmpeg()
        {
            if (renderTexture == null || !streamingToFFmpeg)
                return;

            // Time-based frame skipping: send frame only every streamFrameInterval seconds
            if (Time.time - lastStreamTime < streamFrameInterval)
                return;

            lastStreamTime = Time.time;

            try
            {
                // Initialize cache if needed
                if (cachedScreenshot == null)
                {
                    cachedScreenshot = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGB24, false);
                    rgbDataCache = new byte[renderTexture.width * renderTexture.height * 3];
                }

                // Read pixels from RenderTexture
                RenderTexture.active = renderTexture;
                cachedScreenshot.ReadPixels(new Rect(0, 0, renderTexture.width, renderTexture.height), 0, 0);
                cachedScreenshot.Apply(false);  // Don't upload to GPU
                RenderTexture.active = null;

                // Get raw RGB bytes with vertical flip (Unity reads pixels upside down)
                Color[] pixels = cachedScreenshot.GetPixels();

                int width = renderTexture.width;
                int height = renderTexture.height;

                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        // Flip vertically: read from bottom to top
                        int sourceIdx = (height - 1 - y) * width + x;
                        int destIdx = (y * width + x) * 3;

                        Color pixel = pixels[sourceIdx];
                        rgbDataCache[destIdx] = (byte)(pixel.r * 255f);
                        rgbDataCache[destIdx + 1] = (byte)(pixel.g * 255f);
                        rgbDataCache[destIdx + 2] = (byte)(pixel.b * 255f);
                    }
                }

                // Write to stdin (non-blocking when possible)
                if (ffmpegInputStream != null && ffmpegProcess != null && !ffmpegProcess.HasExited)
                {
                    try
                    {
                        ffmpegInputStream.Write(rgbDataCache, 0, rgbDataCache.Length);
                        ffmpegInputStream.Flush();
                        frameCounter++;
                    }
                    catch (System.Exception writeEx)
                    {
                        UnityEngine.Debug.LogWarning("[BuildCamera] Write to FFmpeg failed: " + writeEx.Message);
                    }
                }
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogWarning("[BuildCamera] FFmpeg stream error: " + e.Message);
            }
        }

        private void UpdateCameraPosition()
        {
            if (buildCamera == null)
                return;

            // Update pivot point based on vessel position if using vessel-relative coordinates
            UpdatePivotPoint();

            // Make sure the camera is enabled
            buildCamera.enabled = true;

            // Calculate camera position based on pivot
            Vector3 offset;

            if (autoRotateEnabled)
            {
                // Auto-rotate around pivot
                // Calculate angle using frame-rate independent rotation
                // rotationSpeed is in revolutions per 10 seconds (as per original design)
                float rotationsPerSecond = rotationSpeed / 10f;
                float angle = Time.time * rotationsPerSecond * 360f; // Full rotation
                float radians = angle * Mathf.Deg2Rad;

                // Position camera at distance from pivot, orbiting around Y axis
                offset = new Vector3(
                    Mathf.Cos(radians) * cameraDistance,
                    cameraHeight,
                    Mathf.Sin(radians) * cameraDistance
                );
            }
            else
            {
                // Static position when orbit is disabled - still respect distance/height but no rotation
                offset = new Vector3(
                    cameraDistance,
                    cameraHeight,
                    cameraDistance
                );
            }

            buildCamera.transform.position = pivotPoint + offset;
            buildCamera.transform.LookAt(pivotPoint + Vector3.up * (cameraHeight * 0.5f));
        }

        private void UpdatePivotPoint()
        {
            // Pivot is always in world space - independent of vessel/hangar
            // This allows camera to be positioned freely in the scene
            pivotPoint = pivotOffsetFromVessel;
        }

        public void SetPivot(Vector3 newPivot)
        {
            pivotOffsetFromVessel = newPivot;
        }

        public Vector3 GetPivotAbsolute()
        {
            return pivotPoint;
        }

        public Vector3 GetPivotRelative()
        {
            return pivotOffsetFromVessel;
        }

        public float GetCameraDistance()
        {
            return cameraDistance;
        }

        public float GetCameraHeight()
        {
            return cameraHeight;
        }

        public float GetRotationSpeed()
        {
            return rotationSpeed;
        }

        public bool GetAutoRotateEnabled()
        {
            return autoRotateEnabled;
        }

        public void ResetPivot()
        {
            pivotOffsetFromVessel = Vector3.zero;
            pivotPoint = Vector3.zero;
            UnityEngine.Debug.Log("[BuildCamera] Pivot reset to (0, 0, 0)");
            SaveSettings();
        }

        public void SetCameraEnabled(bool enabled)
        {
            if (buildCamera != null)
            {
                buildCamera.enabled = enabled;
                UnityEngine.Debug.Log("[BuildCamera] Camera " + (enabled ? "enabled" : "disabled"));
            }
        }

        public void StartStreamingToFFmpeg()
        {
            // Double-check that everything is cleaned up
            if (streamingToFFmpeg || ffmpegProcess != null || ffmpegInputStream != null)
            {
                UnityEngine.Debug.LogWarning("[BuildCamera] Previous stream not fully cleaned up. Forcing cleanup...");
                StopStreamingToFFmpeg();
                System.Threading.Thread.Sleep(500); // Wait for cleanup
            }

            try
            {
                // Build FFmpeg command
                string ffmpegPath = GetFFmpegPath();

                if (!File.Exists(ffmpegPath))
                {
                    UnityEngine.Debug.LogError("[BuildCamera] FFmpeg not found at: " + ffmpegPath);
                    UnityEngine.Debug.LogError("[BuildCamera] Tried path: " + ffmpegPath);
                    return;
                }

                UnityEngine.Debug.Log("[BuildCamera] Found FFmpeg at: " + ffmpegPath);

                string ffmpegArgs = string.Format(
                    "-fflags nobuffer -f rawvideo -pixel_format rgb24 -video_size {0}x{1} -framerate 30 -i pipe:0 " +
                    "-c:v libx264 -preset veryfast -b:v 32000k -bufsize 50000k -f mpegts tcp://127.0.0.1:1234",
                    textureWidth, textureHeight);

                UnityEngine.Debug.Log("[BuildCamera] FFmpeg args: " + ffmpegArgs);

                // Start FFmpeg process with NON-BLOCKING mode
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = ffmpegPath,
                    Arguments = ffmpegArgs,
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                };

                ffmpegProcess = Process.Start(psi);

                if (ffmpegProcess == null)
                {
                    UnityEngine.Debug.LogError("[BuildCamera] Process.Start returned null!");
                    return;
                }

                // Czekaj aż FFmpeg się uruchomi i TCP listener będzie aktywny
                System.Threading.Thread.Sleep(1000); // 1 sekunda

                ffmpegInputStream = ffmpegProcess.StandardInput.BaseStream;

                // Start thread to read FFmpeg stderr for debugging
                System.Threading.ThreadPool.QueueUserWorkItem(_ => MonitorFFmpegError());

                streamingToFFmpeg = true;
                frameCounter = 0;

                UnityEngine.Debug.Log("[BuildCamera] FFmpeg streaming started!");
                UnityEngine.Debug.Log("[BuildCamera] Sending raw RGB24 stream (" + textureWidth + "x" + textureHeight + " @ 60fps)");
                UnityEngine.Debug.Log("[BuildCamera] Output: MPEG-TS TCP to 127.0.0.1:1234");
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("[BuildCamera] Failed to start FFmpeg: " + e.Message);
                UnityEngine.Debug.LogError("[BuildCamera] Exception type: " + e.GetType().Name);
                UnityEngine.Debug.LogError("[BuildCamera] Stack trace: " + e.StackTrace);
                streamingToFFmpeg = false;
                if (ffmpegProcess != null)
                {
                    ffmpegProcess.Dispose();
                    ffmpegProcess = null;
                }
            }
        }

        private void MonitorFFmpegError()
        {
            try
            {
                if (ffmpegProcess == null)
                    return;

                string error = ffmpegProcess.StandardError.ReadToEnd();
                if (!string.IsNullOrEmpty(error))
                {
                    UnityEngine.Debug.LogError("[BuildCamera] FFmpeg stderr: " + error);
                }

                // Also log when FFmpeg exits
                ffmpegProcess.WaitForExit();
                UnityEngine.Debug.LogError("[BuildCamera] FFmpeg process exited with code: " + ffmpegProcess.ExitCode);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("[BuildCamera] Error monitoring FFmpeg: " + e.Message);
            }
        }

        private string GetFFmpegPath()
        {
            // Try KSP root first
            string kspRoot = null;

            // Method 1: Use Application.dataPath (GameData folder)
            string dataPath = Application.dataPath; // KSP/GameData
            if (!string.IsNullOrEmpty(dataPath))
            {
                kspRoot = Path.GetDirectoryName(dataPath); // KSP folder
                string ffmpegPath = Path.Combine(kspRoot, "ffmpeg", "ffmpeg.exe");
                UnityEngine.Debug.Log("[BuildCamera] Checking Method 1 - KSP root: " + kspRoot);
                UnityEngine.Debug.Log("[BuildCamera] Looking for: " + ffmpegPath);
                if (File.Exists(ffmpegPath))
                {
                    UnityEngine.Debug.Log("[BuildCamera] Found FFmpeg via Method 1!");
                    return ffmpegPath;
                }
            }

            // Method 2: Try system PATH
            try
            {
                string pathEnv = System.Environment.GetEnvironmentVariable("PATH");
                if (pathEnv != null)
                {
                    string[] paths = pathEnv.Split(Path.PathSeparator);
                    foreach (string dir in paths)
                    {
                        string candidate = Path.Combine(dir, "ffmpeg.exe");
                        if (File.Exists(candidate))
                        {
                            UnityEngine.Debug.Log("[BuildCamera] Found FFmpeg in PATH: " + candidate);
                            return candidate;
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogWarning("[BuildCamera] Error checking PATH: " + e.Message);
            }

            UnityEngine.Debug.LogError("[BuildCamera] FFmpeg not found in any location!");
            return "ffmpeg.exe";
        }

        public void StopStreamingToFFmpeg()
        {
            if (!streamingToFFmpeg)
                return;

            try
            {
                streamingToFFmpeg = false;

                // Close input stream first
                if (ffmpegInputStream != null)
                {
                    try
                    {
                        ffmpegInputStream.Close();
                    }
                    catch { }
                    try
                    {
                        ffmpegInputStream.Dispose();
                    }
                    catch { }
                    ffmpegInputStream = null;
                }

                // Then close and kill process
                if (ffmpegProcess != null)
                {
                    try
                    {
                        if (!ffmpegProcess.HasExited)
                        {
                            // Only close StandardInput if it hasn't been closed/disposed
                            if (ffmpegProcess.StandardInput != null)
                            {
                                try
                                {
                                    ffmpegProcess.StandardInput.Close();
                                }
                                catch { }
                            }
                            ffmpegProcess.WaitForExit(2000);
                            if (!ffmpegProcess.HasExited)
                                ffmpegProcess.Kill();
                        }
                    }
                    catch (System.Exception ex)
                    {
                        UnityEngine.Debug.LogWarning("[BuildCamera] Error closing FFmpeg process: " + ex.Message);
                    }

                    try
                    {
                        ffmpegProcess.Dispose();
                    }
                    catch { }
                    ffmpegProcess = null;
                }

                UnityEngine.Debug.Log("[BuildCamera] FFmpeg streaming stopped. Frames sent: " + frameCounter);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("[BuildCamera] Error stopping stream: " + e.Message);
                // Force reset even if exception occurred
                streamingToFFmpeg = false;
                ffmpegProcess = null;
                ffmpegInputStream = null;
            }
        }

        public bool IsStreamingToFFmpeg()
        {
            return streamingToFFmpeg && ffmpegProcess != null && !ffmpegProcess.HasExited;
        }

        public bool IsPipeConnected()
        {
            return IsStreamingToFFmpeg();
        }

        public void SetAutoRotate(bool enabled)
        {
            autoRotateEnabled = enabled;
        }

        public void SetRotationSpeed(float speed)
        {
            rotationSpeed = Mathf.Clamp(speed, 0f, 100f);
        }

        public void SetCameraDistance(float distance)
        {
            cameraDistance = Mathf.Clamp(distance, 5f, 500f);
        }

        public void SetCameraHeight(float height)
        {
            cameraHeight = Mathf.Clamp(height, -200f, 200f);
        }

        public void RefreshVessel()
        {
            // This is the biggest performance win - stops all GPU rendering
            if (buildCamera != null)
            {
                buildCamera.enabled = false;
                buildCamera.enabled = true;
            }
        }

        public bool IsVesselDetected()
        {
            // No longer tracking vessel - camera is independent
            return true;
        }

        // Settings persistence
        private string GetSettingsPath()
        {
            // Get the directory where this DLL is located
            string modPath = System.IO.Path.GetDirectoryName(typeof(BuildCameraRenderer).Assembly.Location);
            string settingsFile = System.IO.Path.Combine(modPath, "settings.json");
            UnityEngine.Debug.Log("[BuildCamera] Settings path: " + settingsFile);
            return settingsFile;
        }

        public void SaveSettings()
        {
            try
            {
                string settingsPath = GetSettingsPath();
                var settings = new Dictionary<string, object>
                {
                    { "pivotX", pivotOffsetFromVessel.x },
                    { "pivotY", pivotOffsetFromVessel.y },
                    { "pivotZ", pivotOffsetFromVessel.z },
                    { "cameraDistance", cameraDistance },
                    { "cameraHeight", cameraHeight },
                    { "rotationSpeed", rotationSpeed },
                    { "autoRotateEnabled", autoRotateEnabled }
                };

                string json = JsonConvert(settings);
                File.WriteAllText(settingsPath, json);
                UnityEngine.Debug.Log("[BuildCamera] Settings saved to: " + settingsPath);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError("[BuildCamera] Failed to save settings: " + e.Message);
            }
        }

        public void LoadSettings()
        {
            try
            {
                string settingsPath = GetSettingsPath();
                if (!File.Exists(settingsPath))
                    return;

                string json = File.ReadAllText(settingsPath);
                var settings = JsonDeconvert(json);

                if (settings.ContainsKey("pivotX"))
                    pivotOffsetFromVessel.x = (float)settings["pivotX"];
                if (settings.ContainsKey("pivotY"))
                    pivotOffsetFromVessel.y = (float)settings["pivotY"];
                if (settings.ContainsKey("pivotZ"))
                    pivotOffsetFromVessel.z = (float)settings["pivotZ"];
                if (settings.ContainsKey("cameraDistance"))
                    cameraDistance = (float)settings["cameraDistance"];
                if (settings.ContainsKey("cameraHeight"))
                    cameraHeight = (float)settings["cameraHeight"];
                if (settings.ContainsKey("rotationSpeed"))
                    rotationSpeed = (float)settings["rotationSpeed"];
                if (settings.ContainsKey("autoRotateEnabled"))
                    autoRotateEnabled = (bool)settings["autoRotateEnabled"];

                UnityEngine.Debug.Log("[BuildCamera] Settings loaded from: " + settingsPath);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogWarning("[BuildCamera] Failed to load settings: " + e.Message);
            }
        }

        private string JsonConvert(Dictionary<string, object> dict)
        {
            string json = "{";
            bool first = true;
            foreach (var kvp in dict)
            {
                if (!first) json += ",";
                json += "\"" + kvp.Key + "\":";
                if (kvp.Value is string)
                    json += "\"" + kvp.Value + "\"";
                else if (kvp.Value is bool)
                    json += (bool)kvp.Value ? "true" : "false";
                else
                    json += kvp.Value.ToString();
                first = false;
            }
            json += "}";
            return json;
        }

        private Dictionary<string, object> JsonDeconvert(string json)
        {
            var dict = new Dictionary<string, object>();
            json = json.Trim();
            if (json.StartsWith("{")) json = json.Substring(1);
            if (json.EndsWith("}")) json = json.Substring(0, json.Length - 1);

            string[] pairs = json.Split(',');
            foreach (string pair in pairs)
            {
                string[] kv = pair.Split(':');
                if (kv.Length == 2)
                {
                    string key = kv[0].Trim().Trim('"');
                    string value = kv[1].Trim().Trim('"');

                    if (value == "true")
                        dict[key] = true;
                    else if (value == "false")
                        dict[key] = false;
                    else if (float.TryParse(value, out float fVal))
                        dict[key] = fVal;
                    else
                        dict[key] = value;
                }
            }
            return dict;
        }

        public void Cleanup()
        {
            // Stop FFmpeg streaming if active
            if (streamingToFFmpeg)
            {
                StopStreamingToFFmpeg();
            }

            if (buildCamera != null)
            {
                Object.Destroy(buildCamera.gameObject);
                buildCamera = null;
            }

            if (renderTexture != null)
            {
                Object.Destroy(renderTexture);
                renderTexture = null;
            }

            // Clean up cached texture and buffer
            if (cachedScreenshot != null)
            {
                Object.Destroy(cachedScreenshot);
                cachedScreenshot = null;
            }

            rgbDataCache = null;

            UnityEngine.Debug.Log("[BuildCamera] Renderer cleaned up");
        }
    }
}
