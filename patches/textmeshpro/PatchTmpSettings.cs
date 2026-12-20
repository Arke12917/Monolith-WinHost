// Patches Unity.TextMeshPro.dll (runtime/BBWinHost_Data/Managed/Unity.TextMeshPro.dll) with Mono.Cecil: no source rebuild.
// Usage: PatchTmpSettings <original dll> <patched dll> <folder with the game's Managed assemblies>.
// The original has md5 8a96f6970d9bb4694b6bc93916937efb and the result 9062065d9eab84c3a8091eaa0514d237 (Cecil's output can differ in
// bytes between Cecil versions; the method's IL is what matters, see patches/README.md).
// The fix: TMP_Settings.GetCharacters(TextAsset) now returns an empty dictionary when the TextAsset is null.
// In this build the TMP Settings asset has null links, among them both line-breaking text assets.
// Without the fix LoadLinebreakingRules threw inside GetCharacters(null) and left a rules table whose dictionaries were null,
// so every text with CJK or full-width characters failed in GenerateTextMesh and stayed blank, and UpdateSDFScale threw every frame.
// The inserted code is: if (asset == null) return new Dictionary<int, char>();
using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

static class PatchTmpSettings
{
    // Reads args[0], inserts the null check at the start of TMP_Settings.GetCharacters and writes args[1]; args[2] is searched for referenced assemblies.
    // Returns 0 when the file was patched or already was, and does nothing the second time.
    static int Main(string[] args)
    {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(args[2]);
        var module = ModuleDefinition.ReadModule(args[0], new ReaderParameters { AssemblyResolver = resolver });
        var settings = module.GetType("TMPro.TMP_Settings");
        var method = settings.Methods.First(m => m.Name == "GetCharacters");
        var first = method.Body.Instructions[0];
        if (first.OpCode == OpCodes.Ldarg_0 && method.Body.Instructions[1].OpCode == OpCodes.Ldnull)
        {
            Console.WriteLine("already patched");
            return 0;
        }
        // The dictionary type the line-breaking table uses, and its constructor, for the empty dictionary that is returned.
        var table = settings.NestedTypes.First(t => t.Name == "LineBreakingTable");
        var dictType = table.Fields.First(f => f.Name == "leadingCharacters").FieldType;
        var dictCtor = new MethodReference(".ctor", module.TypeSystem.Void, dictType) { HasThis = true };
        // UnityEngine.Object's op_Equality, taken from a call that get_instance already makes, so a destroyed TextAsset also counts as null.
        var getInstance = settings.Methods.First(m => m.Name == "get_instance");
        var opEquality = getInstance.Body.Instructions
            .First(i => i.OpCode == OpCodes.Call && ((MethodReference)i.Operand).Name == "op_Equality").Operand as MethodReference;
        var il = method.Body.GetILProcessor();
        var prefix = new[]
        {
            il.Create(OpCodes.Ldarg_0),
            il.Create(OpCodes.Ldnull),
            il.Create(OpCodes.Call, opEquality),
            il.Create(OpCodes.Brfalse, first),
            il.Create(OpCodes.Newobj, dictCtor),
            il.Create(OpCodes.Ret),
        };
        foreach (var instruction in prefix) il.InsertBefore(first, instruction);
        module.Write(args[1]);
        Console.WriteLine("patched -> " + args[1]);
        return 0;
    }
}
