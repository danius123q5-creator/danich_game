using System;
using System.Linq;
using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Integrates the new C# entry points with the exact Mono payload distributed under tag 5.7.1.1.
// The original tagged Unity Assets tree predates the published player. Build.ps1 verifies its digest.
internal static class PatchPlayer
{
    static ModuleDefinition game, extension;
    static TypeDefinition Type(string name) { return game.Types.Single(t=>t.Name==name); }
    static MethodDefinition M(string t,string name) { return Type(t).Methods.Single(m=>m.Name==name); }
    static Instruction I(OpCode op) { return Instruction.Create(op); }
    static Instruction Call(string type,string method)
    {
        var m=extension.Types.Single(t=>t.Name==type).Methods.Single(f=>f.Name==method);
        return Instruction.Create(OpCodes.Call,game.ImportReference(m));
    }
    static Instruction At(MethodDefinition m,int offset) { return m.Body.Instructions.Single(i=>i.Offset==offset); }
    static void Before(MethodDefinition m,Instruction target,params Instruction[] code)
    {
        var il=m.Body.GetILProcessor();
        foreach(var i in code) il.InsertBefore(target,i);
    }
    static void ReplaceBody(MethodDefinition m,params Instruction[] code)
    {
        m.Body=new MethodBody(m);
        foreach(var i in code) m.Body.Instructions.Add(i);
        m.Body.Instructions.Add(I(OpCodes.Ret));
    }
    static void End(MethodDefinition m,params Instruction[] code)
    {
        // Keep branch targets on the old ret, including short-circuit exits.
        var ret=m.Body.Instructions.Last();
        if(ret.OpCode!=OpCodes.Ret) throw new Exception(m.FullName);
        ret.OpCode=OpCodes.Nop;
        foreach(var i in code) m.Body.Instructions.Add(i);
        m.Body.Instructions.Add(I(OpCodes.Ret));
    }
    static void Case(MethodDefinition m,OpCode id,params Instruction[] code)
    {
        var entry=m.Body.Instructions[0];
        Before(m,entry,I(id),Instruction.Create(OpCodes.Ldc_I4,58),Instruction.Create(OpCodes.Bne_Un,entry));
        Before(m,entry,code); Before(m,entry,I(OpCodes.Ret));
    }
    static void Visible(string name,int offset,int local)
    {
        var m=M("WorldCuller",name);
        var dot=At(m,offset);
        Before(m,dot,Instruction.Create(OpCodes.Ldloc,m.Body.Variables[local]));
        dot.Operand=Call("FieldGeometry","Visible").Operand;
    }
    static IEnumerable<TypeDefinition> Types(TypeDefinition t)
    {
        yield return t;
        foreach(var child in t.NestedTypes) foreach(var nested in Types(child)) yield return nested;
    }

    static void ExposeLoadingMethods()
    {
        M("GameBootstrap","BuildTree").IsPublic=true;
        M("DeathTrain","CenterOfTrackAt").IsPublic=true;
        M("DeathTrain","SpawnRocketeer").IsPublic=true;
        M("TrainRocketeer","get_Shots").IsPublic=true;
        Type("TrainRocketeer").Fields.Single(f=>f.Name=="nextShot").IsPublic=true;
        M("Buildable","RebuildVisual").IsPublic=true;
        M("WorldCuller","UpdateBody").IsPublic=true;
        Type("WorldCuller").Fields.Single(f=>f.Name=="lodMiddle").IsPublic=true;
        Type("Buildable").Fields.Single(f=>f.Name=="visualLevel").IsPublic=true;
        foreach(var f in Type("GameRoot").Fields.Where(f=>f.Name=="loadStage" || f.Name=="loadProgress")) f.IsPublic=true;
        var culler=Type("WorldCuller");
        var tick=M("WorldCuller","Tick");
        var entry=culler.NestedTypes.Single(t=>t.Name=="Entry");
        var prime=new MethodDefinition("PrimeBuilding",MethodAttributes.Public|MethodAttributes.HideBySig,game.TypeSystem.Void);
        prime.Parameters.Add(new ParameterDefinition("building",ParameterAttributes.None,Type("Buildable")));
        culler.Methods.Add(prime);
        var local=new VariableDefinition(entry);
        prime.Body.Variables.Add(local);
        var recache=I(OpCodes.Ldarg_0);
        var il=prime.Body.GetILProcessor();
        foreach(var i in new[]{I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,culler.Fields.Single(f=>f.Name=="map")),
            I(OpCodes.Ldarg_1),Instruction.Create(OpCodes.Ldloca,local),Instruction.Create(OpCodes.Callvirt,(MethodReference)At(tick,0x2f8).Operand),
            Instruction.Create(OpCodes.Brtrue,recache),Instruction.Create(OpCodes.Newobj,entry.Methods.Single(m=>m.IsConstructor)),
            I(OpCodes.Stloc_0),I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,culler.Fields.Single(f=>f.Name=="map")),
            I(OpCodes.Ldarg_1),I(OpCodes.Ldloc_0),Instruction.Create(OpCodes.Callvirt,(MethodReference)At(tick,0x310).Operand),
            recache,I(OpCodes.Ldarg_1),I(OpCodes.Ldloc_0),Instruction.Create(OpCodes.Call,M("WorldCuller","Recache")),I(OpCodes.Ret)}) il.Append(i);
    }

    static void InstallReflectionReadback()
    {
        var type=Type("EngineerReflections").NestedTypes.Single(t=>t.Name.StartsWith("<Capture>"));
        var move=type.Methods.Single(m=>m.Name=="MoveNext");
        var state=type.Fields.Single(f=>f.Name=="<>1__state");
        var current=type.Fields.Single(f=>f.Name=="<>2__current");
        FieldDefinition field(string name) => type.Fields.Single(f=>f.Name.StartsWith("<"+name+">"));
        var read=At(move,0x286);
        var nextFace=At(move,0x321);
        var resume=I(OpCodes.Ldarg_0);
        // Suspend the existing six-face capture after each camera render until its GPU copy is ready.
        Before(move,At(move,0xe),I(OpCodes.Ldloc_0),I(OpCodes.Ldc_I4_2),Instruction.Create(OpCodes.Beq,resume));
        Before(move,read,I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,field("target")),
            I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,field("pixels")),Call("FieldFrameTiming","ReadReflection"),
            Instruction.Create(OpCodes.Stfld,current),I(OpCodes.Ldarg_0),I(OpCodes.Ldc_I4_2),Instruction.Create(OpCodes.Stfld,state),
            I(OpCodes.Ldc_I4_1),I(OpCodes.Ret),resume,I(OpCodes.Ldc_I4_M1),Instruction.Create(OpCodes.Stfld,state),
            I(OpCodes.Ldarg_0),I(OpCodes.Dup),Instruction.Create(OpCodes.Ldfld,field("brightness")),
            I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,field("pixels")),
            I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,field("next")),
            I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,field("face")),Call("FieldFrameTiming","CopyReflectionFace"),
            I(OpCodes.Add),Instruction.Create(OpCodes.Stfld,field("brightness")),Instruction.Create(OpCodes.Br,nextFace));
    }

    static void ExtendRailwayTo85Km()
    {
        const float extensionMeters=20000f;
        var train=Type("DeathTrain");
        foreach(var field in train.Fields.Where(f=>f.Name=="ResistanceGateZ" || f.Name=="ResistanceStopZ"))
            field.Constant=(float)field.Constant+extensionMeters;
        // The Mono player inlines these coordinates into gameplay and coroutine state machines.
        var consumers=new[]{"UpdateResistanceApproach","SafeResistanceTravel","get_AtResistanceGate",
            "BridgeSafeStationPosition","LoadRun","get_FinaleTravelEnd","FixedRouteIntersects",
            "CollectRouteAlerts","BeginSupplyFlight"};
        var methods=train.Methods.Where(m=>consumers.Contains(m.Name)).ToList();
        foreach(var name in new[]{"ResistanceFinale","VerifyExpansion","VerifyTrainAlerts","CheckResistanceDistance","ValidateTrainCampaign"})
        {
            var machine=game.Types.SelectMany(Types).Single(t=>t.Name.StartsWith("<"+name+">"));
            methods.Add(machine.Methods.Single(m=>m.Name=="MoveNext"));
        }
        foreach(var method in methods)
            foreach(var i in method.Body.Instructions)
                if(i.Operand is float z && z>=64480f && z<=65181f)
                    i.Operand=z+extensionMeters;
        foreach(var i in M("DeathTrain","DrawCampaignHud").Body.Instructions)
            if(i.Operand is string label) i.Operand=label.Replace("65 000","85 000");
        foreach(var method in methods)
            foreach(var i in method.Body.Instructions)
                if(i.Operand is string label) i.Operand=label.Replace("65km","85km").Replace("65000-m.png","85000-m.png");
    }

    static void InstallWinterRoute()
    {
        var canyon=Type("TrainCanyon");
        var setup=new[]{"RegionNames","RidgeColors","FloorColors","DayHaze","RidgeScale"}
            .Select(name=>Instruction.Create(OpCodes.Ldsflda,canyon.Fields.Single(f=>f.Name==name))).ToList();
        setup.Add(Call("FieldWinterRoute","Extend"));
        End(M("TrainCanyon",".cctor"),setup.ToArray());
        ReplaceBody(M("TrainCanyon","RegionAt"),I(OpCodes.Ldarg_0),Call("FieldWinterRoute","Region"));
        ReplaceBody(M("TrainCanyon","RegionBlend"),I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Ldarg_2),Call("FieldWinterRoute","Blend"));
        var height=M("TrainCanyon","Height");
        foreach(var ret in height.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ret).ToArray())
            Before(height,ret,I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Ldarg_2),Call("FieldWinterRoute","Relief"));
        var paint=M("TrainCanyon","PaintRegion");
        var paints=paint.Body.Instructions.Where(i=>i.Operand is MethodReference r && r.Name=="SetPropertyBlock").ToArray();
        if(paints.Length!=4) throw new Exception("Unrecognized canyon renderer layout");
        foreach(var call in paints) {
            Before(paint,call,I(OpCodes.Ldarg_2),I(call==paints.Last()?OpCodes.Ldc_I4_1:OpCodes.Ldc_I4_0));
            call.OpCode=OpCodes.Call;call.Operand=Call("FieldWinterRoute","Paint").Operand;
        }
        foreach(var name in new[]{"AddTracksideShrubs","AddDesertScrub"}) {
            var plant=M("TrainCanyon",name);
            var first=plant.Body.Instructions[0];
            Before(plant,first,Instruction.Create(OpCodes.Ldarg,plant.Parameters.Single(p=>p.Name=="id")),
                Call("FieldWinterRoute","WinterChunk"),Instruction.Create(OpCodes.Brfalse,first),I(OpCodes.Ret));
        }
        foreach(var name in new[]{"AddServiceRoad","AddWeatheredOutcrops","AddCanyonScree","AddShoulderStones"}) {
            var decor=M("TrainCanyon",name);var first=decor.Body.Instructions[0];
            Before(decor,first,Instruction.Create(OpCodes.Ldarg,decor.Parameters.Single(p=>p.Name=="origin")),
                Call("FieldWinterRoute","LakeAtChunkOrigin"),Instruction.Create(OpCodes.Brfalse,first),I(OpCodes.Ret));
        }
    }

    static void InstallStagedLoading()
    {
        var cleanup=M("GameBootstrap","DestroyWorld");
        Before(cleanup,cleanup.Body.Instructions[0],Call("FieldGeometry","ClearBlasts"));
        var asyncStart=M("GameRoot","StartDefenseWithLoading");
        var coroutine=asyncStart.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name=="StartCoroutine");
        Before(asyncStart,coroutine,Call("FieldLoad","Wrap"));
        var slot=M("GameRoot","LoadSlot");
        var slotStart=slot.Body.Instructions[0];
        Before(slot,slotStart,I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,M("GameRoot","get_LoadingWorld")),
            Instruction.Create(OpCodes.Brfalse,slotStart),I(OpCodes.Ret));
        slot.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name=="StartGame").Operand=asyncStart;
        var world=M("GameBootstrap","BuildWorld");
        world.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name=="BuildTree").Operand=Call("FieldLoad","TreeAt").Operand;

        var iterator=Type("GameRoot").NestedTypes.Single(t=>t.Name.StartsWith("<LoadOrdinaryWorld>"));
        var move=iterator.Methods.Single(m=>m.Name=="MoveNext");
        // The initial yield already presents the loading overlay. No fixed delay is necessary.
        At(move,0x6b).Operand=0f;
        var state=iterator.Fields.Single(f=>f.Name=="<>1__state");
        var current=iterator.Fields.Single(f=>f.Name=="<>2__current");
        var ready=At(move,0x18d);
        var resume=I(OpCodes.Ldarg_0);
        var play=I(OpCodes.Ldloc_1);
        var dispatch=move.Body.Instructions.Single(i=>i.OpCode==OpCodes.Switch);
        var targets=(Instruction[])dispatch.Operand;
        dispatch.Operand=targets.Concat(new[]{resume}).ToArray();
        // Keep every original branch into the ready block pointing at the new yield.
        ready.OpCode=OpCodes.Nop;
        Before(move,ready.Next,Call("FieldLoad","get_Active"),Instruction.Create(OpCodes.Brfalse,play),
            I(OpCodes.Ldarg_0),I(OpCodes.Ldloc_1),Call("FieldLoad","Prepare"),Instruction.Create(OpCodes.Stfld,current),
            I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldc_I4,targets.Length),Instruction.Create(OpCodes.Stfld,state),I(OpCodes.Ldc_I4_1),I(OpCodes.Ret),
            resume,I(OpCodes.Ldc_I4_M1),Instruction.Create(OpCodes.Stfld,state),play);
        // A normal frame boundary also works in minimized and automated players.
        foreach(var wait in move.Body.Instructions.Where(i=>i.OpCode==OpCodes.Newobj && ((MethodReference)i.Operand).DeclaringType.Name=="WaitForEndOfFrame")){
            wait.OpCode=OpCodes.Ldnull;wait.Operand=null;
        }
        foreach(var t in game.Types) {
            var parent=t;
            while(parent!=null && parent.Name!="Buildable") parent=game.Types.FirstOrDefault(v=>v.FullName==parent.BaseType?.FullName);
            if(parent==null && t.Name!="WorldCuller" && t.Name!="PlayerController" && t.Name!="GameManager") continue;
            foreach(var routine in t.Methods.Where(m=>m.HasBody && (m.Name=="Update" || m.Name=="FixedUpdate" || m.Name=="LateUpdate"))) {
                var first=routine.Body.Instructions[0];
                Before(routine,first,Call("FieldLoad","get_Active"),Instruction.Create(OpCodes.Brfalse,first),I(OpCodes.Ret));
            }
        }
    }

    static void Music(bool reference)
    {
        var music=Type("GameMusic");
        var start=M("GameMusic","Start");start.IsPublic=true;
        var awake=M("EngineerMenuMusic","Awake");awake.IsPublic=true;
        M("GameMusic","ToClip").IsPublic=true;
        string[] builders={"BuildEngineerMenuTrack","BuildCalmTrack","BuildCombatTrack"};
        string[] methods={"MenuSamples","CalmSamples","CombatSamples"};
        for(int i=0;i<builders.Length;i++) {
            var original=M("GameMusic",builders[i]);
            var synth=new MethodDefinition(methods[i],MethodAttributes.Public|MethodAttributes.Static,new ArrayType(game.TypeSystem.Single));
            music.Methods.Add(synth);
            if(reference) {ReplaceBody(synth,I(OpCodes.Ldnull));continue;}
            // These generators use only local arrays, static math and the soundtrack's own PRNG.
            if(original.Body.Instructions.Any(x=>x.OpCode==OpCodes.Ldarg_0)) throw new Exception(original.FullName);
            synth.Body=original.Body;
            var clip=synth.Body.Instructions.Single(x=>x.Operand is MethodReference r && r.Name=="ToClip");
            clip.Previous.OpCode=OpCodes.Nop;clip.Previous.Operand=null;clip.OpCode=OpCodes.Nop;clip.Operand=null;
            ReplaceBody(original,Instruction.Create(OpCodes.Ldc_I4,i),Call("FieldScore","Clip"));
        }
        if(reference) return;
        var guard=At(awake,0x2c);
        Before(awake,guard,I(OpCodes.Ldarg_0),Call("FieldScore","MenuReady"),Instruction.Create(OpCodes.Brtrue,guard),I(OpCodes.Ret));
        var first=start.Body.Instructions[0];
        Before(start,first,I(OpCodes.Ldarg_0),Call("FieldScore","GameReady"),Instruction.Create(OpCodes.Brtrue,first),I(OpCodes.Ret));
        foreach(var t in new[]{"EngineerMenuMusic","GameMusic"}) {
            var update=M(t,"Update");var entry=update.Body.Instructions[0];
            var source=t=="GameMusic"?Instruction.Create(OpCodes.Ldfld,music.Fields.Single(f=>f.Name=="_calm")):
                Instruction.Create(OpCodes.Call,M(t,"get_Source"));
            Before(update,entry,I(OpCodes.Ldarg_0),source,Instruction.Create(OpCodes.Brtrue,entry),I(OpCodes.Ret));
        }
    }

    public static void Main(string[] args)
    {
        var resolver=new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(args[3]);
        game=ModuleDefinition.ReadModule(args[0],new ReaderParameters{AssemblyResolver=resolver});
        foreach(var entry in new[]{M("Effects","Fireball"),M("Effects","Shockwave"),M("Effects","SmokePlume"),M("Zombie","get_Defeated")})
            entry.IsPublic=true;
        ExposeLoadingMethods();
        if(args[1]=="--reference") { Music(true);game.Write(args[2]); return; }
        extension=ModuleDefinition.ReadModule(args[1]);
        Music(false);
        var gate=M("SingleGameInstanceGate","Check");
        var first=gate.Body.Instructions[0];
        Before(gate,first,Call("FieldFrameTiming","IsIsolatedCheck"),Instruction.Create(OpCodes.Brfalse,first),I(OpCodes.Ret));
        var pc=Type("PlayerController");
        var cat=M("PlayerController",".cctor");
        var fields=new[]{"BuildNames","BuildNamesEN","BuildCosts","BuildDescriptions","BuildDescriptionsEN","BuildCategoryItems"};
        End(cat,fields.Select((n,i)=>Instruction.Create(i==5?OpCodes.Ldsfld:OpCodes.Ldsflda,pc.Fields.Single(f=>f.Name==n)))
            .Concat(new[]{Call("FieldGameplay","Catalogue")}).ToArray());
        var menu=M("PlayerController","DrawSideBuildCatalogue");
        Before(menu,menu.Body.Instructions[0],I(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld,pc.Fields.Single(f=>f.Name=="buildMenuScroll")),Call("FieldGameplay","CatalogueInput"));
        menu.Body.Instructions.Single(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).FullName.Contains("EngineerUI::Button(")).Operand=Call("FieldGameplay","Choose").Operand;
        Case(M("PlayerController","BCost"),OpCodes.Ldarg_0,Instruction.Create(OpCodes.Ldc_I4,900));
        Case(M("PlayerController","BOil"),OpCodes.Ldarg_0,Instruction.Create(OpCodes.Ldc_I4,210));
        var oil=M("PlayerController","BOil");
        var place=pc.Methods.Single(m=>m.Name=="PlaceOne" && m.Parameters.Count==5);
        var paid=place.Body.Instructions.Single(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="OilFor");
        // Preserve negotiated/modded placement costs for every existing building.
        Before(place,paid,I(OpCodes.Ldarg_1)); paid.Operand=Call("FieldGameplay","PlacementOil").Operand;
        var sell=M("PlayerController","SellBuild");
        var refund=sell.Body.Instructions.Single(i=>i.Operand is MethodReference && ((MethodReference)i.Operand).Name=="OilFor");
        Before(sell,refund,I(OpCodes.Ldloc_1),Instruction.Create(OpCodes.Ldfld,Type("Buildable").Fields.Single(f=>f.Name=="Type")));
        refund.Operand=Call("FieldGameplay","PlacementOil").Operand;
        Case(M("Buildable","AddBehaviour"),OpCodes.Ldarg_1,I(OpCodes.Ldarg_0),Call("FieldGameplay","Battery"));
        Case(M("Models","BuildVisual"),OpCodes.Ldarg_0,I(OpCodes.Ldarg_1),Call("FieldGameplay","BatteryModel"));
        var building=M("Buildable","Update");
        var scale=At(building,0x32);
        scale.OpCode=OpCodes.Ldarg_0; scale.Operand=null;
        Before(building,scale.Next,Instruction.Create(OpCodes.Ldfld,Type("Buildable").Fields.Single(f=>f.Name=="buildEnd")),
            I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,Type("Buildable").Fields.Single(f=>f.Name=="BuildTime")),Call("FieldGameplay","ConstructionScale"));
        End(M("Buildable","RebuildVisual"),I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_0),
            Instruction.Create(OpCodes.Ldfld,Type("Buildable").Fields.Single(f=>f.Name=="visual")),Call("FieldGameplay","Built"));

        // Keep the consist intact while other targets and removable fittings retain their gameplay.
        var beginFlight=M("DeathTrain","BeginSupplyFlight");
        // Sample the selected rail at the landing coordinate, including station diversions.
        var landingProbe=At(beginFlight,0x49);
        for(var i=landingProbe;i.Offset<=0x5c;i=i.Next){i.OpCode=OpCodes.Nop;i.Operand=null;}
        Before(beginFlight,landingProbe,I(OpCodes.Ldarg_0),I(OpCodes.Ldloc_1),Instruction.Create(OpCodes.Call,M("DeathTrain","CenterOfTrackAt")));
        var flight=M("DeathTrain","UpdateSupplyFlight");
        var plane=Type("DeathTrain").Fields.Single(f=>f.Name=="supplyPlane");
        var landing=Type("DeathTrain").Fields.Single(f=>f.Name=="supplyLanding");
        var side=Type("DeathTrain").Fields.Single(f=>f.Name=="supplyFlightSide");
        var pose=At(flight,0x16a);
        for(var i=pose;i.Offset<0x222;i=i.Next){i.OpCode=OpCodes.Nop;i.Operand=null;}
        Before(flight,pose,I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,plane),
            I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,landing),I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,side),
            Instruction.Create(OpCodes.Ldloc,flight.Body.Variables[4]),Call("FieldRailSupply","Fly"));
        At(flight,0x2c0).Operand=.35f;
        At(flight,0x2d3).Operand=0f;
        var restoreFlight=M("DeathTrain","LoadSupplyFlight");
        var savedLanding=At(restoreFlight,0x31);
        Before(restoreFlight,At(restoreFlight,0x2b),I(OpCodes.Ldarg_0));
        Before(restoreFlight,savedLanding,Call("FieldRailSupply","AlignLanding"));
        ReplaceBody(M("DeathTrain","DamageTrain"));
        ReplaceBody(M("DeathTrain","DamageWagon"));
        var mode=M("GameRoot","DrawEngineerModeSelection");
        // Remove the fifth card from both arrays and their initializers.
        foreach(var start in new[]{0x250,0x2b2}) At(mode,start).OpCode=OpCodes.Ldc_I4_4;
        foreach(var start in new[]{0x29e,0x2fa}) {
            // Locate the 5th array store by its index, including the distance caption expression.
            var load=mode.Body.Instructions.First(i=>i.Offset>=start-8 && i.Offset<start+32 && i.OpCode==OpCodes.Ldc_I4_4 && i.Previous.OpCode==OpCodes.Dup);
            var end=load;
            while(end.OpCode!=OpCodes.Stelem_Ref) end=end.Next;
            for(var i=load.Previous;i!=end.Next;i=i.Next) { i.OpCode=OpCodes.Nop; i.Operand=null; }
        }
        foreach(var m in new[]{M("GameRoot","StartTraveler"),M("TravelerMode","get_HasSavedRun"),M("ResumeRouting","get_TravelerLast")})
            ReplaceBody(m,I(OpCodes.Ldc_I4_0));
        // Traveler achievements remain in existing profiles, but the removed mode has no tab.
        var awards=M("GameRoot",".cctor");
        var prefix=awards.Body.Instructions.Single(i=>i.Operand as string=="travel-");
        for(var i=prefix.Previous.Previous;i!=prefix.Next.Next;i=i.Next){i.OpCode=OpCodes.Nop;i.Operand=null;}
        var array=prefix; while(array.OpCode!=OpCodes.Newarr) array=array.Previous;
        array.Previous.OpCode=OpCodes.Ldc_I4_2;

        var map=M("GameBootstrap",".cctor");
        map.Body.Instructions.First(i=>i.Operand is FieldReference && ((FieldReference)i.Operand).Name=="trees").Previous.Operand=950;
        ReplaceBody(M("WorldCuller","get_FullModelDistance"),Instruction.Create(OpCodes.Ldc_R4,65f));
        ReplaceBody(M("WorldCuller","get_DrawOn"),Instruction.Create(OpCodes.Call,M("WorldCuller","get_FullModelDistance")));
        M("WorldCuller","get_BlurryDistance").Body.Instructions[0].Operand=235f;
        Visible("Tick",0x3b3,20); Visible("UgolKadr",0xd2,5);
        // Raster depth handles occlusion per pixel. A pair of rays cannot prove a whole model is hidden.
        var tick=M("WorldCuller","Tick");
        // The disabled wall-occlusion pass was the only consumer of this whole-base grid.
        var gridStart=At(tick,0xf0);
        gridStart.OpCode=OpCodes.Br; gridStart.Operand=At(tick,0x251);
        var clusters=tick.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.DeclaringType.Name=="LodSpriteClusters" && r.Name=="Update");
        clusters.Operand=Call("FieldSpriteClusters","Update").Operand;
        End(M("LodSpriteClusters","Clear"),Call("FieldSpriteClusters","Invalidate"));
        var startCull=At(tick,0x443);
        startCull.OpCode=OpCodes.Br; startCull.Operand=At(tick,0x509);
        ReplaceBody(M("WorldCuller","SkvoznoyTip"),I(OpCodes.Ldc_I4_1));
        // All gameplay colliders remain active for distant artillery, air targets and tower platforms.
        ReplaceBody(M("WorldCuller","Walkable"),I(OpCodes.Ldc_I4_1));
        ReplaceBody(M("DroneFlight","Path"),I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Ldarg_2),Call("FieldGameplay","Flight"));
        var enemy=M("EnemyDrone","Update");
        Before(enemy,At(enemy,0x87),I(OpCodes.Ldarg_0),Call("FieldGameplay","Steer"));
        foreach(var m in new[]{M("SamMissile","Detonate"),M("EnemyDrone","ShootDown"),M("Grenade","ShootDown")})
            Before(m,m.Body.Instructions[0],I(OpCodes.Ldarg_0),Call("FieldGameplay","AirPop"));
        var explosion=M("Effects","Explosion");
        Before(explosion,explosion.Body.Instructions[0],I(OpCodes.Ldarg_0),Call("FieldGameplay","Shock"));
        var zombie=M("Zombie","TakeDamage");
        Before(zombie,At(zombie,0x5b),I(OpCodes.Ldarg_0),Call("FieldGameplay","Death"));
        var gun=M("PlayerController","FireGun");
        Before(gun,At(gun,0x106),Instruction.Create(OpCodes.Ldloc,gun.Body.Variables[4]),Call("FieldGeometry","Hit"));
        var tree=M("GameBootstrap","BuildTree");
        foreach(var ret in tree.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ret).ToArray())
            Before(tree,ret,I(OpCodes.Ldloc_0),Call("FieldGeometry","Scenery"),I(OpCodes.Ldloc_0),I(OpCodes.Ldarg_1),I(OpCodes.Ldarg_2),Call("FieldMapCulling","Tree"));
        var wreck=M("GameBootstrap","ScatterWreckage");
        End(wreck,I(OpCodes.Ldloc_0),Call("FieldGeometry","SceneryTransform"),I(OpCodes.Ldloc_0),Call("FieldMapCulling","Children"));
        var grass=M("GameBootstrap","ScatterGrass");
        foreach(var ret in grass.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ret).ToArray())
            Before(grass,ret,I(OpCodes.Ldloc_0),Call("FieldMapCulling","Children"));
        var landmark=M("MapLandscape","Part");
        Before(landmark,landmark.Body.Instructions.Last(),I(OpCodes.Dup),Call("FieldGeometry","Scenery"),I(OpCodes.Dup),Call("FieldMapCulling","Decoration"));
        var road=M("MapLandscape","Road");
        End(road,Instruction.Create(OpCodes.Ldloc,road.Body.Variables[4]),Call("FieldMapCulling","Surface"));
        var userMap=M("CustomMapRuntime","Build");
        var brush=userMap.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.DeclaringType.Name=="UserBrushMesh" && r.Name=="Create");
        Before(userMap,brush.Next,I(OpCodes.Dup),Call("FieldMapCulling","Decoration"));
        foreach(var name in new[]{"Core","MapDepot","OreMine","Refinery"}) {
            var create=M(name,"Create");
            Before(create,create.Body.Instructions.Last(),I(OpCodes.Dup),Call("FieldGeometry","Prop"));
        }
        End(M("SupplyCrate","BuildModel"),I(OpCodes.Ldarg_0),Call("FieldGeometry","Prop"));
        ReplaceBody(M("EngineerMaterials","Apply"),I(OpCodes.Ldarg_0),Call("FieldSurfaces","SurfaceRoot"));
        ReplaceBody(M("EngineerMaterials","Ground"),I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),Call("FieldSurfaces","Ground"));
        End(M("GameRoot","Awake"),I(OpCodes.Ldarg_0),Call("FieldSurfaces","Attach"));
        var periodic=M("EngineerGraphics","LateUpdate");
        periodic.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.DeclaringType.Name=="EngineerGraphics" && r.Name=="Apply")
            .Operand=Call("FieldFrameTiming","RefreshCameras").Operand;
        var preCull=M("BuiltinUltraCamera","OnPreCull");
        InstallReflectionReadback();
        var trainTick=M("DeathTrain","Update");
        Before(trainTick,trainTick.Body.Instructions[0],I(OpCodes.Ldarg_0),Call("FieldCliffAmbush","Tick"));
        var targeting=M("TrainRocketeer","SelectTarget");
        foreach(var range in targeting.Body.Instructions.Where(i=>i.Operand is float f && f==62f).ToArray())
            Before(targeting,range.Next,I(OpCodes.Ldarg_0),Call("FieldCliffAmbush","Range"));
        var rocketTick=M("TrainRocketeer","Update");
        Before(rocketTick,At(rocketTick,0x43),I(OpCodes.Ldarg_0),Call("FieldCliffAmbush","IsSentry"),Instruction.Create(OpCodes.Brtrue,At(rocketTick,0xfd)));
        ExtendRailwayTo85Km();
        InstallWinterRoute();
        ReplaceBody(M("GameBootstrap","BuildForestTree"),I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Ldarg_2),Call("FieldForest","Forest"));
        ReplaceBody(M("GameBootstrap","BuildConifer"),I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Ldarg_2),Call("FieldForest","Conifer"));
        End(M("GameBootstrap","BuildTerrain"),I(OpCodes.Ldloc_0),Call("FieldForest","Ground"));
        End(M("GameBootstrap","BuildWater"),I(OpCodes.Ldloc_1),Call("FieldForest","Water"));
        End(road,Instruction.Create(OpCodes.Ldloc,road.Body.Variables[4]),Call("FieldForest","Road"));
        End(M("MapLandscape","ApplyAtmosphere"),Call("FieldForest","Air"));
        var viewPart=M("PlayerController","VPrim");
        Before(viewPart,viewPart.Body.Instructions.Last(),I(OpCodes.Dup),I(OpCodes.Ldarg_1),
            Instruction.Create(OpCodes.Ldarg,viewPart.Parameters.Single(p=>p.ParameterType.FullName=="UnityEngine.Color")),Call("FieldViewFinish","Apply"));
        foreach(var method in new[]{M("DayNight","Apply"),M("DeathTrain","ApplyDesertAmbient"),M("DeathTrain","UpdateDesertLight")}) {
            foreach(var instruction in method.Body.Instructions.ToArray()) {
                if(!(instruction.Operand is MethodReference setterMethod)) continue;
                if(setterMethod.DeclaringType.Name=="Light" && setterMethod.Name=="set_color")
                    Before(method,instruction,Call("FieldCinematography","Sun"));
                if(setterMethod.DeclaringType.Name=="RenderSettings" && setterMethod.Name=="set_fogColor")
                    Before(method,instruction,Call("FieldCinematography","Haze"));
                if(setterMethod.Name=="set_ambientEquatorColor" && method.Name!="UpdateDesertLight")
                    Before(method,instruction,Call("FieldCinematography","Shadows"));
            }
        }
        var apply=M("EngineerGraphics","Apply");
        End(apply,Call("FieldFrameTiming","ReadCameraSettings"));
        End(M("BuiltinUltraCamera","ApplyQuality"),Call("FieldFrameTiming","ReadCameraSettings"));
        var cameraEntry=preCull.Body.Instructions[0];
        var done=I(OpCodes.Ret);
        Before(preCull,cameraEntry,Call("FieldFrameTiming","UseNativeOutput"),Instruction.Create(OpCodes.Brfalse,cameraEntry),
            I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldfld,Type("BuiltinUltraCamera").Fields.Single(f=>f.Name=="target")),
            Instruction.Create(OpCodes.Brfalse,done),I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Call,M("BuiltinUltraCamera","ReleaseTarget")),done);
        // Keep the save coroutine's end-of-frame capture, exception handling, slot writes and thumbnail invalidation.
        var save=Type("GameRoot").NestedTypes.Single(t=>t.Name.StartsWith("<CaptureAndAutosave>")).Methods.Single(m=>m.Name=="MoveNext");
        var capture=save.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name=="CaptureScreenshotAsTexture");
        var leave=save.Body.Instructions.SkipWhile(i=>i!=capture).First(i=>i.OpCode==OpCodes.Leave_S || i.OpCode==OpCodes.Leave);
        capture.Operand=Call("FieldFrameTiming","CaptureThumbnail").Operand;
        capture.Next.OpCode=OpCodes.Stloc_2; capture.Next.Operand=null;
        for(var i=capture.Next.Next;i!=leave;i=i.Next){i.OpCode=OpCodes.Nop;i.Operand=null;}
        var setter=preCull.Body.Instructions.Single(i=>i.Operand is MethodReference r && r.Name=="set_depthTextureMode");
        var duplicate=setter.Previous.Previous.Previous.Previous;
        if(duplicate.OpCode!=OpCodes.Dup || setter.Previous.OpCode!=OpCodes.Or) throw new Exception("Unexpected depth request");
        for(var i=duplicate;i!=setter;i=i.Next){i.OpCode=OpCodes.Nop;i.Operand=null;}
        setter.OpCode=OpCodes.Call; setter.Operand=Call("FieldFrameTiming","RequestDepth").Operand;
        var probe=M("HitchProbe","Awake");
        var storePath=probe.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld && ((FieldReference)i.Operand).Name=="path");
        Before(probe,storePath,Call("FieldFrameTiming","LogPath"));
        var log=M("HitchProbe","Log");
        var record=log.Body.Instructions[0];
        Before(log,record,Call("FieldFrameTiming","RecordFrame"),Instruction.Create(OpCodes.Brtrue,record),I(OpCodes.Ret));
        // Queue after the caller finishes configuring new renderers. Preserve the result on the IL stack.
        foreach(var t in game.Types.SelectMany(Types)) {
            foreach(var f in t.Fields.Where(f=>f.HasConstant && f.Constant as string=="5.7.1.1")) f.Constant="5.7.6";
            foreach(var m in t.Methods.Where(m=>m.HasBody)) foreach(var i in m.Body.Instructions.ToArray()) {
                var target=i.Operand as MethodReference;
                if(target!=null && (i.OpCode==OpCodes.Call || i.OpCode==OpCodes.Callvirt)) {
                    var generic=target as GenericInstanceMethod;
                    bool renderer=generic!=null && target.Name=="AddComponent" &&
                        generic.GenericArguments.Any(a=>a.FullName=="UnityEngine.MeshRenderer" || a.FullName=="UnityEngine.SkinnedMeshRenderer");
                    bool primitive=target.DeclaringType.FullName=="UnityEngine.GameObject" && target.Name=="CreatePrimitive";
                    bool clone=target.DeclaringType.FullName=="UnityEngine.Object" && target.Name=="Instantiate";
                    if(primitive || renderer || clone) Before(m,i.Next,I(OpCodes.Dup),Call("FieldScene",clone?"Cloned":"Changed"));
                }
                if(i.OpCode==OpCodes.Ldstr) {
                        switch((string)i.Operand){
                            case "Пустынный рейс · 10 дней и 10 волн": i.Operand="Девять биомов · 10 дней и 10 волн";break;
                            case "Desert run · 10 days and 10 waves": i.Operand="Nine biomes · 10 days and 10 waves";break;
                            case "ПОЕЗД СМЕРТИ — пустынный перегон": i.Operand="ПОЕЗД СМЕРТИ — путь к бастиону";break;
                            case "DEATH TRAIN — desert run": i.Operand="DEATH TRAIN — route to the bastion";break;
                        }
                    }
                    if(i.OpCode==OpCodes.Ldstr && ((string)i.Operand).Contains("5.7.1.1"))
                    i.Operand=((string)i.Operand).Replace("5.7.1.1","5.7.6");
            }
        }
        InstallStagedLoading();
        // Additional factory callbacks can push an existing short branch past its signed-byte range.
        var longBranches=typeof(OpCodes).GetFields().Where(f=>f.FieldType==typeof(OpCode))
            .Select(f=>(OpCode)f.GetValue(null)).ToDictionary(op=>op.Name);
        foreach(var t in game.Types.SelectMany(Types)) foreach(var m in t.Methods.Where(m=>m.HasBody))
            foreach(var instruction in m.Body.Instructions)
                if(instruction.OpCode.OperandType==OperandType.ShortInlineBrTarget)
                    instruction.OpCode=longBranches[instruction.OpCode.Name.Substring(0,instruction.OpCode.Name.Length-2)];
        game.Write(args[2]);
    }
}
