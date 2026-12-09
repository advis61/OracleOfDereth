using System;
using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using Microsoft.CSharp;
using OracleOfDereth;

internal static class Program
{
    private static readonly BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly string DirectoryPath = LoaderCore.AssemblyDirectory;
    private static readonly string PayloadPath = Path.Combine(DirectoryPath, LoaderCore.PluginAssemblyName);
    private static readonly string EventsPath = Path.Combine(DirectoryPath, "fixture.events");
    private static int checks;

    private static int Main()
    {
        var loader = new TestLoader();
        try
        {
            File.Delete(PayloadPath);
            File.Delete(EventsPath);
            var core = new Decal.Adapter.CoreManager();
            Decal.Adapter.CoreManager.Current = core;
            loader.Begin();
            Assert(!LoaderCore.IsPluginLoaded, "Missing initial payload was reported as loaded.");
            Assert(core.FrameSubscribers == 1 && core.CommandSubscribers == 1, "Bootstrap did not subscribe once.");

            ReplaceWith(Fixture("one", 1));
            QueueOnWorker(loader);
            Assert(!LoaderCore.IsPluginLoaded && Lines().Length == 0, "Watcher ran payload startup on a worker thread.");
            Due(loader);
            core.Frame();
            Assert(LoaderCore.IsPluginLoaded && Lines()[0] == "start-one", "Initial failure did not recover from a new file.");

            Titles(loader).Add(17);
            Titles(loader).Add(29);
            int before = Lines().Length;
            Queue(loader);
            core.Frame();
            Assert(Lines().Length == before, "Duplicate DLL notification restarted unchanged bytes.");

            File.WriteAllBytes(PayloadPath, new byte[] { 1, 2, 3 });
            Queue(loader);
            core.Frame();
            Assert(LoaderCore.IsPluginLoaded && Lines().Length == before, "Invalid replacement stopped the working plugin.");
            Assert(Field<bool>(loader, "reloadPending"), "Invalid replacement was not scheduled for retry.");

            ReplaceWith(Fixture("two", 2));
            Queue(loader);
            core.Frame();
            Assert(Lines()[before] == "stop-one" && Lines()[before + 1] == "start-two", "Valid replacement lifecycle order is wrong.");
            Assert(Titles(loader).Contains(17) && Titles(loader).Contains(29), "Earned titles were lost during live reload.");

            ReplaceWith(Fixture("three", 3));
            before = Lines().Length;
            using (var file = new FileStream(PayloadPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Queue(loader);
                core.Frame();
                Assert(LoaderCore.IsPluginLoaded && Lines().Length == before, "Locked replacement stopped the current plugin.");
            }
            Due(loader);
            core.Frame();
            Assert(Lines()[before + 1] == "start-three", "Read failure did not retry after the file was unlocked.");

            // Use an actual atomic replacement and the real FileSystemWatcher, not a simulated event.
            string incoming = Path.Combine(DirectoryPath, "incoming.tmp");
            File.Copy(Fixture("four", 4), incoming, true);
            File.Replace(incoming, PayloadPath, null);
            WaitForWatcher(loader);
            before = Lines().Length;
            Assert(before > 0 && Lines()[before - 1] == "start-three", "Watcher performed native lifecycle work before a frame.");
            Due(loader);
            core.Frame();
            Assert(Lines()[Lines().Length - 1] == "start-four", "Atomic replacement was not detected.");

            Thread.Sleep(150);
            Queue(loader);
            core.Frame();
            Thread.Sleep(150);
            File.WriteAllBytes(Path.Combine(DirectoryPath, "unrelated.dll"), new byte[] { 9 });
            Thread.Sleep(150);
            Assert(!Field<bool>(loader, "reloadPending"), "An unrelated DLL triggered reload.");

            ReplaceWith(Fixture("broken", 5, failStartup: true));
            Queue(loader);
            core.Frame();
            Assert(LoaderCore.IsPluginLoaded && Lines()[Lines().Length - 1] == "start-four", "Failed startup did not restore the previous payload.");
            before = Lines().Length;
            Due(loader);
            core.Frame();
            Assert(Lines().Length == before, "Rejected startup bytes repeatedly tore down the restored payload.");

            ReplaceWith(Fixture("five", 6));
            var command = core.Command("/ood reload");
            core.Frame();
            Assert(command.Eat && Lines()[Lines().Length - 1] == "start-five", "Manual reload was not handled.");
            command = core.Command("/ood reload status");
            Assert(command.Eat && core.Actions.Messages[core.Actions.Messages.Count - 1].Contains("v2.5.6.0"), "Status did not report the running payload.");
            command = core.Command("/ood");
            Assert(!command.Eat, "Bootstrap intercepted the payload's existing version command.");

            // Character-select reloads and a new Decal lifecycle must not inherit previous titles.
            core.CharacterFilter.LoginStatus = 0;
            ReplaceWith(Fixture("six", 7));
            Queue(loader);
            core.Frame();
            Assert(Titles(loader).Count == 0, "Character-select reload retained another character's title cache.");
            Titles(loader).Add(123);
            loader.End();
            Assert(!LoaderCore.IsPluginLoaded && core.FrameSubscribers == 0 && core.CommandSubscribers == 0,
                "Shutdown retained the payload or callbacks.");
            Assert(Field<object>(loader, "pluginWatcher") == null, "Shutdown retained the watcher.");
            before = Lines().Length;
            QueueOnWorker(loader);
            core.Frame();
            Assert(Lines().Length == before && !Field<bool>(loader, "reloadPending"), "Late watcher callback resurrected a shutdown session.");
            loader.End();
            core.CharacterFilter.LoginStatus = 1;
            loader.Begin();
            Assert(Titles(loader).Count == 0, "Title cache crossed a Decal logout/login boundary.");
            Assert(core.Actions.OffThreadCalls == 0 && core.OffThreadSubscriptions == 0, "A watcher callback touched Decal APIs.");
            Console.WriteLine("PASS: " + checks + " loader checks (stub Decal lifecycle; not live-client acceptance).");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { loader.End(); }
    }

    private static void Assert(bool condition, string message)
    {
        checks++;
        if (!condition) throw new InvalidOperationException(message);
    }
    private static string[] Lines() => File.Exists(EventsPath) ? File.ReadAllLines(EventsPath) : new string[0];
    private static T Field<T>(object target, string name) => (T)typeof(LoaderCore).GetField(name, Hidden).GetValue(target);
    private static void Due(object target) => typeof(LoaderCore).GetField("nextAttempt", Hidden).SetValue(target, DateTime.MinValue);
    private static void Queue(object target) => typeof(LoaderCore).GetMethod("QueueReload", Hidden).Invoke(target, new object[] { true, false });
    private static void QueueOnWorker(object target)
    {
        Exception error = null;
        var thread = new Thread(() => { try { Queue(target); } catch (Exception ex) { error = ex; } });
        thread.Start(); thread.Join();
        if (error != null) throw error;
    }
    private static IList Titles(object target)
    {
        object payload = Field<object>(target, "payload");
        var assembly = (Assembly)payload.GetType().GetField("Assembly", Hidden | BindingFlags.Public).GetValue(payload);
        return (IList)assembly.GetType("OracleOfDereth.Title", true).GetField("KnownTitleIds").GetValue(null);
    }
    private static void ReplaceWith(string fixture) => File.Copy(fixture, PayloadPath, true);
    private static void WaitForWatcher(object target)
    {
        for (int i = 0; i < 100 && !Field<bool>(target, "reloadPending"); i++) Thread.Sleep(20);
        Assert(Field<bool>(target, "reloadPending"), "FileSystemWatcher did not see atomic replacement.");
    }

    private static string Fixture(string label, int version, bool failStartup = false)
    {
        string folder = Path.Combine(DirectoryPath, "fixtures", label);
        Directory.CreateDirectory(folder);
        string output = Path.Combine(folder, "OracleOfDereth.dll");
        string source = @"using System; using System.IO; using System.Collections.Generic; using System.Reflection;
[assembly: AssemblyVersion(""2.5.VERSION.0"")]
namespace OracleOfDereth {
 public static class Title { public static List<int> KnownTitleIds = new List<int>(); }
 public class PluginCore {
  public static string AssemblyDirectory {get;set;}
  private void Note(string text) { File.AppendAllText(Path.Combine(AssemblyDirectory,""fixture.events""),text+Environment.NewLine); }
  private void Startup() { Title.KnownTitleIds.Clear(); Note(""start-LABEL""); FAIL }
  private void Shutdown() { Note(""stop-LABEL""); }
 }
}".Replace("VERSION", version.ToString()).Replace("LABEL", label)
    .Replace("FAIL", failStartup ? "throw new InvalidOperationException(\"fixture startup failure\");" : "");
        using (var provider = new CSharpCodeProvider())
        {
            var settings = new CompilerParameters(new[] { "System.dll" }, output) { GenerateExecutable = false, IncludeDebugInformation = false };
            CompilerResults results = provider.CompileAssemblyFromSource(settings, source);
            if (results.Errors.HasErrors)
            {
                var errors = new List<string>();
                foreach (CompilerError error in results.Errors) errors.Add(error.ToString());
                throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
            }
        }
        return output;
    }

    private sealed class TestLoader : LoaderCore
    {
        internal void Begin() => Startup();
        internal void End() => Shutdown();
    }
}

// Deliberately small Decal stubs let the actual LoaderCore run through watcher and lifecycle
// transitions without a game process. These checks do not claim live client compatibility.
namespace Decal.Adapter
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class FriendlyNameAttribute : Attribute { public FriendlyNameAttribute(string name) { } }
    public class PluginBase
    {
        public string Path { get; set; }
        protected virtual void Startup() { }
        protected virtual void Shutdown() { }
    }
    public sealed class ChatParserInterceptEventArgs : EventArgs { public string Text; public bool Eat; }
    public sealed class CharacterFilter { public int LoginStatus = 1; }
    public sealed class Actions
    {
        public readonly List<string> Messages = new List<string>();
        public int OffThreadCalls;
        private readonly int owner = Thread.CurrentThread.ManagedThreadId;
        public void AddChatText(string text, int color)
        {
            if (Thread.CurrentThread.ManagedThreadId != owner) OffThreadCalls++;
            Messages.Add(text);
        }
    }
    public sealed class CoreManager
    {
        public static CoreManager Current;
        public readonly CharacterFilter CharacterFilter = new CharacterFilter();
        public readonly Actions Actions = new Actions();
        private EventHandler frame;
        private EventHandler<ChatParserInterceptEventArgs> command;
        private readonly int owner = Thread.CurrentThread.ManagedThreadId;
        public int OffThreadSubscriptions;
        public int FrameSubscribers => frame?.GetInvocationList().Length ?? 0;
        public int CommandSubscribers => command?.GetInvocationList().Length ?? 0;
        public event EventHandler RenderFrame
        {
            add { CheckThread(); frame += value; }
            remove { CheckThread(); frame -= value; }
        }
        public event EventHandler<ChatParserInterceptEventArgs> CommandLineText
        {
            add { CheckThread(); command += value; }
            remove { CheckThread(); command -= value; }
        }
        private void CheckThread() { if (Thread.CurrentThread.ManagedThreadId != owner) OffThreadSubscriptions++; }
        public void Frame() => frame?.Invoke(this, EventArgs.Empty);
        public ChatParserInterceptEventArgs Command(string text)
        {
            var args = new ChatParserInterceptEventArgs { Text = text };
            command?.Invoke(this, args);
            return args;
        }
    }
}
