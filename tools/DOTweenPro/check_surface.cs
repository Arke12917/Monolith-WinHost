// Compares the public surface of two assemblies: every type, field and method (name, static-ness, visibility, types)
// that exists in the reference (the Il2CppDumper stub the installer used to ship) must exist in the candidate.
// Extra members in the candidate are listed separately (harmless). Exit code 1 when anything is missing or changed.
// Build: csc /r:Mono.Cecil.dll check_surface.cs   Run: check_surface.exe <reference.dll> <candidate.dll> <managedDir>
using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;

static class CheckSurface
{
    // Visible to other assemblies (public or protected) = what bindings and serialization can see.
    static bool Visible(FieldDefinition f) { return f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly; }
    static bool Visible(MethodDefinition m) { return m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly; }

    static string Sig(MethodDefinition m)
    {
        return (m.IsStatic ? "static " : "") + (m.IsAbstract ? "abstract " : "") + m.ReturnType.Name + " " + m.Name + "(" +
            string.Join(", ", m.Parameters.Select(p => p.ParameterType.Name)) + ")";
    }

    static Dictionary<string, TypeDefinition> Types(ModuleDefinition m)
    {
        return m.GetTypes().Where(t => t.IsPublic || t.IsNestedPublic || t.IsNestedFamily).ToDictionary(t => t.FullName);
    }

    static int Main(string[] a)
    {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(a[2]);
        var rp = new ReaderParameters { AssemblyResolver = resolver };
        var reference = ModuleDefinition.ReadModule(a[0], rp);
        var candidate = ModuleDefinition.ReadModule(a[1], rp);
        var refTypes = Types(reference);
        var candTypes = Types(candidate);
        int problems = 0;

        foreach (var kv in refTypes)
        {
            TypeDefinition ct;
            if (!candTypes.TryGetValue(kv.Key, out ct)) { Console.WriteLine("MISSING TYPE " + kv.Key); problems++; continue; }
            var rt = kv.Value;
            string rb = rt.BaseType == null ? "" : rt.BaseType.Name, cb = ct.BaseType == null ? "" : ct.BaseType.Name;
            if (rb != cb) { Console.WriteLine("BASE CHANGED " + kv.Key + ": " + rb + " -> " + cb); problems++; }
            if (rt.IsEnum != ct.IsEnum) { Console.WriteLine("ENUM-NESS CHANGED " + kv.Key); problems++; }

            // Fields: public ones are serialized by name, enum members must keep their values.
            foreach (var f in rt.Fields.Where(x => Visible(x) || rt.IsEnum))
            {
                var cf = ct.Fields.FirstOrDefault(x => x.Name == f.Name);
                if (cf == null) { Console.WriteLine("MISSING FIELD " + kv.Key + "::" + f.Name); problems++; continue; }
                if (cf.FieldType.FullName != f.FieldType.FullName && !(rt.IsEnum && f.Name == "value__"))
                { Console.WriteLine("FIELD TYPE " + kv.Key + "::" + f.Name + " " + f.FieldType.Name + " -> " + cf.FieldType.Name); problems++; }
                if (f.IsStatic != cf.IsStatic) { Console.WriteLine("FIELD STATIC " + kv.Key + "::" + f.Name); problems++; }
                if (f.HasConstant && (!cf.HasConstant || !f.Constant.Equals(cf.Constant)))
                { Console.WriteLine("ENUM VALUE " + kv.Key + "::" + f.Name + " " + f.Constant + " -> " + (cf.HasConstant ? cf.Constant : "none")); problems++; }
            }
            // Field order matters for nothing in Unity serialization (by name) but report a change so it is deliberate.
            var rOrder = rt.Fields.Where(Visible).Select(x => x.Name).ToList();
            var cOrder = ct.Fields.Where(Visible).Select(x => x.Name).Where(rOrder.Contains).ToList();
            if (!rOrder.SequenceEqual(cOrder)) Console.WriteLine("note: field order differs in " + kv.Key);

            foreach (var m in rt.Methods.Where(Visible))
            {
                string sig = Sig(m);
                var cm = ct.Methods.FirstOrDefault(x => Sig(x) == sig && Visible(x));
                if (cm == null) { Console.WriteLine("MISSING METHOD " + kv.Key + "::" + sig); problems++; }
            }
            foreach (var f in ct.Fields.Where(x => Visible(x) && !rt.Fields.Any(y => y.Name == x.Name)))
                Console.WriteLine("extra field " + kv.Key + "::" + f.Name);
            foreach (var m in ct.Methods.Where(x => Visible(x) && !rt.Methods.Any(y => Sig(y) == Sig(x))))
                Console.WriteLine("extra method " + kv.Key + "::" + Sig(m));
        }
        foreach (var k in candTypes.Keys.Where(k => !refTypes.ContainsKey(k) && !k.Contains("<")))
            Console.WriteLine("extra type " + k);
        Console.WriteLine(problems == 0 ? "SURFACE OK" : problems + " PROBLEM(S)");
        return problems == 0 ? 0 : 1;
    }
}
