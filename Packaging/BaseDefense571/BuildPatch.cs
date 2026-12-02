using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;
using static Mono.Cecil.Cil.OpCodes;

class BuildPatch
{
    static ModuleDefinition game, extension;
    static TypeDefinition player, buildings;
    static MethodDefinition Method(TypeDefinition t, string name) => t.Methods.Single(m => m.Name == name);
    static FieldDefinition Field(TypeDefinition t, string name) => t.Fields.Single(f => f.Name == name);
    static MethodReference Extension(string name) =>
        game.ImportReference(Method(extension.GetType("EngineerDefense.BaseMode.Emplacements"), name));

    static void Prepend(MethodDefinition method, IEnumerable<Instruction> instructions)
    {
        var entry = method.Body.Instructions[0];
        var il = method.Body.GetILProcessor();
        foreach (var instruction in instructions) il.InsertBefore(entry, instruction);
    }

    // Leave the original method intact for every ID that belonged to the previous release.
    static void Dispatch(MethodDefinition method, OpCode loadId, string target, params OpCode[] args)
    {
        var original = method.Body.Instructions[0];
        var seq = new List<Instruction> {
            Instruction.Create(loadId), Instruction.Create(Ldc_I4, 58), Instruction.Create(Blt, original),
            Instruction.Create(loadId), Instruction.Create(Ldc_I4, 59), Instruction.Create(Bgt, original)
        };
        seq.AddRange(args.Select(op => Instruction.Create(op)));
        seq.Add(Instruction.Create(Call, Extension(target)));
        seq.Add(Instruction.Create(Ret));
        Prepend(method, seq);
    }

    static void Price(MethodDefinition method, int phalanx, int gun)
    {
        var original = method.Body.Instructions[0];
        var next = Instruction.Create(Ldarg_0);
        Prepend(method, new[] {
            Instruction.Create(Ldarg_0), Instruction.Create(Ldc_I4, 58), Instruction.Create(Bne_Un, next),
            Instruction.Create(Ldc_I4, phalanx), Instruction.Create(Ret), next,
            Instruction.Create(Ldc_I4, 59), Instruction.Create(Bne_Un, original),
            Instruction.Create(Ldc_I4, gun), Instruction.Create(Ret)
        });
    }

    static void Register()
    {
        var init = Method(player, ".cctor");
        var end = init.Body.Instructions.Last();
        var il = init.Body.GetILProcessor();
        foreach (string field in new[] {"BuildNames","BuildNamesEN","BuildCosts","BuildDescriptions","BuildDescriptionsEN"})
            il.InsertBefore(end, Instruction.Create(Ldsflda, Field(player, field)));
        il.InsertBefore(end, Instruction.Create(Ldsfld, Field(player,"BuildCategoryItems")));
        il.InsertBefore(end, Instruction.Create(Call, Extension("Register")));
    }

    static void FixOil()
    {
        var oilFor = Method(player, "OilFor");
        var oilByType = Method(player, "BOil");
        Price(Method(player, "BCost"), 900, 640);
        Price(oilByType, 120, 200);
        // Keep custom per-placement costs for the original builds (e.g. zip-line anchors).
        var oil = new MethodDefinition("PlacementOil571", MethodAttributes.Private | MethodAttributes.Static, game.TypeSystem.Int32);
        oil.Parameters.Add(new ParameterDefinition(game.TypeSystem.Int32)); // type
        oil.Parameters.Add(new ParameterDefinition(game.TypeSystem.Int32)); // actual metal cost
        player.Methods.Add(oil);
        var il = oil.Body.GetILProcessor();
        il.Emit(Ldarg_1); il.Emit(Call, oilFor); il.Emit(Ret);
        Price(oil, 120, 200);
        var place = player.Methods.Single(m => m.Name == "PlaceOne" && m.Parameters.Count == 5);
        var calc = place.Body.Instructions.Single(i => i.Operand == oilFor);
        // Retain the old branch target when introducing the extra argument.
        calc.Previous.OpCode = Ldarg_1; calc.Previous.Operand = null;
        place.Body.GetILProcessor().InsertBefore(calc, Instruction.Create(Ldarg_S, place.Parameters[3]));
        calc.Operand = oil;
        foreach (string name in new[] {"SellBuild","DeleteByClass"})
        {
            var method = Method(player, name);
            calc = method.Body.Instructions.Single(i => i.Operand == oilFor);
            var cost = calc.Previous;
            if ((cost.Operand as FieldReference)?.Name != "BuildCost") throw new InvalidDataException(name);
            var loadBuilding = cost.Previous;
            var il2 = method.Body.GetILProcessor();
            il2.InsertBefore(cost, Instruction.Create(Ldfld, Field(buildings,"Type")));
            var variable = loadBuilding.Operand as VariableDefinition;
            il2.InsertBefore(cost, variable == null ? Instruction.Create(loadBuilding.OpCode) : Instruction.Create(loadBuilding.OpCode, variable));
            calc.Operand = oil;
        }
    }

    static IEnumerable<TypeDefinition> Types(IEnumerable<TypeDefinition> roots)
    {
        foreach (var t in roots) { yield return t; foreach (var nested in Types(t.NestedTypes)) yield return nested; }
    }

    static void Main(string[] args)
    {
        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(args[0]));
        resolver.AddSearchDirectory(Path.GetDirectoryName(args[1]));
        var options = new ReaderParameters { AssemblyResolver = resolver };
        using (game = ModuleDefinition.ReadModule(args[0], options))
        using (extension = ModuleDefinition.ReadModule(args[1], options))
        {
            player = game.GetType("PlayerController"); buildings = game.GetType("Buildable");
            var version = Field(game.GetType("GameVersion"), "Current");
            if ((string)version.Constant != "5.7.1.1") throw new InvalidDataException("Expected 5.7.1.1");
            version.Constant = "5.7.1";
            foreach (var t in Types(game.Types))
                foreach (var m in t.Methods.Where(m => m.HasBody))
                    foreach (var i in m.Body.Instructions)
                        if (i.OpCode == Ldstr && ((string)i.Operand).Contains("5.7.1.1"))
                            i.Operand = ((string)i.Operand).Replace("5.7.1.1","5.7.1");
            Register();
            var catalogue = Method(player, "DrawSideBuildCatalogue");
            Prepend(catalogue, new[] {Instruction.Create(Ldarg_0), Instruction.Create(Ldfld, Field(player, "buildMenuScroll")),
                Instruction.Create(Call, Extension("ReadCataloguePress"))});
            var button = catalogue.Body.Instructions.Single(i =>
                i.Operand is MethodReference m && m.Name == "Button" && m.DeclaringType.Name == "EngineerUI");
            button.Operand = Extension("CatalogueButton");
            var lookups = Method(player, "BDesc").Body.Instructions.Where(i => i.OpCode == Ldelem_Ref).ToArray();
            if (lookups.Length != 2) throw new InvalidDataException("Expected RU and EN catalogue descriptions");
            foreach (var lookup in lookups)
            {
                lookup.OpCode = Call;
                lookup.Operand = Extension("Description");
            }
            FixOil();
            Dispatch(Method(buildings,"AddBehaviour"), Ldarg_1, "Create", Ldarg_0,Ldarg_1);
            Dispatch(Method(buildings,"AddColliders"), Ldarg_1, "Collider", Ldarg_0,Ldarg_1);
            Dispatch(Method(game.GetType("Models"),"BuildVisual"), Ldarg_0, "Model", Ldarg_0,Ldarg_1);
            game.Write(args[2]);
        }
    }
}
