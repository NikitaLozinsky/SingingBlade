using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Kingmaker;
using UnityEngine;

namespace SingingBlade
{
    // Выделенный телеметрический логгер мода (пишет в Mods\SingingBlade\SingingBladeDebug.log,
    // ротируя предыдущий запуск в SingingBladeDebug.prev.log).
    //
    // Зачем отдельный файл помимо Player.log: в Player.log десятки тысяч строк чужих модов
    // и движка. Здесь хранится чистая хронология событий SingingBlade с миллисекундами,
    // метриками сессии, состоянием локаций/сущностей и полными стек-трейсами любых ошибок.
    internal static class SingingBladeTelemetry
    {
        private static readonly object Sync = new object();
        private static string _logPath;
        private static bool _initialized;

        // Счётчики и последние снимки состояния за текущую игровую сессию.
        public static int ShrineSpawnAttempts;
        public static int ShrineSpawnSuccesses;
        public static int ShrineSpawnFailures;
        public static int ShrineClaimedCount;
        public static string LastShrineDecision = "none";
        public static string LastShrineSpawnInfo = "none";

        public static int ReachForStarsActivations;
        public static int StarlightVfxAttached;
        public static int StarlightVfxDetached;
        public static int StarlightVfxErrors;
        public static string LastStarlightVfxInfo = "none";

        public static int StormSuppressedCount;
        public static bool InnkeeperHookOk;
        public static bool StorytellerHookOk;

        public static int ErrorCount;
        public static string LastErrorSummary = "none";

        public static string LogFilePath
        {
            get
            {
                EnsureInitialized();
                return _logPath;
            }
        }

        public static void Initialize(string version)
        {
            lock (Sync)
            {
                try
                {
                    var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
                    _logPath = Path.Combine(dir, "SingingBladeDebug.log");
                    var prevPath = Path.Combine(dir, "SingingBladeDebug.prev.log");

                    if (File.Exists(_logPath))
                    {
                        try
                        {
                            if (File.Exists(prevPath)) File.Delete(prevPath);
                            File.Move(_logPath, prevPath);
                        }
                        catch
                        {
                            // Не мешаем старту, если файл занят
                        }
                    }

                    var sb = new StringBuilder();
                    sb.AppendLine("========================================================================");
                    sb.AppendLine($"SingingBlade Debug & Telemetry Log — v{version}");
                    sb.AppendLine("Started: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
                    sb.AppendLine("Unity: " + Application.unityVersion + " | OS: " + Environment.OSVersion);
                    sb.AppendLine("Assembly: " + Assembly.GetExecutingAssembly().Location);
                    sb.AppendLine("========================================================================");
                    File.WriteAllText(_logPath, sb.ToString(), Encoding.UTF8);
                    _initialized = true;
                }
                catch
                {
                    _initialized = false;
                }
            }
        }

        public static void Info(string category, string message)
        {
            WriteLine("INFO", category, message);
        }

        public static void Verbose(string category, string message)
        {
            WriteLine("VERB", category, message);
        }

        public static void Warn(string category, string message)
        {
            WriteLine("WARN", category, message);
        }

        public static void Error(string category, string where, Exception e)
        {
            ErrorCount++;
            LastErrorSummary = $"{where}: {e?.GetType().Name}: {e?.Message}";

            var sb = new StringBuilder();
            sb.Append(where).Append(" -> ");
            if (e == null)
            {
                sb.Append("<null exception>");
            }
            else
            {
                sb.AppendLine(e.GetType().FullName + ": " + e.Message);
                sb.AppendLine(e.StackTrace ?? "<no stack trace>");
                var inner = e.InnerException;
                var depth = 0;
                while (inner != null && depth++ < 4)
                {
                    sb.AppendLine($"  --- Inner[{depth}] {inner.GetType().FullName}: {inner.Message}");
                    sb.AppendLine("  " + (inner.StackTrace ?? "<no stack trace>"));
                    inner = inner.InnerException;
                }
            }

            WriteLine("ERROR", category, sb.ToString().TrimEnd());
        }

        public static string BuildMetricsSummary()
        {
            var area = Game.Instance?.CurrentlyLoadedArea;
            var part = Game.Instance?.CurrentlyLoadedAreaPart;
            var mc = Game.Instance?.Player?.MainCharacter.Value;

            var sb = new StringBuilder();
            sb.AppendLine("Telemetry Snapshot:");
            sb.AppendLine($"  Area: {(area != null ? area.name + " (" + area.AssetGuid + ")" : "<null>")}");
            sb.AppendLine($"  AreaPart: {(part != null ? part.name + " (" + part.AssetGuid + ")" : "<null>")}");
            if (mc != null)
            {
                sb.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "  MC: '{0}' pos=({1:0.00}, {2:0.00}, {3:0.00})",
                    mc.CharacterName, mc.Position.x, mc.Position.y, mc.Position.z));
            }
            sb.AppendLine($"  Shrine: attempts={ShrineSpawnAttempts}, ok={ShrineSpawnSuccesses}, fail={ShrineSpawnFailures}, claimed={ShrineClaimedCount}");
            sb.AppendLine($"  Shrine.LastDecision: {LastShrineDecision}");
            sb.AppendLine($"  Shrine.LastSpawn: {LastShrineSpawnInfo}");
            sb.AppendLine($"  ReachForStars: activations={ReachForStarsActivations}, vfxAttached={StarlightVfxAttached}, vfxDetached={StarlightVfxDetached}, vfxErrors={StarlightVfxErrors}, stormSuppressed={StormSuppressedCount}");
            sb.AppendLine($"  StarlightVfx.Last: {LastStarlightVfxInfo}");
            sb.AppendLine($"  Hooks: Innkeeper={InnkeeperHookOk}, Storyteller={StorytellerHookOk}");
            sb.AppendLine($"  Errors: count={ErrorCount}, last={LastErrorSummary}");
            sb.AppendLine($"  LogFile: {LogFilePath}");
            return sb.ToString().TrimEnd();
        }

        private static void EnsureInitialized()
        {
            if (_initialized && !string.IsNullOrEmpty(_logPath)) return;
            Initialize("runtime");
        }

        private static void WriteLine(string level, string category, string message)
        {
            lock (Sync)
            {
                try
                {
                    EnsureInitialized();
                    if (string.IsNullOrEmpty(_logPath)) return;

                    var ts = DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
                    var line = $"[{ts}] [{level}] [{category}] {message}{Environment.NewLine}";
                    File.AppendAllText(_logPath, line, Encoding.UTF8);
                }
                catch
                {
                    // Телеметрия никогда не должна ронять игру
                }
            }
        }
    }
}
