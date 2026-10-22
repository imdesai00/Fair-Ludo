using System;
using System.IO;
using System.Text;
using Ludo.Logic.Perf;
using UnityEngine;
using UnityEngine.UI;

namespace Ludo.Presentation
{
    /// <summary>
    /// Measures the game's own frame times (unscaled, so slow-motion effects do not look like slowness), keeps a
    /// one-second rolling window for the adaptive-quality rule and a whole-run record for reports.
    /// Cheap enough to leave on in release builds: one float write per frame, no allocations.
    /// What it can NOT see: the display's presentation (vsync misses, thermal throttling after the fact).
    /// </summary>
    public sealed class PerfMonitor : MonoBehaviour
    {
        const int RunCapacity = 60 * 60 * 10;   // ten minutes at 60 fps

        readonly FrameStats second = new FrameStats(480);
        readonly FrameStats run = new FrameStats(RunCapacity);
        float accumulator;
        int secondsElapsed;
        int gcAtRunStart;
        float runStartTime;
        string runLabel = "session";

        Text overlay;
        GameObject overlayRoot;
        public GraphicsQuality ResolvedQuality = GraphicsQuality.High;

        /// <summary>Raised once per second with that second's frame statistics.</summary>
        public event Action<FrameSummary> SecondElapsed;

        public bool OverlayVisible
        {
            get => overlayRoot != null && overlayRoot.activeSelf;
            set { if (overlayRoot != null) overlayRoot.SetActive(value); }
        }

        public static PerfMonitor Create()
        {
            var go = new GameObject("PerfMonitor");
            var m = go.AddComponent<PerfMonitor>();
            m.BuildOverlay();
            m.BeginRun("session");
            return m;
        }

        void BuildOverlay()
        {
            var canvasGo = new GameObject("PerfCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            var safeGo = new GameObject("Safe", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            safeGo.AddComponent<SafeAreaFitter>();

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(safeGo.transform, false);
            overlay = textGo.AddComponent<Text>();
            overlay.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            overlay.fontSize = 26;
            overlay.color = new Color(0.4f, 1f, 0.5f, 1f);
            overlay.alignment = TextAnchor.UpperLeft;
            overlay.raycastTarget = false;
            var rt = overlay.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.offsetMin = new Vector2(10f, -120f); rt.offsetMax = new Vector2(-10f, -4f);

            overlayRoot = canvasGo;
            overlayRoot.SetActive(false);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            double ms = dt * 1000.0;
            if (ms > 1000.0) return;          // app was backgrounded or a debugger paused us: not a frame the player saw

            second.Add(ms);
            run.Add(ms);
            accumulator += dt;
            if (accumulator < 1f) return;
            accumulator -= 1f;
            secondsElapsed++;

            var window = second.Summarize();
            second.Clear();

            if (OverlayVisible)
            {
                var all = run.Summarize();
                overlay.text =
                    $"{window.AverageFps:0} fps  p99 {window.P99Ms:0.0} ms  max {window.MaxMs:0}\n" +
                    $"run: avg {all.AverageFps:0.0}  p99 {all.P99Ms:0.0}  hitches {all.Hitches}  GC {GcSinceRunStart()}  mem {Profiling()} MB  [{ResolvedQuality}]";
            }

            if (OverlayVisible && secondsElapsed % 5 == 0)
                Debug.Log($"LUDO_PERF fps={window.AverageFps:0.0} p99ms={window.P99Ms:0.0} maxms={window.MaxMs:0.0} gc={GcSinceRunStart()} memMB={Profiling()} quality={ResolvedQuality}");

            SecondElapsed?.Invoke(window);
        }

        static int GcNow() => GC.CollectionCount(0);

        int GcSinceRunStart() => GcNow() - gcAtRunStart;

        static long Profiling() => UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);

        public void BeginRun(string label)
        {
            run.Clear();
            runLabel = label;
            gcAtRunStart = GcNow();
            runStartTime = Time.unscaledTime;
        }

        public string BuildReport()
        {
            var all = run.Summarize();
            var verdict = PerfBudget.Evaluate(all);
            double minutes = Math.Max(all.Seconds / 60.0, 1e-6);
            int gc = GcSinceRunStart();

            var sb = new StringBuilder();
            sb.AppendLine("LUDO PERFORMANCE REPORT - " + runLabel);
            sb.AppendLine("When (UTC): " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Device: " + SystemInfo.deviceModel + " | " + SystemInfo.operatingSystem);
            sb.AppendLine("RAM " + SystemInfo.systemMemorySize + " MB | cores " + SystemInfo.processorCount + " | " + SystemInfo.processorType);
            sb.AppendLine("GPU: " + SystemInfo.graphicsDeviceName + " (" + SystemInfo.graphicsDeviceType + ")");
#pragma warning disable CS0618
            sb.AppendLine("Screen: " + Screen.width + "x" + Screen.height + " @ " + Screen.currentResolution.refreshRate + " Hz | target fps " + Application.targetFrameRate);
#pragma warning restore CS0618
            sb.AppendLine("Unity " + Application.unityVersion + " | build " + Application.version + (Debug.isDebugBuild ? " | DEVELOPMENT BUILD (numbers are pessimistic)" : " | release build"));
            sb.AppendLine("Graphics: " + ResolvedQuality);
            sb.AppendLine();
            sb.AppendLine($"Frames {all.Frames} over {all.Seconds:0.0} s");
            sb.AppendLine($"Average {all.AverageFps:0.0} fps | 1% low {all.OnePercentLowFps:0.0} fps");
            sb.AppendLine($"Frame ms: p50 {all.P50Ms:0.0} | p95 {all.P95Ms:0.0} | p99 {all.P99Ms:0.0} | max {all.MaxMs:0.0}");
            sb.AppendLine($"Jank >25 ms: {all.JankFrames} ({all.JankPercent:0.0}%) | hitches >50 ms: {all.Hitches}");
            sb.AppendLine($"GC gen-0 collections: {gc} ({gc / minutes:0.0}/min) | managed+native allocated {Profiling()} MB");
            sb.AppendLine();
            sb.AppendLine(verdict.Headline);
            return sb.ToString();
        }

        public string WriteReport(string text)
        {
            string path = Path.Combine(Application.persistentDataPath, "perf_report.txt");
            try { File.WriteAllText(path, text); }
            catch (Exception e) { Debug.LogWarning("Could not write perf report: " + e.Message); }
            Debug.Log("LUDO_PERF_REPORT_BEGIN\n" + text + "LUDO_PERF_REPORT_END");
            return path;
        }
    }
}
