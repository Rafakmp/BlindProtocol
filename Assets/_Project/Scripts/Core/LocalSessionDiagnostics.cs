using System;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;

namespace BlindProtocol.Core
{
    // Local triage evidence only; no network telemetry or exception messages are stored here.
    public sealed class LocalSessionDiagnostics : MonoBehaviour
    {
        private readonly float[] recentFrames = new float[1800];
        private int nextFrame;
        private int sampleCount;
        private int errors;
        private int exceptions;
        private float nextSave;
        private float controllableAt;
        private float activeStartedAt;
        private bool writeWarningShown;
        private string reportPath;
        private bool previousSessionUnclean;
        private bool cleanReportWritten;

        private void Start()
        {
            controllableAt = Time.realtimeSinceStartup - M1LabBootstrap.MissionLoadStartedAt;
            activeStartedAt = Time.time;
            string profile = "";
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-bp-profile");
            if (index >= 0 && index + 1 < arguments.Length)
            {
                foreach (char character in arguments[index + 1])
                    if (char.IsLetterOrDigit(character) || character == '-' || character == '_') profile += character;
                if (profile.Length > 32) profile = profile.Substring(0, 32);
            }
            reportPath = Path.Combine(Application.persistentDataPath, "Diagnostics", "session" + (profile.Length > 0 ? "-" + profile : "") + "-last.json");
            try
            {
                if (File.Exists(reportPath))
                {
                    Report previous = JsonUtility.FromJson<Report>(File.ReadAllText(reportPath));
                    previousSessionUnclean = previous != null && previous.schemaVersion >= 2 && !previous.cleanExit;
                    File.Copy(reportPath, reportPath + ".previous", true);
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            { previousSessionUnclean = true; }
            nextSave = Time.unscaledTime + 60f;
            Application.logMessageReceived += OnLog;
            SaveReport();
        }

        private void Update()
        {
            // Exclude offline pause. Keep loading/startup separate from steady-state rendering.
            if (Time.timeScale > 0f && Time.unscaledDeltaTime > 0f)
            {
                recentFrames[nextFrame] = Time.unscaledDeltaTime * 1000f;
                nextFrame = (nextFrame + 1) % recentFrames.Length;
                sampleCount = Math.Min(sampleCount + 1, recentFrames.Length);
            }
            if (Time.unscaledTime < nextSave) return;
            nextSave = Time.unscaledTime + 60f;
            SaveReport();
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Exception) exceptions++;
            else if (type == LogType.Error || type == LogType.Assert) errors++;
        }

        private void SaveReport(bool cleanExit = false)
        {
            if (string.IsNullOrEmpty(reportPath)) return;
            try
            {
                float[] sorted = new float[sampleCount];
                Array.Copy(recentFrames, sorted, sampleCount);
                Array.Sort(sorted);
                string folder = Path.Combine(Application.persistentDataPath, "Diagnostics");
                Directory.CreateDirectory(folder);
                string path = reportPath;
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(new Report
                {
                    schemaVersion = 2,
                    cleanExit = cleanExit,
                    previousSessionUnclean = previousSessionUnclean,
                    recordedUtc = DateTime.UtcNow.ToString("O"),
                    buildId = Application.buildGUID,
                    unityVersion = Application.unityVersion,
                    graphicsDevice = SystemInfo.graphicsDeviceName,
                    graphicsApi = SystemInfo.graphicsDeviceType.ToString(),
                    resolution = Screen.width + "x" + Screen.height,
                    qualityLevel = QualitySettings.GetQualityLevel(),
                    startupSeconds = controllableAt,
                    uptimeSeconds = Time.realtimeSinceStartup,
                    activeSeconds = Time.time - activeStartedAt,
                    recentFrameSamples = sampleCount,
                    p50Milliseconds = Percentile(sorted, .5f),
                    p95Milliseconds = Percentile(sorted, .95f),
                    p99Milliseconds = Percentile(sorted, .99f),
                    maximumRecentMilliseconds = sampleCount > 0 ? sorted[sampleCount - 1] : 0f,
                    unityAllocatedMiB = Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f),
                    workingSetMiB = WorkingSetMiB(),
                    peakWorkingSetMiB = PeakWorkingSetMiB(),
                    errors = errors,
                    exceptions = exceptions
                }, true));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
                if (cleanExit) cleanReportWritten = true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                if (writeWarningShown) return;
                writeWarningShown = true;
                Debug.LogWarning("[Blind Protocol] Local diagnostic report could not be saved: " + exception.GetType().Name);
            }
        }

        private static float Percentile(float[] sorted, float percentile) => sorted.Length == 0 ? 0f
            : sorted[Mathf.Clamp(Mathf.CeilToInt(sorted.Length * percentile) - 1, 0, sorted.Length - 1)];

        private static float WorkingSetMiB()
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            return process.WorkingSet64 / (1024f * 1024f);
        }

        private static float PeakWorkingSetMiB()
        {
            using var process = System.Diagnostics.Process.GetCurrentProcess();
            return process.PeakWorkingSet64 / (1024f * 1024f);
        }

        private void OnApplicationQuit() => SaveReport(true);
        private void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            if (!cleanReportWritten && !string.IsNullOrEmpty(reportPath)) SaveReport(true);
        }

        [Serializable]
        private sealed class Report
        {
            public int schemaVersion;
            public bool cleanExit, previousSessionUnclean;
            public string recordedUtc, buildId, unityVersion, graphicsDevice, graphicsApi, resolution;
            public int qualityLevel, recentFrameSamples, errors, exceptions;
            public float startupSeconds, uptimeSeconds, activeSeconds, p50Milliseconds, p95Milliseconds, p99Milliseconds, maximumRecentMilliseconds, unityAllocatedMiB, workingSetMiB, peakWorkingSetMiB;
        }
    }

    // Only added for "-bp-benchmark": turns the view so every direction is sampled.
    public sealed class BenchmarkTurntable : MonoBehaviour
    {
        private void Update() => transform.Rotate(0f, 24f * Time.unscaledDeltaTime, 0f);
    }
}
