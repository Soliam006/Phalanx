// ============================================================
// PLAY MODE TEST BOOTSTRAP — MULTI-FRAME VARIANT
// Verifies the full placement workflow: arm a card, simulate a
// real mouse click on a grid cell, confirm money drops, the cell
// becomes occupied, and a unit prefab spawns.
// ============================================================
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Reflection;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
#endif

namespace Unity.AI.Assistant.PlayModeTest
{
    [InitializeOnLoad]
    internal static class PlayModeTestRunner
    {
        private const string StateKey = "PlayModeTest.State";
        private const string ResultKey = "PlayModeTest.Result";
        private const string ScriptPathKey = "PlayModeTest.ScriptPath";
        private const string SentinelLog = "PLAY_MODE_TEST_COMPLETE";

        private static readonly int WaitFrames = SessionState.GetInt("PlayModeTest.WaitFrames", 5);
        private static readonly float TestTimeout = SessionState.GetFloat("PlayModeTest.TestTimeout", 15.0f);

        private static List<string> _capturedLogs = new List<string>();
        private const int MaxCapturedLogs = 50;

        static PlayModeTestRunner()
        {
            string state = SessionState.GetString(StateKey, "Idle");
            switch (state)
            {
                case "Idle":
                    break;
                case "WaitingForCompile":
                    Debug.Log("[PlayModeTest] Bootstrap compiled. Scheduling Play Mode entry.");
                    EditorApplication.delayCall += () =>
                    {
                        SessionState.SetString(StateKey, "EnteringPlayMode");
                        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
                        EditorApplication.isPlaying = true;
                    };
                    break;
                case "EnteringPlayMode":
                    EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
                    if (EditorApplication.isPlaying)
                    {
                        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                        SessionState.SetString(StateKey, "InPlayMode");
                        EditorApplication.update += WaitFramesThenRun;
                    }
                    break;
                case "InPlayMode":
                    if (EditorApplication.isPlaying)
                    {
                        EditorApplication.update += WaitFramesThenRun;
                    }
                    break;
                case "Done":
                    Debug.Log(SentinelLog);
                    EditorApplication.delayCall += SelfDestruct;
                    break;
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode)
            {
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                SessionState.SetString(StateKey, "InPlayMode");
                EditorApplication.update += WaitFramesThenRun;
            }
        }

        private static int _frameCount = 0;
        private static bool _setupDone = false;
        private static bool _testDone = false;
        private static double _testStartTime = 0;

        private static void WaitFramesThenRun()
        {
            _frameCount++;
            if (_frameCount < WaitFrames) return;
            if (_testDone) return;

            if (!_setupDone)
            {
                _setupDone = true;
                Application.logMessageReceived += OnLogMessage;
                _testStartTime = EditorApplication.timeSinceStartup;
                try { Setup(); }
                catch (System.Exception e)
                {
                    Debug.LogError("[PlayModeTest] Setup threw exception: " + e);
                    FinishTest(true, e.Message);
                }
                return;
            }

            float elapsed = (float)(EditorApplication.timeSinceStartup - _testStartTime);
            bool timedOut = elapsed >= TestTimeout;
            try
            {
                bool complete = Tick(elapsed);
                if (complete || timedOut)
                {
                    FinishTest(timedOut && !complete, timedOut ? "Test timed out" : null);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[PlayModeTest] Tick threw exception: " + e);
                FinishTest(true, e.Message);
            }
        }

        private static void FinishTest(bool isError, string errorMessage)
        {
            _testDone = true;
            EditorApplication.update -= WaitFramesThenRun;
            Application.logMessageReceived -= OnLogMessage;

            string resultJson;
            try { resultJson = GetResult(); }
            catch (System.Exception e)
            {
                resultJson = JsonUtility.ToJson(new TestResult { success = false, error = "GetResult threw: " + e.Message, logs = _capturedLogs.ToArray() });
            }
            if (isError && errorMessage != null)
            {
                resultJson = JsonUtility.ToJson(new TestResult { success = false, error = errorMessage, logs = _capturedLogs.ToArray() });
            }
            SessionState.SetString(ResultKey, resultJson);
            SessionState.SetString(StateKey, "Done");
            EditorApplication.isPlaying = false;
        }

        private static void OnLogMessage(string message, string stackTrace, LogType type)
        {
            if (_capturedLogs.Count >= MaxCapturedLogs) return;
            if (type == LogType.Error || type == LogType.Exception ||
                message.Contains("[Test]") || message.Contains("Placed ") ||
                message.Contains("Selected ") || message.Contains("Cell Occupied") ||
                message.Contains("Not Enough Money"))
            {
                _capturedLogs.Add("[" + type + "] " + message);
            }
        }

        private static void SelfDestruct()
        {
            string scriptPath = SessionState.GetString(ScriptPathKey, "");
            if (!string.IsNullOrEmpty(scriptPath) && AssetDatabase.AssetPathExists(scriptPath))
            {
                AssetDatabase.DeleteAsset(scriptPath);
            }
            SessionState.EraseString(StateKey);
            SessionState.EraseString(ScriptPathKey);
        }

        [System.Serializable]
        private class TestResult
        {
            public bool success;
            public string error;
            public string[] logs;
            public int moneyBefore;
            public int moneyAfter;
            public bool cellOccupiedBefore;
            public bool cellOccupiedAfter;
            public bool unitSpawned;
        }

        // --- Test state ---
        private static int _lane = 2;
        private static int _column = 4;
        private static Vector2 _targetScreen;
        private static object _grid;
        private static object _money;
        private static int _moneyBefore;
        private static bool _occupiedBefore;
        private static bool _pressed;
        private static bool _released;
        private static int _unitsBefore;

        private static void Setup()
        {
            var managers = GameObject.Find("Managers");
            var gridGo = GameObject.Find("GridManager");
            if (managers == null || gridGo == null)
            {
                throw new System.Exception("Managers or GridManager not found in scene");
            }

            var pm = managers.GetComponent("PlacementManager");
            _money = managers.GetComponent("MoneyManager");
            _grid = gridGo.GetComponent("GridManager");
            if (pm == null || _money == null || _grid == null)
            {
                throw new System.Exception("PlacementManager/MoneyManager/GridManager component missing");
            }

            // Give the player enough money to afford the Archer (cost 120).
            Invoke(_money, "AddMoney", new object[] { 2000 });
            _moneyBefore = (int)GetProp(_money, "CurrentMoney");

            // Confirm target cell empty before placement.
            _occupiedBefore = (bool)Invoke(_grid, "IsOccupied", new object[] { _lane, _column });

            // Count existing units (ArcherUnit clone) before placement.
            _unitsBefore = CountUnits();

            // Load the Archer UnitData and arm the selection (equivalent to clicking the card).
            var archerData = AssetDatabase.LoadAssetAtPath(
                "Assets/Data/UnitData/SpartanArcher.asset", typeof(ScriptableObject));
            if (archerData == null) throw new System.Exception("Could not load SpartanArcher.asset");
            Invoke(pm, "SelectUnit", new object[] { archerData });

            // Compute the on-screen position of the target grid cell.
            Vector2 cellWorld = (Vector2)Invoke(_grid, "GetWorldPosition", new object[] { _lane, _column });
            var cam = Camera.main;
            Vector3 screen = cam.WorldToScreenPoint(new Vector3(cellWorld.x, cellWorld.y, 0f));
            _targetScreen = new Vector2(screen.x, screen.y);

#if ENABLE_INPUT_SYSTEM
            // Move the simulated mouse over the target cell (no button yet).
            var mouse = InputSystem.GetDevice<Mouse>();
            if (mouse != null)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = _targetScreen, buttons = 0 });
            }
#endif
            Debug.Log("[Test] Setup done. Armed Archer, target cell (" + _lane + "," + _column +
                      ") screen=" + _targetScreen + " moneyBefore=" + _moneyBefore);
        }

        private static bool Tick(float elapsed)
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = InputSystem.GetDevice<Mouse>();
            // Stage 1: press left button over the cell.
            if (!_pressed && elapsed >= 0.3f)
            {
                if (mouse != null)
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = _targetScreen, buttons = 1 });
                _pressed = true;
                return false;
            }
            // Stage 2: release the button one stage later.
            if (!_released && elapsed >= 0.6f)
            {
                if (mouse != null)
                    InputSystem.QueueStateEvent(mouse, new MouseState { position = _targetScreen, buttons = 0 });
                _released = true;
                return false;
            }
#endif
            // Stage 3: give the game a few frames to process, then check the result.
            if (elapsed >= 1.2f)
            {
                return true;
            }
            return false;
        }

        private static string GetResult()
        {
            bool occupiedAfter = _grid != null && (bool)Invoke(_grid, "IsOccupied", new object[] { _lane, _column });
            int moneyAfter = _money != null ? (int)GetProp(_money, "CurrentMoney") : -1;
            int unitsAfter = CountUnits();
            bool spawned = unitsAfter > _unitsBefore;

            bool success = occupiedAfter && spawned && (moneyAfter < _moneyBefore);

            var r = new TestResult
            {
                success = success,
                error = success ? null : "Placement did not complete as expected",
                logs = _capturedLogs.ToArray(),
                moneyBefore = _moneyBefore,
                moneyAfter = moneyAfter,
                cellOccupiedBefore = _occupiedBefore,
                cellOccupiedAfter = occupiedAfter,
                unitSpawned = spawned
            };
            Debug.Log("[Test] Result success=" + success + " occupiedAfter=" + occupiedAfter +
                      " moneyAfter=" + moneyAfter + " unitSpawned=" + spawned);
            return JsonUtility.ToJson(r);
        }

        private static int CountUnits()
        {
            int count = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                if (go.GetComponent("Unit") != null) count++;
            }
            return count;
        }

        // --- Reflection helpers ---
        private static object Invoke(object target, string method, object[] args)
        {
            var t = target.GetType();
            MethodInfo mi = null;
            foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (m.Name == method && m.GetParameters().Length == (args != null ? args.Length : 0))
                {
                    mi = m; break;
                }
            }
            if (mi == null) throw new System.Exception("Method not found: " + method + " on " + t.Name);
            return mi.Invoke(target, args);
        }

        private static object GetProp(object target, string prop)
        {
            var pi = target.GetType().GetProperty(prop, BindingFlags.Public | BindingFlags.Instance);
            if (pi == null) throw new System.Exception("Property not found: " + prop);
            return pi.GetValue(target);
        }
    }
}