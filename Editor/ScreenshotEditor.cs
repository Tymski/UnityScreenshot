using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Tymski
{
    // Editor window for capturing Game View screenshots in Unity 6.
    public class Screenshot : EditorWindow
    {
        private const string DIRECTORY_PREF_KEY = "Tymski.Screenshot.Directory";
        private const string DEFAULT_DIRECTORY = "Screenshots";
        private const string MENU_PATH = "Tools/Tymski/Screenshots/";

        // Stores the active output folder across menu actions and window redraws.
        private static string directory = DEFAULT_DIRECTORY;

        // Tracks the most recently captured screenshot file path.
        private static string latestScreenshotPath = "";

        private bool stylesInitialized = false;
        private GUIStyle bigTextStyle;
        private GUIStyle richTextStyle;
        private GUIStyle bigButtonStyle;

        private void OnEnable()
        {
            // Load saved directory path from EditorPrefs.
            directory = EditorPrefs.GetString(DIRECTORY_PREF_KEY, DEFAULT_DIRECTORY);
        }

        private void OnDisable()
        {
            // Save current directory path before the window unloads.
            EditorPrefs.SetString(DIRECTORY_PREF_KEY, directory);
        }

        private void InitStyles()
        {
            stylesInitialized = true;

            bigTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold
            };

            richTextStyle = new GUIStyle(GUI.skin.label)
            {
                richText = true
            };

            bigButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fixedHeight = 35,
                fontSize = 14
            };
        }

        private void OnGUI()
        {
            if (!stylesInitialized)
            {
                InitStyles();
            }

            // Pick the dark or light Game View icon available in the current theme.
            Texture icon = EditorGUIUtility.IconContent("d_UnityEditor.GameView").image
                           ?? EditorGUIUtility.IconContent("UnityEditor.GameView").image;

            GUILayout.Label(new GUIContent("Game Screenshots", icon), bigTextStyle);

            if (GUILayout.Button("Take a screenshot", bigButtonStyle))
            {
                TakeScreenshot();
            }

            GUILayout.Space(4);
            GUILayout.Label($"Resolution: <b>{GetResolution()}</b>", richTextStyle);
            GUILayout.Label($"Directory: <b>{directory}</b>", richTextStyle);

            GUILayout.Space(6);

            if (GUILayout.Button("Reveal in Explorer"))
            {
                RevealInExplorer();
            }

            if (GUILayout.Button("Change Directory"))
            {
                ChangeDirectory();
            }
        }

        [MenuItem(MENU_PATH + "Open Window")]
        public static void ShowWindow()
        {
            GetWindow<Screenshot>("Screenshots");
        }

        [MenuItem(MENU_PATH + "Reveal in Explorer")]
        private static void RevealInExplorer()
        {
            // Highlight the latest screenshot if it still exists on disk.
            if (!string.IsNullOrEmpty(latestScreenshotPath) && File.Exists(latestScreenshotPath))
            {
                EditorUtility.RevealInFinder(latestScreenshotPath);
                return;
            }

            string targetDir = string.IsNullOrWhiteSpace(directory) ? DEFAULT_DIRECTORY : directory;
            if (!Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            EditorUtility.RevealInFinder(targetDir);
        }

        [MenuItem(MENU_PATH + "Take a Screenshot")]
        private static void TakeScreenshot()
        {
            string targetDir = string.IsNullOrWhiteSpace(directory) ? DEFAULT_DIRECTORY : directory;
            if (!Directory.Exists(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string filename = $"{timestamp}.png";
            string fullPath = Path.Combine(targetDir, filename);

            // Capture is queued and written to disk at the end of the frame.
            ScreenCapture.CaptureScreenshot(fullPath);
            latestScreenshotPath = fullPath;

            Debug.Log($"Screenshot <b>{filename}</b> saved in <b>{targetDir}</b> with resolution <b>{GetResolution()}</b>");
        }

        [MenuItem(MENU_PATH + "Change save directory")]
        private static void ChangeDirectory()
        {
            string selectedPath = EditorUtility.OpenFolderPanel("Save Screenshots folder", directory, "");

            // Keep existing directory if the folder dialog is canceled.
            if (string.IsNullOrEmpty(selectedPath))
            {
                return;
            }

            directory = selectedPath;
            EditorPrefs.SetString(DIRECTORY_PREF_KEY, directory);
            Debug.Log($"New screenshots will be saved in: {directory}");
        }

        private static string GetResolution()
        {
            // Query active Game View dimensions using the Unity 6 PlayModeWindow API.
            PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
            return $"{width}x{height}";
        }
    }
}
