using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class FuelGridCheck
{
    static void Check(bool condition,string label) {
        if(!condition) throw new Exception(label);
        Debug.Log("FUEL-CHECK PASS "+label);
    }
    static Buildable Place(int type,float x,float z) {
        Vector3 p=new Vector3(x,GameBootstrap.Hill(x,z),z);
        var b=Buildable.Create(type,p,Quaternion.identity,PlayerController.Me).GetComponent<Buildable>();
        b.RebuildVisual(); b.LoadState(1,b.MaxHealth,0); PowerConsumer.Attach(b);
        return b;
    }
    public static IEnumerator Guard(Action<bool> start) {
        var exchange=OnlineProtocol.Argument("-coop-scene-check");
        var steps = Array.IndexOf(Environment.GetCommandLineArgs(), "-ore-motion-check") >= 0 ? CheckOreMotion(start) :
            Array.IndexOf(Environment.GetCommandLineArgs(), "-construction-line-check") >= 0 ? CheckConstructionLines(start) :
            Array.IndexOf(Environment.GetCommandLineArgs(), "-peak-demand-check") >= 0 ? CheckPeakDemand(start) :
            Array.IndexOf(Environment.GetCommandLineArgs(), "-train-release-check") >= 0 ? CheckTrain() : Array.IndexOf(Environment.GetCommandLineArgs(), "-dismantle-check") >= 0
            ? CheckDismantle(start) : Array.IndexOf(Environment.GetCommandLineArgs(), "-structure-check") >= 0
            ? CheckStructure(start) : Array.IndexOf(Environment.GetCommandLineArgs(), "-destruction-check") >= 0
            ? CheckDestruction(start) : exchange == null ? Run(start) : CoopSceneCheck.Run(start,exchange);
        while(true) {
            bool more;
            try {more=steps.MoveNext();}
            catch(Exception ex) { Debug.LogError("FUEL-CHECK FAILED "+ex); Application.Quit(2);yield break; }
            if(!more)break;
            yield return steps.Current;
        }
        Debug.Log("FUEL-CHECK COMPLETE"); Application.Quit(0);
    }
    static IEnumerator CheckOreMotion(Action<bool> start) {
        GameBootstrap.MapVariant=4; start(false); yield return null;
        var source=Place(32,70,100);
        var sink=Place(31,70,130);
        var belts=new List<Conveyor>();
        for(int z=103;z<=127;z+=3) belts.Add((Conveyor)Place(30,70,z));
        yield return new WaitForSecondsRealtime(.55f);
        Check(belts.All(b=>b.Carrying && b.transform.Find("Ore")), "ore visible on every segment of intact line");
        float before=belts[1].Travel;
        yield return new WaitForSecondsRealtime(.17f);
        Check(Mathf.Abs(before-belts[1].Travel)>.01f,"ore moves on supplied belt");
        var middle=belts[4];
        UnityEngine.Object.Destroy(middle.gameObject);
        yield return new WaitForSecondsRealtime(.35f);
        var sources=new List<IMetalSource>();
        Conveyor.CollectSources(sink.transform.position,sources);
        Check(!sources.Contains((MetalDrill)source) && belts.Where(b=>b).All(b=>!b.Carrying),"single missing segment cuts delivery and both sides stop");
        before=belts[1].Travel;
        yield return new WaitForSecondsRealtime(.18f);
        Check(belts[1].Travel==before,"ore stays in place during break");
        var fixedBelt=(Conveyor)Place(30,70,115);
        yield return new WaitForSecondsRealtime(.4f);
        Check(fixedBelt.Carrying && belts.Where(b=>b).All(b=>b.Carrying),"replacing missing belt resumes flow");
        // Raise the entire installed line using the same logistical height registration as construction.
        foreach(var b in Conveyor.All.Where(b=>b && (b.transform.position-sink.transform.position).sqrMagnitude<1000)) {
            var pos=b.transform.position;
            pos.y=GameBootstrap.Hill(pos.x,pos.z)+3.5f-.5f;
            b.transform.position=pos;
        }
        yield return new WaitForSecondsRealtime(1.3f);
        Check(fixedBelt.Carrying && fixedBelt.transform.Find("Ore").position.y>fixedBelt.transform.position.y+.55f,"ore follows elevated deck");
        UnityEngine.Object.Destroy(fixedBelt.gameObject);
        yield return new WaitForSecondsRealtime(.4f);
        Check(!belts[1].Carrying && !belts[7].Carrying,"raised belt break stops both sides");
        var pump=Place(29,95,115); var gen=Place(47,102,115);
        yield return null;
        var drive=pump.GetComponentInChildren<PumpjackDrive>();
        Check(drive && gen.GetComponentsInChildren<Transform>().Count(t=>t.name=="Intake louvre")==24,"production pump and industrial generator built");
        var initial=drive.beam.localRotation; var height=drive.rod.position.y;
        yield return new WaitForSecondsRealtime(.25f);
        Check(Quaternion.Angle(initial,drive.beam.localRotation)>.05f && Mathf.Abs(height-drive.rod.position.y)>.005f,"walking beam and polished rod animate");
        Check(!Petroleum.Running(gen),"unfuelled generator stays off");
    }
    static IEnumerator CheckConstructionLines(Action<bool> start) {
        start(false);
        yield return null;
        var player = PlayerController.Me;
        player.Metal = player.Oil = 10000;
        player.SelectedBuild = ZipLine.PylonType;
        Vector3 from = new Vector3(200, 0, 200), end = from + Vector3.right * 45;
        int[] offsets = { 0, 7, 14, 21, 28, 35, 42, 45 };
        player.ShowDragPath(from, from + Vector3.right * 15);
        Check(player.dragGhosts.Where(g => g && g.activeSelf).Select(g => Mathf.RoundToInt(g.transform.position.x - from.x)).SequenceEqual(new[]{0,7,14}),
            "tiny remainder reuses the mast at the seven-metre mark");
        player.ShowDragPath(from, end);
        Check(player.dragGhosts.Where(g => g && g.activeSelf).Select(g => Mathf.RoundToInt(g.transform.position.x - from.x)).SequenceEqual(offsets),
            "seven-metre power preview includes the short final span");
        player.HideDragPath();
        player.LayLine(48, from, end);
        var poles = ZipLine.All.Where(p => p && p.Type == 48 && !(p is ExtraSpan)).OrderBy(p => p.transform.position.x).ToList();
        Check(poles.Select(p => Mathf.RoundToInt(p.transform.position.x - from.x)).SequenceEqual(offsets) &&
            poles.Count(p => p.Linked) == offsets.Length - 1, "eight posts and seven cables follow preview");
        foreach (int type in new[] {27, 30, Petroleum.Pipe}) {
            int height = type == 27 ? 3 : type == 30 ? 6 : 12;
            UISettings.RaisedLineHeight = height;
            float x = 70 + type, z = 84;
            Vector3 ground = new Vector3(x, GameBootstrap.Hill(x,z), z);
            player.SelectedBuild = type;
            player.lmbArmed = player.layingDrag = true;
            Check(FieldElevatedLogistics.Toggle(player), "enabled elevated placement " + type);
            player.ShowDragPath(ground,ground);
            var ghost = player.dragGhosts.First(g => g && g.activeSelf);
            float axis = type == 30 ? .5f : .95f;
            Check(Mathf.Abs(ghost.transform.position.y + axis - ground.y - height) < .05f, "preview height " + height);
            player.lmbArmed = player.layingDrag = false;
            player.LayLine(type, ground, ground);
            player.HideDragPath();
            var line = Buildable.All.Single(b => b && b.Type == type && Mathf.Abs(b.transform.position.x-x) < .1f && Mathf.Abs(b.transform.position.z-z) < .1f);
            line.LoadState(1, line.MaxHealth, 0);
            line.RebuildVisual();
            float placed = line.transform.position.y;
            Check(Mathf.Abs(placed + axis - ground.y - height) < .05f, "committed height " + height);
            UISettings.RaisedLineHeight = height == 12 ? 3 : 12;
            UISettings.Save();
            UISettings.Load();
            GameRoot.Instance.Save();
            GameRoot.Instance.ExitToMenu();
            yield return null;
            start(true);
            yield return null;
            player = PlayerController.Me;
            player.Metal = player.Oil = 10000;
            line = Buildable.All.Single(b => b && b.Type == type && Mathf.Abs(b.transform.position.x-x)<.1f && Mathf.Abs(b.transform.position.z-z)<.1f);
            var support = line.GetComponent<FieldElevatedSupport>();
            Check(support && support.HasFrame && Mathf.Abs(line.transform.position.y-placed)<.03f, "restored height after changing preference " + type);
            var attacker = Zombie.Create(ground + Vector3.right * 1.65f + Vector3.up * .2f);
            attacker.MoveSpeed = 0;
            attacker.AttackCooldown = .15f;
            attacker.AttackDamage = line.Health * .6f;
            float hp = line.Health, deadline = Time.time + 4f;
            while (line && line.Health >= hp && Time.time < deadline) yield return null;
            Check(line && line.Health < hp, "zombie hits support from ground " + type);
            while (line && Time.time < deadline) yield return null;
            Check(!line, "zombie destroys raised section " + type);
            UnityEngine.Object.Destroy(attacker.gameObject);
        }
    }

    static IEnumerator CheckPeakDemand(Action<bool> start) {
        start(false);
        yield return null;
        var hud = UnityEngine.Object.FindFirstObjectByType<GridHud>();
        int ReadPeak() {
            hud.SendMessage("Collect");
            return hud.PeakConsumerWatts;
        }
        int baseline = ReadPeak();
        var laser = Place(54, 80, 74);
        var searchlight = Place(53, 180, 74);
        Check(ReadPeak() == baseline + 82, "idle and disconnected consumers count at full draw");
        var wind = Place(FieldGameplay.WindTurbineId, 86, 74);
        Place(48, 82, 74);
        PowerGrid.InvalidateNetwork();
        Check(PowerGrid.Active && PowerGrid.CableLoss > 0 && ReadPeak() == baseline + 82,
            "generation and cable losses remain separate from peak consumer draw");
        string capture = OnlineProtocol.Argument("-peak-hud-image");
        if (!string.IsNullOrEmpty(capture)) {
            var loading = UnityEngine.Object.FindFirstObjectByType<GouacheLoading>();
            while (loading && loading.Visible) yield return null;
            yield return new WaitForEndOfFrame();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(capture, frame.EncodeToPNG());
            UnityEngine.Object.Destroy(frame);
        }
        searchlight.Building = true;
        Check(ReadPeak() == baseline + 80, "unfinished consumer excluded");
        searchlight.Building = false;
        searchlight.Team = GameRoot.PvpTeam + 1;
        Check(ReadPeak() == baseline + 80, "enemy consumer excluded");
        laser.gameObject.SetActive(false);
        Check(ReadPeak() == baseline, "removed consumer leaves the total");
    }

    static IEnumerator CheckTrain() {
        var root = GameRoot.Instance;
        root.SendMessage("LeaveModeSelection", 4);
        root.SendMessage("ExecuteModeSelection");
        while (root.LoadingWorld) yield return null;
        yield return null;
        var train = DeathTrain.Active;
        Check(GameRoot.IsPlaying && train && train.Player && train.Wagons.Count == 4, "operation starts the player on the four-car train");
        Check(DeathTrain.ResistanceGateZ == 85000f, "route ends at the 85 km bastion");
        train.SetBrake(false);
        float start = train.Distance;
        yield return new WaitForSeconds(2);
        Check(train.Speed > 0 && train.Distance > start, "traction moves the consist");
        train.SaveRun(true);
        var snapshot = TrainSaveArchive.List().Single(e => !e.Auto);
        float saved = train.Distance;
        Check(ResumeRouting.TrainLast && snapshot.Readable, "train manual snapshot and continue route");
        root.ExitToMenu();
        yield return null;
        root.ContinueFromMain();
        while (root.LoadingWorld) yield return null;
        train = DeathTrain.Active;
        Check(train && train.Wagons.Count == 4 && Mathf.Abs(train.Distance - saved) < 2, "continue restores position and consist");
        float resumed = train.Distance;
        yield return new WaitForSeconds(2);
        Check(train.Distance > resumed && train.Speed > 0, "saved traction moves the train after continue");
        root.ExitToMenu();
        yield return null;
        Check(root.TryStartStoredTrain(snapshot.Path), "manual train snapshot loads");
    }
    static IEnumerator CheckDismantle(Action<bool> start) {
        GameRoot.Sandbox=true;
        start(false);
        yield return null;
        var player=PlayerController.Me;
        var camera=Camera.main;
        foreach (bool classic in new[]{false,true}) {
            UISettings.SetOldPhysics(classic);
            var target=Place(Petroleum.Processor,80,74);
            var other=Place(Petroleum.Processor,90,74);
            var third=Place(Petroleum.Processor,98,74);
            foreach(var b in new[]{target,other,third}) {
                b.transform.position+=Vector3.up*65;
                b.RebuildVisual();
            }
            yield return null;
            var point=target.GetComponentsInChildren<Collider>().First(c=>c.enabled && !c.isTrigger).bounds.center;
            var trigger=new GameObject("Non-solid interaction zone");
            trigger.transform.position=point-Vector3.forward*5;
            trigger.AddComponent<BoxCollider>().isTrigger=true;
            camera.transform.SetPositionAndRotation(point-Vector3.forward*18,Quaternion.identity);
            Physics.SyncTransforms();
            player.Metal=0;player.Oil=0;
            int cost=target.BuildCost,oilCost=FieldGameplay.PlacementOil(cost,target.Type);
            int debris=BuildingVoxelDebris.TotalEmitted;
            int Wrecks()=>UnityEngine.Object.FindObjectsByType<PhysicalWreck>(FindObjectsSortMode.None).Length;
            int wrecks=Wrecks();
            player.SendMessage("SellBuild",SendMessageOptions.RequireReceiver);
            Check(!target.gameObject.activeInHierarchy && !Buildable.All.Contains(target),"RMB target removed immediately at 18 m");
            Check(other.isActiveAndEnabled && third.isActiveAndEnabled,"single sale preserves neighbours");
            player.SendMessage("SellBuild",SendMessageOptions.RequireReceiver);
            Check(player.Metal==Mathf.Min(cost,PlayerController.MetalMax) && player.Oil==oilCost,"sale refunds once");
            point=other.GetComponentsInChildren<Collider>().First(c=>c.enabled && !c.isTrigger).bounds.center;
            camera.transform.SetPositionAndRotation(point-Vector3.forward*18,Quaternion.identity);
            player.SendMessage("DeleteByClass",SendMessageOptions.RequireReceiver);
            Check(!other.gameObject.activeInHierarchy && !third.gameObject.activeInHierarchy,"class dismantle clears both targets");
            yield return null;
            Check(!target && !other && !third && Wrecks()==wrecks && BuildingVoxelDebris.TotalEmitted==debris,"sale leaves no visible or physical duplicate, classic="+classic);
            UnityEngine.Object.Destroy(trigger);
        }
    }

    static IEnumerator CheckStructure(Action<bool> start) {
        start(false);
        yield return null;
        UISettings.SetOldPhysics(false);
        var turbine=Place(FieldGameplay.WindTurbineId,75,48);
        var factory=Place(Petroleum.Processor,58,48);
        var wall=Place(16,67,48);
        turbine.RebuildVisual();
        factory.RebuildVisual();
        wall.RebuildVisual();
        yield return null;
        Physics.SyncTransforms();
        var mast=turbine.GetComponentsInChildren<MeshFilter>().Single(m=>m.name=="Mast");
        var center=mast.GetComponent<Renderer>().bounds;
        var at=new Vector3(center.center.x,center.min.y+5,center.center.z);
        FieldGeometry.Blast(at+Vector3.right*(center.extents.x-.05f),.34f);
        while(FieldGeometry.PendingBlasts>0)FieldGeometry.FlushBlasts();
        Check(turbine.Health>0 && mast.sharedMesh!=null && mast.sharedMesh.name=="Damaged surface",
              "mast stands after a shallow notch (health="+turbine.Health+", mesh="+mast.sharedMesh+", bounds="+center+")");
        FieldGeometry.Blast(at,1.5f);
        while(FieldGeometry.PendingBlasts>0)FieldGeometry.FlushBlasts();
        yield return null;
        var falling=UnityEngine.Object.FindObjectsByType<PhysicalWreck>(FindObjectsSortMode.None)
            .Single(w=>w.transform.Find("Nacelle")!=null).GetComponent<Rigidbody>();
        Check(!turbine && falling && !falling.isKinematic && falling.useGravity,"cut mast and rotor detach from base");
        float initialHeight=falling.worldCenterOfMass.y;
        yield return new WaitForSeconds(.65f);
        Check(falling.worldCenterOfMass.y<initialHeight-.35f,"gravity lowers disconnected turbine");
        int CountBodies()=>UnityEngine.Object.FindObjectsByType<PhysicalWreck>(FindObjectsSortMode.None).Length;
        int before=CountBodies();
        factory.TakeDamage(factory.Health+1);
        yield return null;
        Check(!factory && CountBodies()>before,"refinery wreck has physical collision");
        before=CountBodies();
        wall.TakeDamage(wall.Health+1);
        yield return null;
        Check(!wall && CountBodies()>before,"wall destruction creates physical debris");
        var classic=Place(FieldGameplay.WindTurbineId,88,48);
        yield return null;
        UISettings.SetOldPhysics(true);
        classic.TakeDamage(classic.Health+1);
        yield return null;
        Check(!classic && CountBodies()==0,"classic destruction leaves no rigid bodies");
    }
    static IEnumerator CheckDestruction(Action<bool> start) {
        start(false);
        yield return null;
        foreach (bool raised in new[] {false, true}) {
            foreach (int type in new[] {27, 30, Petroleum.Pipe}) {
                var position = new Vector3(72, 0, 48);
                position.y = GameBootstrap.Hill(position.x, position.z);
                if (raised) position.y += FieldElevatedLogistics.Offset(type);
                var b = Buildable.Create(type, position, Quaternion.Euler(0, 35, 0), PlayerController.Me).GetComponent<Buildable>();
                b.LoadState(1, b.MaxHealth, 0);
                b.RebuildVisual();
                var support = b.GetComponent<FieldElevatedSupport>();
                if (support) support.SetVisible(true);
                Transform model = raised ? support.DestructionVisual : b.transform;
                Func<bool> hasVoxels = () => model.GetComponentsInChildren<MeshFilter>()
                    .Any(f => f.sharedMesh && f.sharedMesh.name == "Damaged surface");
                string label = (raised ? "raised " : "ground ") + type;
                UISettings.SetOldPhysics(false);
                Camera.main.transform.SetPositionAndRotation(position + new Vector3(0, 1, -5), Quaternion.identity);
                Check(NearEffects.Visible(position + Vector3.up), label + " is near the camera");
                b.TakeDamage(10);
                Check(hasVoxels(), label + " uses voxel replacement on damage");
                b.Repair(10);
                Check(!hasVoxels(), label + " repair restores original");
                int modern = BuildingVoxelDebris.TotalEmitted;
                BuildingVoxelDebris.Shatter(model, position);
                Check(BuildingVoxelDebris.TotalEmitted > modern, label + " modern model emits fragments");
                b.TakeDamage(10);
                UISettings.SetOldPhysics(true);
                Check(!hasVoxels() && b.NeedsRepair, label + " old physics restores model and keeps HP");
                b.TakeDamage(1);
                Check(!hasVoxels(), label + " old physics skips voxelization");
                int before = BuildingVoxelDebris.TotalEmitted;
                b.TakeDamage(b.Health + 1);
                Check(b.GetComponentsInChildren<Collider>().All(c => !c.enabled), label + " collision removed");
                yield return null;
                Check(!b && BuildingVoxelDebris.TotalEmitted == before, label + " disappears without fragments");
            }
        }
        UISettings.Save();
        UISettings.RealisticDestruction = true;
        UISettings.Load();
        Check(!UISettings.RealisticDestruction, "old physics survives settings reload");
    }

    static IEnumerator Run(Action<bool> start) {
        if(System.IO.File.Exists(SaveSystem.GdfPath(0))) {
            Check(SaveSystem.ApplySlotToPrefs(0),"read existing slot");
            int wave=PlayerPrefs.GetInt("save_wave"); start(true); yield return null;
            Check(GameManager.Instance && Buildable.All.Count>0 && !Buildable.All.Any(b=>b && (b.Type==50||b.Type==51)),"legacy base restored without railway objects");
            Debug.Log("FUEL-CHECK legacy wave="+wave+" builds="+Buildable.All.Count);
            GameRoot.Instance.ExitToMenu(); yield return null;
        }
        start(false); yield return null;
        var net=new EngineerDefense.Coop.SharedSimulation(new EngineerDefense.Coop.WorldCheckpoint(),(sender,input)=>{},active=>{});
        DefenseWorldSystems.Attach(net);
        int waveBefore=GameManager.Instance.WaveNumber;
        Rocket.LaunchCosmetic(new Vector3(41,24,22),new Vector3(74,22,28));
        var projectile=UnityEngine.Object.FindObjectsByType<Rocket>(FindObjectsSortMode.None).First(r=>r.transform.position.x==41f);
        QuestSystem.PendingMetal=72;
        var snapshot=net.Capture();
        int secondRandom=UnityEngine.Random.Range(-100000,100000);
        Check(snapshot.Systems.ContainsKey("unity.random") && snapshot.Systems.ContainsKey("defense.quests") && snapshot.Systems.ContainsKey("environment.clock") && snapshot.Systems.ContainsKey("projectiles.rockets"),"live world modules appear in full checkpoint");
        UnityEngine.Object.DestroyImmediate(projectile.gameObject);GameManager.Instance.SetWave(18); QuestSystem.PendingMetal=0;
        net.Install(snapshot);
        Check(GameManager.Instance.WaveNumber==waveBefore && QuestSystem.PendingMetal==72 && UnityEngine.Random.Range(-100000,100000)==secondRandom,"full tick restores native wave quest and RNG");
        var restored=UnityEngine.Object.FindObjectsByType<Rocket>(FindObjectsSortMode.None).FirstOrDefault(r=>r.transform.position.x==41f);
        Check(restored,"in-flight projectile survives checkpoint restore");
        UnityEngine.Object.DestroyImmediate(restored.gameObject);QuestSystem.PendingMetal=0;
        PlayerController.AutoBhop=false;
        Check(!Achievements.HasAward("base-speedrun-2041"),"bhop initially locked");
        GameRoot.ToggleAutoBhop();
        string when=PlayerPrefs.GetString("ach_base-speedrun-2041_date");
        GameRoot.ToggleAutoBhop(); GameRoot.ToggleAutoBhop();
        Check(when.Length>0 && PlayerPrefs.GetString("ach_base-speedrun-2041_date")==when,"bhop unlocks only once");
        var buildGroups=(int[][])typeof(PlayerController).GetField("BuildCategoryItems",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).GetValue(null);
        Check(buildGroups[2].Contains(61) && buildGroups[4].Contains(62) && !buildGroups.Any(g=>g.Contains(50)||g.Contains(51)),"normal Q logistics and saulik-antidron air defense tiles");

        Check(GameManager.SupplyShortage(0,0,0,false,false) && !GameManager.SupplyShortage(0,0,1,false,false) &&
            !GameManager.SupplyShortage(1,0,0,true,true) && GameManager.SupplyShortage(1,0,0,true,false),"both shortage conditions and exclusions");
        Check(PlayerController.LimitAtWave(600,2)==600 && PlayerController.LimitAtWave(600,3)==630 && PlayerController.LimitAtWave(600,4)==662,"wave limits");
        Check(Application.version == GameVersion.Current, "Unity player and menu release version match");
        bool previousLanguage = Lang.EN;
        Lang.EN = false;
        string russianDrone = PlayerController.BuildName(62);
        Lang.EN = true;
        string englishDrone = PlayerController.BuildName(62);
        Lang.EN = previousLanguage;
        Check(russianDrone.StartsWith("saulik-antidron ") && englishDrone.StartsWith("saulik-antidron "), "saulik-antidron catalogue name in both languages");
        Check(PlayerController.BuildName(59)!="?" && PlayerController.BuildName(62).Contains("saulik-antidron"), "native catalogue IDs");
        Check(Buildable.Create(50,Vector3.zero,Quaternion.identity,null)==null && Buildable.Create(51,Vector3.zero,Quaternion.identity,null)==null,"legacy railway rejected");
        var player=PlayerController.Me; player.enabled=false; var motor=player.GetComponent<CharacterController>(); if(motor) motor.enabled=false;
        var station=Place(59,100,100); var crude=Place(27,97,100); var well=Place(29,94,100);
        var pipe=Place(61,103,100); var tank=Place(60,103,103);
        Check(!station.GetComponent<PowerConsumer>() && PowerConsumer.DrawOf(station.Type) == 0,
            "processor has no electrical load or power warning");
        float initialFuel = station.PetrolStock + tank.PetrolStock;
        for (int i = 0; i < 50 && station.PetrolStock + tank.PetrolStock <= initialFuel; i++)
            yield return new WaitForSeconds(.1f);
        PowerGrid.Totals(out _, out _, out _, out var initialCapacity, out _, out _);
        Check(initialCapacity == 0 && station.PetrolStock + tank.PetrolStock > initialFuel,
            "piped crude becomes petrol before the first generator or pole is built");
        var gen=Place(47,106,100); var pole=Place(48,100,105);
        var doser=Place(28,103,97);
        player.transform.position=doser.transform.position+Vector3.right*2+Vector3.up;
        for(int i=0;i<65;i++) { player.transform.position=doser.transform.position+Vector3.right*2+Vector3.up; yield return new WaitForSeconds(.1f); PowerGrid.Totals(out _,out _,out _,out _,out _,out _); }
        PowerGrid.Totals(out _,out _,out _,out var max,out _,out _);
        Check(max==25 && Petroleum.Running(gen),"25 W generator runs on refined petrol");
        Check(player.Petrol>0,"crude to station to pipe to player");
        var silo=Place(25,112,100);
        int transfer=Mathf.Min(5,player.Petrol); player.Petrol-=silo.Refill(transfer);
        Check(silo.Reserve==transfer && silo.ReserveIsOil,"rocket reserve");
        tank.PetrolStock=100;
        var generators=new List<Buildable>{gen};
        for(int i=0;i<12;i++)generators.Add(Place(47,104+(i%3)*.2f,101+(i/3)*.2f));
        yield return new WaitForSeconds(1.6f); var active=PowerGrid.Active;
        Check(generators.Count(Petroleum.Running)==12,"one processor supports twelve generators");
        var second=Place(59,105,102);
        yield return new WaitForSeconds(1.6f); active=PowerGrid.Active;
        Check(generators.Count(Petroleum.Running)==13,"connected processors combine capacity");
        int petrol=player.Petrol;
        GameRoot.Instance.Save(); SaveSystem.WriteSlot(SaveSystem.CurrentSlot,null);
        Check(SaveSystem.ApplySlotToPrefs(SaveSystem.CurrentSlot) && PlayerPrefs.GetInt("save_petrol")==petrol && PlayerPrefs.GetString("save_builds").Contains("fuel="),"slot round trip");
        pipe.gameObject.SetActive(false);
        yield return new WaitForSeconds(1.6f); active=PowerGrid.Active;
        Check(!generators.Any(Petroleum.Running),"broken petrol line stops generation");
        Check(buildGroups[2].Count(id=>id==28)==1 && buildGroups[2].Count(id=>id==OilDispenser.BuildType)==1 &&
            PlayerController.BuildName(28)!=PlayerController.BuildName(OilDispenser.BuildType),"two distinct dispenser entries in logistics");
        var oilDoser=(OilDispenser)Place(OilDispenser.BuildType,220,70);
        var oilLine=Place(27,217,70);
        var oilSource=Place(29,214,70);
        player.transform.position=oilDoser.transform.position+Vector3.up;
        player.Oil=0; player.Petrol=15;
        for(int i=0;i<50 && player.Oil==0;i++) yield return new WaitForSeconds(.1f);
        Check(player.Oil>0 && player.Petrol==15,"oil pipe and crude dispenser pay oil only");
        player.transform.position=new Vector3(240,10,70);
        var raised=new List<GameObject>();
        for(int j=0;j<=10;j++) {
            float z=150+3*j; var pos=new Vector3(150,GameBootstrap.Hill(150,z)+FieldElevatedLogistics.Offset(61),z);
            var line=Buildable.Create(61,pos,Quaternion.identity,player); line.GetComponent<Buildable>().LoadState(1,220,0);
            raised.Add(line);
        }
        yield return new WaitForSeconds(2.2f);
        Check(raised.All(g=>g.GetComponent<FieldElevatedSupport>() && FieldElevatedSupport.IsElevated(g.transform,61)) &&
            Mathf.Abs(FieldElevatedLogistics.Offset(61)+.95f-6)<.01f,"raised petrol pipeline at 6 m");
        var frameZ=raised.Select(g=>g.GetComponentsInChildren<Transform>(false).FirstOrDefault(tr=>tr.name=="Support frame")).Where(tr=>tr).Select(tr=>tr.position.z).ToArray();
        Check(frameZ.Any(z=>Mathf.Abs(z-160)<.05f) && frameZ.Any(z=>Mathf.Abs(z-170)<.05f),"interior supports at 10 m intervals");
        var aa=Place(62,125,105);
        player.transform.position=aa.transform.position+Vector3.up*2;
        Bird.SpawnOver(player); var bird=Bird.All.Last();
        bird.transform.position=aa.transform.position+Vector3.up*8;
        yield return new WaitForSeconds(1.5f);
        Check(!bird && Achievements.HasAward("base-p1sun-launch"),"saulik-antidron downs a bird and earns first sortie award");
        player.Health=20f; player.TakeDamage(20f,true);
        Check(!Achievements.HasAward("base-bird-death-no-aa"),"defense placement blocks paratrooper death award");
        foreach(var defense in Buildable.All.Where(b=>b && buildGroups[4].Contains(b.Type)).ToArray()) defense.gameObject.SetActive(false);
        player.Health=20f; player.TakeDamage(19f,true); player.TakeDamage(1f);
        Check(!Achievements.HasAward("base-bird-death-no-aa"),"only lethal damage source counts");
        player.Health=20f; player.TakeDamage(20f,true);
        Check(Achievements.HasAward("base-bird-death-no-aa"),"fatal paratrooper hit without air defense");
        player.Health=player.MaxHealth;
        var wall=Place(3,180,130); wall.Team=0; wall.Health=wall.MaxHealth; Physics.SyncTransforms();
        var blast=wall.transform.position+Vector3.up;
        wall.Health=10000; VoxelWallDamage.Blast(blast,4.5f,2f,true);
        Check(!Achievements.HasAward("base-own-wall"),"surviving wall gives no award");
        wall.Health=1; VoxelWallDamage.Blast(blast,4.5f,110f,true);
        Check(Achievements.HasAward("base-own-wall"),"own grenade destroys base wall");
        var victim=Zombie.Create(new Vector3(170,GameBootstrap.Hill(170,170),170));
        var cc=victim.GetComponent<CharacterController>(); victim.Freeze(10f);
        yield return null; Physics.SyncTransforms();
        Vector3 mid=cc.bounds.center;
        Check(RocketContact.First(mid-Vector3.right*7,mid+Vector3.right*7,out var hit)==victim &&
            (hit-mid).sqrMagnitude<4,"rocket crosses a zombie between frames");
        Check(!RocketContact.First(mid+Vector3.up*5-Vector3.right*7,mid+Vector3.up*5+Vector3.right*7,out hit),"near miss stays in flight");
        Rocket.Launch(mid-Vector3.right*3,mid+Vector3.right*40,2,99999,65);
        yield return new WaitForSeconds(.25f);
        Check(!victim || victim.Defeated,"rocket detonates on direct contact before distant aim point");
        foreach(string kind in new[]{"Falcon","Gull","Kite"}) {
            var method=typeof(Bird).GetMethod("Make",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            var other=(Bird)method.Invoke(null,new object[]{aa.transform.position+Vector3.up*10,Vector3.right,Enum.Parse(typeof(Bird.Kind),kind)});
            Check(other && other.transform.childCount>=3,"new bird "+kind); UnityEngine.Object.Destroy(other.gameObject);
        }
        player.Metal=10000; player.Oil=10000;
        Vector3 from=new Vector3(200,0,200), end=from+Vector3.right*45;
        player.LayLine(48,from,end);
        var poles=Buildable.All.Where(b=>b && b.Type==48 && b.transform.position.x>=199).OrderBy(b=>b.transform.position.x).ToList();
        Check(poles.Select(p=>Mathf.RoundToInt(p.transform.position.x-from.x)).SequenceEqual(new[]{0,7,14,21,28,35,42,45}), "power drag places posts every seven metres and at the endpoint");
        foreach(var b in poles) b.LoadState(1,b.MaxHealth,0);
        var post=(ZipLine)poles[0]; post.AddConnection((ZipLine)poles[2]);post.AddConnection((ZipLine)poles[3]);
        var wires=new List<string>();post.SaveConnections(wires);Check(wires.Count>=1,"pole retains branch cables");
        var z1=(ZipLine)Place(46,270,200);var z2=(ZipLine)Place(46,300,200);
        var dup=(ZipLine)Place(46,270.6f,200); dup.AddConnection(z2);
        yield return new WaitForSeconds(2.5f);
        Check(!dup && z1.Linked && ZipLine.SegmentsFrom(z1.TopPoint).Count>0,"nearby zipline poles merge and retain a rideable span");
        Check(PowerGrid.Active && PowerGrid.CableLoss>=1.8f,"cable length adds electrical losses");
        oilDoser.RestoreStock(31.5f);
        player.Petrol=41; tank.PetrolStock=71;
        GameRoot.Instance.Save(); SaveSystem.WriteSlot(0,null);
        GameRoot.Instance.ExitToMenu(); yield return null;
        Check(SaveSystem.ApplySlotToPrefs(0),"apply updated slot");
        start(true); yield return null;
        Check(Buildable.All.OfType<OilDispenser>().Any(b=>b.Type==OilDispenser.BuildType && b.StoredOil>=31.5f) &&
            Buildable.All.Any(b=>b.Type==28 && b is PetroleumBuilding),"both dispenser identities and crude buffer survive reload");
        Check(PlayerController.Me.Petrol==41 && Buildable.All.Any(b=>b && b.Type==60 && b.PetrolStock>=70),"player petrol and tank survive world reload");
        Check(Buildable.All.OfType<ZipLine>().Any(b=>b.GetComponentsInChildren<ExtraSpan>().Length>0),"branch cables survive world reload");
        Check(GameManager.Instance.HadResourceSource,"supply history saved per slot");
        foreach(var b in Buildable.All.Where(b=>b is OilDerrick || b is MetalDrill).ToArray()) b.gameObject.SetActive(false);
        yield return new WaitForSeconds(.55f);
        Check(Achievements.HasAward("base-supply-shortage") && PlayerController.Me.Petrol>0,"loss of final producing site grants shortage with inventory remaining");
    }
}
