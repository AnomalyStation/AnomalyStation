using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.CompilerServices;
using System.Threading;
using Godot;
using Anomaly.Client.Shared;

namespace Anomaly.Client.Render;

/// <summary>
/// The code of a round, compiled while the start screen is up and the game loads. .NET compiles a method when it is called for the first time, and what happens in a round for the first
/// time (a shuttle leaves, a wall falls) calls hundreds of new ones: 10 to 30 ms of one frame. One thread of low priority does it here, beside the preload; what is called before its turn
/// is compiled then, as before. Methods with loops are compiled for good at once (the project's <c>TieredCompilationQuickJitForLoops</c>). <c>ANOMALY_CODE_WARMUP=0</c> turns it off.
/// </summary>
public static class CodeWarmUp
{
    // Not the windows, which are most of the client's code and each opened by hand, nor the editor.
    private static readonly string[] LeftOut =
    {
        "Anomaly.Client.Shared.Tgui", "Anomaly.Client.Hud.Tgui", "Anomaly.Client.Shared.Guidebook", "Anomaly.Client.Shared.Editor", "Anomaly.Client.Editor", "Anomaly.Client.Texts",
        "Anomaly.Client.Speech",
    };

    private const BindingFlags Own = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    private static bool _started;

    /// <summary>Starts it once; later calls do nothing.</summary>
    public static void Start()
    {
        if (_started || System.Environment.GetEnvironmentVariable("ANOMALY_CODE_WARMUP") == "0")
            return;
        _started = true;
        Assembly[] parts = [typeof(Anomaly.Protocol.ReplicaWorld).Assembly, typeof(Anomaly.Core.Motion.MotionStep).Assembly, typeof(TileSpace).Assembly, typeof(CodeWarmUp).Assembly];
        new Thread(() => Run(parts)) { Name = "Code warm-up", IsBackground = true, Priority = ThreadPriority.Lowest }.Start();
    }

    private static void Run(Assembly[] parts)
    {
        var watch = Stopwatch.StartNew();
        int count = 0, generic = 0;
        foreach (Type type in parts.SelectMany(TypesOf))
            if (!type.ContainsGenericParameters && !type.IsInterface && !LeftOut.Any(part => type.Namespace?.StartsWith(part, StringComparison.Ordinal) == true))
                foreach (MethodBase method in type.GetMembers(Own).OfType<MethodBase>())
                    if (!method.ContainsGenericParameters && Prepare(method))
                        count++;
        var types = new HashSet<Type>();
        foreach (MethodBase method in parts.SelectMany(part => GenericsOf(part.ManifestModule)))
        {
            if (Prepare(method))
                generic++;
            if (method.DeclaringType is { IsGenericType: true } type && types.Add(type))
                foreach (MethodBase inner in type.GetMembers(Own).OfType<MethodBase>())
                    if (IsInner(type, inner) && Prepare(inner))
                        generic++;
        }
        GD.Print(string.Create(CultureInfo.InvariantCulture, $"[anomaly] code warm-up: {count} methods and {generic} generic ones in {watch.Elapsed.TotalSeconds:0.0} s"));
    }

    // What the public methods of a collection call: the search in it, its growth; and how a key made of several values is compared.
    private static bool IsInner(Type type, MethodBase method)
        => !method.ContainsGenericParameters && !method.Name.Contains('.') && (!method.IsPublic || type.IsValueType && method.Name is "Equals" or "GetHashCode");

    /// <summary>
    /// The generic methods that a part's code calls with values among the type arguments (a dictionary with places for keys): each such choice of types has machine code of its own. A part
    /// lists them in two tables of its metadata, the members it refers to and the generic methods with their arguments.
    /// </summary>
    private static IEnumerable<MethodBase> GenericsOf(Module part)
    {
        foreach (TableIndex table in (TableIndex[])[TableIndex.MemberRef, TableIndex.MethodSpec])
        {
            int rows = RowsOf(part.Assembly, table);
            for (int row = 1; row <= rows; row++)
            {
                MethodBase method;
                try
                {
                    method = part.ResolveMethod((int)table << 24 | row);
                }
                catch (Exception)
                {
                    continue; // (a field, or a method whose types only its caller knows)
                }
                if (ArgumentsOf(method).Any(type => type.IsValueType) && !method.ContainsGenericParameters)
                    yield return method;
            }
        }
    }

    private static unsafe int RowsOf(Assembly part, TableIndex table)
        => part.TryGetRawMetadata(out byte* metadata, out int length) ? new MetadataReader(metadata, length).GetTableRowCount(table) : 0;

    private static IEnumerable<Type> ArgumentsOf(MethodBase method)
        => (method.DeclaringType?.GenericTypeArguments ?? []).Concat(method.IsGenericMethod ? method.GetGenericArguments() : []);

    private static bool Prepare(MethodBase method)
    {
        if (method.IsAbstract || method.IsStatic && method.IsConstructor || (method.Attributes & MethodAttributes.PinvokeImpl) != 0)
            return false;
        try
        {
            RuntimeTypeHandle[] arguments = ArgumentsOf(method).Select(type => type.TypeHandle).ToArray();
            RuntimeHelpers.PrepareMethod(method.MethodHandle, arguments.Length > 0 ? arguments : null);
            return true;
        }
        catch (Exception)
        {
            return false; // (one that uses a library this machine lacks: it fails where it is called, if ever)
        }
    }

    private static IEnumerable<Type> TypesOf(Assembly part)
    {
        try
        {
            return part.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            return e.Types.Where(type => type != null);
        }
    }
}
