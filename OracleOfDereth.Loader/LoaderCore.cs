using Decal.Adapter;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

[assembly: Guid("153809C7-5D30-12E1-8730-11111104AC1E")]

namespace OracleOfDereth
{
    // Decal owns this bootstrap through its ordinary Plugins registration. The payload is
    // loaded from bytes, allowing OracleOfDereth.dll to be replaced while the client runs.
    [FriendlyName("Oracle Of Dereth")]
    public class LoaderCore : PluginBase
    {
        private const int MaximumAttempts = 10;
        private static readonly TimeSpan Debounce = TimeSpan.FromSeconds(1);
        private readonly object reloadGate = new object();
        private CoreManager subscribedCore;
        private FileSystemWatcher pluginWatcher;
        private Payload payload;
        private bool active;
        private bool reloadPending;
        private bool forceReload;
        private bool reloading;
        private long requestGeneration;
        private DateTime nextAttempt;
        private DateTime lastDllChange;
        private int attempts;
        private string lastError;
        private string watcherError;
        private string rejectedHash;
        private string rejectedError;

        public static string PluginAssemblyNamespace => "OracleOfDereth";
        public static string PluginAssemblyName => "OracleOfDereth.dll";
        public static string PluginAssemblyGuid => "153809C7-5D30-12E1-8730-11111104AC1E";
        public static bool IsPluginLoaded { get; private set; }
        public static string AssemblyDirectory => System.IO.Path.GetDirectoryName(typeof(LoaderCore).Assembly.Location);
        public DateTime LastDllChange { get { lock (reloadGate) return lastDllChange; } }

        protected override void Startup()
        {
            lock (reloadGate)
            {
                if (active) return;
                active = true;
                lastError = null;
                rejectedHash = null;
                rejectedError = null;
            }
            try
            {
                subscribedCore = CoreManager.Current;
                subscribedCore.RenderFrame += Core_RenderFrame;
                subscribedCore.CommandLineText += Core_CommandLineText;
                try
                {
                    pluginWatcher = new FileSystemWatcher(AssemblyDirectory, PluginAssemblyName)
                    {
                        NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
                        IncludeSubdirectories = false
                    };
                    pluginWatcher.Changed += PluginWatcher_Changed;
                    pluginWatcher.Created += PluginWatcher_Changed;
                    pluginWatcher.Deleted += PluginWatcher_Changed;
                    pluginWatcher.Renamed += PluginWatcher_Renamed;
                    pluginWatcher.Error += PluginWatcher_Error;
                    pluginWatcher.EnableRaisingEvents = true;
                }
                catch (Exception ex)
                {
                    Log("Automatic file watching could not start; /ood reload remains available. " + ErrorText(ex));
                }
                QueueReload(immediate: true, force: false);
                ProcessPendingReload();
            }
            catch (Exception ex)
            {
                Log("Loader startup failed: " + ErrorText(ex));
                Shutdown();
            }
        }

        protected override void Shutdown()
        {
            lock (reloadGate)
            {
                active = false;
                reloadPending = false;
                forceReload = false;
                watcherError = null;
                requestGeneration++;
            }
            var core = subscribedCore;
            subscribedCore = null;
            Cleanup(() => { if (core != null) core.RenderFrame -= Core_RenderFrame; });
            Cleanup(() => { if (core != null) core.CommandLineText -= Core_CommandLineText; });
            var watcher = pluginWatcher;
            pluginWatcher = null;
            if (watcher != null)
            {
                Cleanup(() => watcher.EnableRaisingEvents = false);
                watcher.Changed -= PluginWatcher_Changed;
                watcher.Created -= PluginWatcher_Changed;
                watcher.Deleted -= PluginWatcher_Changed;
                watcher.Renamed -= PluginWatcher_Renamed;
                watcher.Error -= PluginWatcher_Error;
                Cleanup(watcher.Dispose);
            }
            var previous = payload;
            payload = null;
            IsPluginLoaded = false;
            if (previous != null) Cleanup(previous.Stop);
        }

        // Watcher callbacks run on worker threads and only update managed state. Decal calls,
        // lifecycle methods, event subscription changes, and logging stay on the client thread.
        private void PluginWatcher_Changed(object sender, FileSystemEventArgs e) => QueueReload(false, false);
        private void PluginWatcher_Renamed(object sender, RenamedEventArgs e) => QueueReload(false, false);
        private void PluginWatcher_Error(object sender, ErrorEventArgs e)
        {
            lock (reloadGate)
            {
                if (!active) return;
                watcherError = "File watcher reported an error: " + ErrorText(e.GetException());
            }
            QueueReload(false, false);
        }

        private void QueueReload(bool immediate, bool force)
        {
            lock (reloadGate)
            {
                if (!active) return;
                lastDllChange = DateTime.UtcNow;
                nextAttempt = immediate ? lastDllChange : lastDllChange + Debounce;
                forceReload |= force;
                reloadPending = true;
                attempts = 0;
                requestGeneration++;
            }
        }

        private void Core_RenderFrame(object sender, EventArgs e) => ProcessPendingReload();

        private void Core_CommandLineText(object sender, ChatParserInterceptEventArgs e)
        {
            string command = (e.Text ?? "").Trim();
            if (command.Equals("/ood reload status", StringComparison.OrdinalIgnoreCase))
            {
                e.Eat = true;
                string pending;
                lock (reloadGate) pending = reloadPending ? "; reload pending" : "";
                Log("Hot reload " + (payload == null ? "has no active payload" : "active for v" + payload.Version) +
                    pending + (lastError == null ? "." : "; last error: " + lastError));
            }
            else if (command.Equals("/ood reload", StringComparison.OrdinalIgnoreCase))
            {
                e.Eat = true;
                QueueReload(immediate: true, force: true);
                // Finish the current command dispatch before replacing handlers subscribed by
                // the payload. The next client frame performs the requested reload.
            }
        }

        private void ProcessPendingReload()
        {
            long generation;
            bool force;
            string watchMessage;
            lock (reloadGate)
            {
                if (!active || reloading) return;
                watchMessage = watcherError;
                watcherError = null;
                if (!reloadPending || DateTime.UtcNow < nextAttempt)
                {
                    if (watchMessage != null) Log(watchMessage);
                    return;
                }
                generation = requestGeneration;
                force = forceReload;
                forceReload = false;
                reloading = true;
            }
            if (watchMessage != null) Log(watchMessage);
            try
            {
                TryLoadPluginAssembly(force);
                lastError = null;
                lock (reloadGate)
                {
                    if (generation == requestGeneration)
                    {
                        reloadPending = false;
                        forceReload = false;
                    }
                }
            }
            catch (Exception ex)
            {
                string error = ErrorText(ex);
                bool report;
                bool exhausted;
                lock (reloadGate)
                {
                    report = attempts == 0 || error != lastError;
                    lastError = error;
                    if (generation == requestGeneration)
                    {
                        attempts++;
                        reloadPending = attempts < MaximumAttempts;
                        nextAttempt = DateTime.UtcNow.AddSeconds(Math.Min(attempts, 5));
                    }
                    exhausted = !reloadPending;
                }
                if (report || exhausted)
                    Log("Hot reload failed" + (payload != null ? "; previous version remains active" : "") +
                        (exhausted ? ". Replace the DLL or use /ood reload to retry. " : "; retrying. ") + error);
            }
            finally
            {
                lock (reloadGate) reloading = false;
            }
        }

        private void TryLoadPluginAssembly(bool force)
        {
            byte[] bytes;
            string path = System.IO.Path.Combine(AssemblyDirectory, PluginAssemblyName);
            // Deny write sharing while reading. A copy in progress is retried after debounce.
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (file.Length == 0 || file.Length > int.MaxValue) throw new InvalidDataException("Payload size is invalid.");
                bytes = new byte[(int)file.Length];
                int read = 0;
                while (read < bytes.Length)
                {
                    int count = file.Read(bytes, read, bytes.Length - read);
                    if (count == 0) throw new EndOfStreamException("Payload copy is incomplete.");
                    read += count;
                }
            }
            string hash;
            using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(bytes));
            if (!force && payload != null && payload.Hash == hash) return;
            if (!force && hash == rejectedHash) throw new InvalidDataException(rejectedError);

            // Validate and construct the replacement before stopping the working plugin.
            Payload replacement;
            try
            {
                Assembly assembly = Assembly.Load(bytes);
                if (assembly.GetName().Name != PluginAssemblyNamespace)
                    throw new InvalidDataException("Replacement is not the OracleOfDereth assembly.");
                replacement = new Payload(assembly, hash);
            }
            catch (Exception ex)
            {
                rejectedHash = hash;
                rejectedError = ErrorText(ex);
                throw;
            }
            var previous = payload;
            int[] titles = CaptureTitles(previous);
            payload = null;
            IsPluginLoaded = false;
            try
            {
                if (previous != null) previous.Stop();
                replacement.Start();
                RestoreTitles(replacement, titles);
                payload = replacement;
                IsPluginLoaded = true;
                rejectedHash = null;
                rejectedError = null;
                Log((previous == null ? "Loaded" : "Reloaded") + " Oracle of Dereth v" + replacement.Version + ". Hot reload is active.");
            }
            catch (Exception ex)
            {
                rejectedHash = hash;
                rejectedError = ErrorText(ex);
                Cleanup(replacement.Stop);
                if (previous != null)
                {
                    try
                    {
                        previous.Start();
                        RestoreTitles(previous, titles);
                        payload = previous;
                        IsPluginLoaded = true;
                    }
                    catch (Exception rollbackError) { Log("Previous plugin could not restart: " + ErrorText(rollbackError)); }
                }
                throw;
            }
        }

        private int[] CaptureTitles(Payload previous)
        {
            // Handoff exists only during a live-instance reload, never through files or across
            // Shutdown/Startup. At character select, do not resurrect the previous character.
            if (previous == null || subscribedCore.CharacterFilter.LoginStatus < 1) return null;
            try
            {
                var titles = previous.Assembly.GetType("OracleOfDereth.Title")?
                    .GetField("KnownTitleIds", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as IEnumerable;
                if (titles == null) return null;
                var values = new List<int>();
                foreach (object value in titles) if (value is int id) values.Add(id);
                return values.ToArray();
            }
            catch (Exception ex) { Log("Could not retain title state during reload: " + ErrorText(ex)); return null; }
        }

        private void RestoreTitles(Payload replacement, int[] titles)
        {
            if (titles == null) return;
            try
            {
                var target = replacement.Assembly.GetType("OracleOfDereth.Title")?
                    .GetField("KnownTitleIds", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as IList;
                if (target != null) foreach (int id in titles) if (!target.Contains(id)) target.Add(id);
            }
            catch (Exception ex) { Log("Could not restore title state after reload: " + ErrorText(ex)); }
        }

        private void Cleanup(Action action)
        {
            try { action(); }
            catch (Exception ex) { Log("Cleanup: " + ErrorText(ex)); }
        }

        private static string ErrorText(Exception ex)
        {
            while (ex is TargetInvocationException && ex.InnerException != null) ex = ex.InnerException;
            return ex?.Message ?? "Unknown error";
        }

        private void Log(string message)
        {
            // A read-only installation directory must not turn logging into a lifecycle failure.
            try { File.AppendAllText(System.IO.Path.Combine(AssemblyDirectory, "loader.log"), DateTime.UtcNow.ToString("O") + " " + message + Environment.NewLine); }
            catch { }
            try { (subscribedCore ?? CoreManager.Current)?.Actions.AddChatText("[Oracle] " + message, 1); }
            catch { }
        }

        private sealed class Payload
        {
            internal readonly Assembly Assembly;
            internal readonly string Hash;
            internal readonly object Instance;
            private readonly MethodInfo startup;
            private readonly MethodInfo shutdown;
            internal Version Version => Assembly.GetName().Version;

            internal Payload(Assembly assembly, string hash)
            {
                Assembly = assembly;
                Hash = hash;
                Type type = assembly.GetType("OracleOfDereth.PluginCore", throwOnError: true);
                startup = type.GetMethod("Startup", BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                shutdown = type.GetMethod("Shutdown", BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                if (startup == null || shutdown == null || startup.ReturnType != typeof(void) || shutdown.ReturnType != typeof(void))
                    throw new MissingMethodException("Payload Startup/Shutdown contract is missing.");
                type.GetProperty("AssemblyDirectory", BindingFlags.Public | BindingFlags.Static)?.SetValue(null, AssemblyDirectory);
                Instance = Activator.CreateInstance(type);
            }

            internal void Start() => startup.Invoke(Instance, null);
            internal void Stop() => shutdown.Invoke(Instance, null);
        }
    }
}
