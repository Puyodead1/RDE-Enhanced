using System;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;

static class ManagedProbe
{
    public static IntPtr Model(int hash) => IntPtr.Zero;
    public static int Handle(IntPtr ptr) => 0;
    static int failures;
    static void Check(bool value, string test)
    {
        Console.WriteLine((value ? "PASS " : "FAIL ") + test);
        if (!value) failures++;
    }

    static int Main(string[] args)
    {
        Assembly api = Assembly.LoadFrom(Path.GetFullPath(args[0]));
        Assembly ssr = Assembly.LoadFrom(Path.GetFullPath("SixStarResponse.dll"));
        Check(api.GetName().Name == "ScriptHookVDotNet3", "actual SHVDNE API v3 reference");
        var ssrRefs = ssr.GetReferencedAssemblies();
        Check(ssrRefs.Any(r => r.FullName == api.GetName().FullName), "SHVDNE reference identity");
        Check(ssrRefs.Any(r => r.FullName == AssemblyName.GetAssemblyName(args[1]).FullName), "EasyHook reference identity");
        var checkType = ssr.GetType("SixStar.StartupChecks", true);
        var validate = checkType.GetMethod("Validate", BindingFlags.Static | BindingFlags.NonPublic);
        var handle = typeof(ManagedProbe).GetMethod("Handle");
        var model = typeof(ManagedProbe).GetMethod("Model");
        object Fixture(string name, object value)
        {
            var type = ssr.GetType("SixStar.Memory+" + name, true);
            var instance = Activator.CreateInstance(type);
            foreach (var field in type.GetFields())
                field.SetValue(instance, value ?? field.FieldType.GetMethod("Invoke").CreateZeroDelegate(field.FieldType));
            return instance;
        }
        var offsets = Fixture("PatternOffsets", 1);
        var pointers = Fixture("InstancePointers", new IntPtr(1));
        var functions = Fixture("PatternFunctions", null);
        var errors = new List<string>();
        bool Verify(MethodInfo h, MethodInfo m)
        {
            errors.Clear();
            return (bool)validate.Invoke(null, new object[] {offsets, functions, pointers, h, m, (Action<string>)errors.Add});
        }
        Check(Verify(handle, model) && errors.Count == 0, "complete fixture accepted");
        Check(!Verify(null, model) && errors.SequenceEqual(new[]{"GetEntityHandleFromAddress"}), "missing handle service rejected");
        Check(!Verify(handle, null) && errors.SequenceEqual(new[]{"FindCModelInfo"}), "missing model service rejected");
        foreach (var obj in new[]{offsets,functions,pointers}) {
            var f = obj.GetType().GetFields()[0];
            var saved = f.GetValue(obj);
            f.SetValue(obj, null);
            Check(!Verify(handle, model) && errors.SequenceEqual(new[]{f.Name}), "reject missing " + f.Name);
            f.SetValue(obj, saved);
        }
        Check(Verify(handle, model), "complete fixture accepted after negative cases");
        void Layout(Type t, int size, params (string, int)[] offsets)
        {
            var n = Marshal.SizeOf(t);
            Check(n == size, t.Name + " size " + n + " expected " + size);
            foreach (var (field, expected) in offsets) {
                int actual = Marshal.OffsetOf(t, field).ToInt32();
                Check(actual == expected, t.Name + "." + field + " offset " + actual + " expected " + expected);
            }
        }
        Type Shared(string t) => ssr.GetType("SixStar.Objects.Unsafe."+t, true);
        Layout(api.GetType("GTA.Math.Vector3", true), 16);
        Layout(Shared("DispatchEntity"),16,("Handle",0),("DispatchType",4),("VehicleHandle",8),("TagHash",12));
        Layout(Shared("SearchLightInfo"),88,("Enable",56),("CoronaZBias",84));
        Layout(Shared("AuxRoadblockData"),180,("IsSpikeStrip",0),("PedCount",1),("VehicleCount",2),("PropCount",3),
            ("Peds",4),("Vehicles",20),("Objects",36),("Target",56),("DistanceToTarget",60),("CenterPosition",64),
            ("SpawnPoints",80),("VehicleSetHash",176));
        var road = Shared("AuxRoadblockData");
        Check(road.StructLayoutAttribute.Size == 180, "roadblock declared size");
        var counts = road.GetProperty("ValidCounts", BindingFlags.Instance | BindingFlags.NonPublic);
        bool Accepts(int peds, int vehicles, int props) {
            object record = Activator.CreateInstance(road);
            road.GetField("PedCount").SetValue(record, (byte)peds);
            road.GetField("VehicleCount").SetValue(record, (byte)vehicles);
            road.GetField("PropCount").SetValue(record, (byte)props);
            return (bool)counts.GetValue(record);
        }
        Check(Accepts(0, 0, 0) && Accepts(4, 4, 5), "roadblock count boundaries");
        Check(Enumerable.Range(0, 256).All(n =>
            Accepts(n, 4, 5) == (n <= 4) && Accepts(4, n, 5) == (n <= 4) &&
            Accepts(4, 4, n) == (n <= 5)), "roadblock count byte domains");

        void CheckBoolExports(string type, params string[] names) {
            var owner = ssr.GetType(type, true);
            foreach (string methodName in names) {
                var imports = owner.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(m => m.Name == methodName &&
                        m.GetCustomAttribute<DllImportAttribute>()?.Value == "RDE_Auxiliary.asi").ToArray();
                if (imports.Length != 1) {
                    Check(false, methodName + " expected one RDE import, found " + imports.Length);
                    continue;
                }
                var method = imports[0];
                Check(method.ReturnType == typeof(bool) &&
                      method.ReturnParameter.GetCustomAttribute<MarshalAsAttribute>()?.Value == UnmanagedType.I1,
                      methodName + " C++ bool return");
                foreach (var param in method.GetParameters().Where(p => p.ParameterType == typeof(bool)))
                    Check(param.GetCustomAttribute<MarshalAsAttribute>()?.Value == UnmanagedType.I1,
                          methodName + " C++ bool parameter " + param.Name);
            }
        }
        CheckBoolExports("SixStar.Memory", "ApplySearchlightInfoToModel", "ReplaceSearchlightInfo",
            "SetDispatchTypeSuppressed", "IsDispatchTypeSuppressed", "IsDispatchTypeEnabled",
            "SetBlipControlEnabled", "IsBlipControlEnabled", "SuppressBlipsForHash", "UnsuppressBlipsForHash",
            "ClearBlipSuppressionList", "GetNextDispatchEntity", "CreatePedGroup");
        CheckBoolExports("SixStar.BlipManager", "SuppressBlipsForPointer", "ClearBlipPointerSuppressionList");
        using var file = File.OpenRead(args[2]);
        using var pe = new PEReader(file);
        var md = pe.GetMetadataReader();
        string name = md.GetString(md.GetAssemblyDefinition().Name);
        Check(name == "ScriptHookVDotNet", "SHVDNE core assembly name " + name);
        var native = md.TypeDefinitions.Select(t=>md.GetTypeDefinition(t)).Single(t =>
            md.GetString(t.Namespace)=="SHVDN" && md.GetString(t.Name)=="NativeMemory");
        foreach (var entry in new[]{("GetEntityHandleFromAddress","00010818",true),("FindCModelInfo","00011808",false)}) {
            var methods = native.GetMethods().Select(m=>md.GetMethodDefinition(m)).Where(m=>md.GetString(m.Name)==entry.Item1).ToArray();
            Check(methods.Any(m=>m.Attributes.HasFlag(MethodAttributes.Static)
                && ((m.Attributes & MethodAttributes.MemberAccessMask) == MethodAttributes.Public) == entry.Item3
                && Convert.ToHexString(md.GetBlobBytes(m.Signature)) == entry.Item2),
                entry.Item1 + " metadata " + String.Join(",", methods.Select(m=>Convert.ToHexString(md.GetBlobBytes(m.Signature)))));
        }
        return failures == 0 ? 0 : 1;
    }

    static Delegate CreateZeroDelegate(this MethodInfo invoke, Type t)
    {
        var args = invoke.GetParameters().Select(p=>System.Linq.Expressions.Expression.Parameter(p.ParameterType)).ToArray();
        return System.Linq.Expressions.Expression.Lambda(t, System.Linq.Expressions.Expression.Default(invoke.ReturnType),args).Compile();
    }
}
