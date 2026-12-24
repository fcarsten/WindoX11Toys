using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace WindoX11Toys
{
    /// <summary>
    /// For when the program comes in a package, as from the Microsoft Store. Windows then ignores
    /// the usual sign-in entry in the registry and has a "startup task" instead, which has to be in
    /// the manifest of the package under the name of the program. Goes through reflection, so that
    /// building needs nothing but the C# compiler of Windows.
    /// </summary>
    internal static class StorePackage
    {
        const int NoPackage = 15700;
        const int Enabled = 2, EnabledByPolicy = 4;       // of StartupTaskState

        static readonly bool exists = Look();
        public static bool Exists { get { return exists; } }

        static bool Look()
        {
            try
            {
                int length = 0;
                return Native.GetCurrentPackageFullName(ref length, null) != NoPackage;
            }
            catch (EntryPointNotFoundException) { return false; }      // before Windows 8
        }

        static Type WindowsType(string name)
        {
            return Type.GetType("Windows.ApplicationModel." + name + ", Windows.ApplicationModel, ContentType=WindowsRuntime", true);
        }

        /// <summary>Waits for something that Windows does in the background.</summary>
        public static object Await(object operation, Type result)
        {
            Type tools = Type.GetType("System.WindowsRuntimeSystemExtensions, System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", true);
            MethodInfo asTask = tools.GetMethods().First(m => m.Name == "AsTask" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == 1 &&
                m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1");
            var task = (Task)asTask.MakeGenericMethod(result).Invoke(null, new[] { operation });
            if (!task.Wait(5000)) throw new IOException("Windows does not answer.");
            return task.GetType().GetProperty("Result").GetValue(task, null);
        }

        // Whatever goes wrong here becomes an IOException, which the caller can report.
        static T Try<T>(Func<T> action)
        {
            try { return action(); }
            catch (IOException) { throw; }
            catch (Exception e)
            {
                while (e.InnerException != null && (e is TargetInvocationException || e is AggregateException)) e = e.InnerException;
                throw new IOException(e.Message, e);
            }
        }

        static object TaskOf(string name)
        {
            Type type = WindowsType("StartupTask");
            return Await(type.GetMethod("GetAsync").Invoke(null, new object[] { name }), type);
        }

        public static bool StartsAtSignIn(string name)
        {
            return Try(() =>
            {
                object task = TaskOf(name);
                int state = Convert.ToInt32(WindowsType("StartupTask").GetProperty("State").GetValue(task, null));
                return state == Enabled || state == EnabledByPolicy;
            });
        }

        public static void StartAtSignIn(string name, bool on)
        {
            int state = Try(() =>
            {
                Type type = WindowsType("StartupTask");
                object task = TaskOf(name);
                if (on) return Convert.ToInt32(Await(type.GetMethod("RequestEnableAsync").Invoke(task, null), WindowsType("StartupTaskState")));
                type.GetMethod("Disable").Invoke(task, null);
                return Enabled;
            });
            // Once the user has switched it off there, only the user can switch it on again.
            if (state != Enabled && state != EnabledByPolicy)
                throw new IOException("Windows keeps " + name + " from starting. Switch it on in Settings, under Apps, Startup.");
        }

        /// <summary>True if Windows has started this program because the user signed in.</summary>
        public static bool StartedAtSignIn()
        {
            if (!Exists) return false;
            try
            {
                object args = WindowsType("AppInstance").GetMethod("GetActivatedEventArgs").Invoke(null, null);
                if (args == null) return false;
                Type type = WindowsType("Activation.IActivatedEventArgs");
                return type.GetProperty("Kind").GetValue(args, null).ToString() == "StartupTask";
            }
            catch (Exception) { return false; }       // then it just does not wait
        }
    }
}
