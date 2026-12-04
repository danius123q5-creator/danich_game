using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class FieldLoad
{
    struct Tree { public Vector3 position; public int seed,style; }
    static readonly List<Tree> forest=new List<Tree>();
    static GameRoot owner;
    static float previousScale;
    public static bool Active { get; private set; }

    public static IEnumerator Wrap(IEnumerator original)
    {
        var root=GameRoot.Instance;
        if(GameRoot.CurrentMode!=GameRoot.Mode.Offline) {
            while(original.MoveNext()) yield return original.Current;
            yield break;
        }
        owner=root;Active=true;previousScale=Time.timeScale;
        Time.timeScale=0;
        try {
            while(original.MoveNext()) {
                if(original.Current is IEnumerator stage) {
                    try {while(stage.MoveNext()) yield return stage.Current;}
                    finally {(stage as IDisposable)?.Dispose();}
                } else yield return original.Current;
            }
        } finally {
            (original as IDisposable)?.Dispose();
            Cancel(root);
        }
    }

    public static void Cancel(GameRoot root)
    {
        if(!ReferenceEquals(owner,root)) return;
        if(root && !GameRoot.IsPlaying) Time.timeScale=previousScale;
        owner=null;Active=false;forest.Clear();
    }

    public static void TreeAt(Vector3 position,int seed,int style)
    {
        if(!Active) {GameBootstrap.BuildTree(position,seed,style);return;}
        forest.Add(new Tree {position=position,seed=seed,style=style});
    }

    public static IEnumerator Prepare(GameRoot root)
    {
        var world=GameBootstrap.World;
        var buildings=Buildable.All.ToArray();
        int treeCount=forest.Count,total=Math.Max(1,treeCount+buildings.Length);
        int treesDone=0,modelsDone=0;
        var culler=UnityEngine.Object.FindFirstObjectByType<WorldCuller>();
        while(root && world && GameBootstrap.World==world && (treesDone<treeCount || modelsDone<buildings.Length)) {
            double deadline=Time.realtimeSinceStartupAsDouble+.006;
            if(treesDone<treeCount) {
                root.loadStage=Lang.T("Подготовка ландшафта","Preparing landscape");
                do {
                    var tree=forest[treesDone++];
                    GameBootstrap.BuildTree(tree.position,tree.seed,tree.style);
                } while(treesDone<treeCount && Time.realtimeSinceStartupAsDouble<deadline);
            } else {
                root.loadStage=Lang.T("Подготовка построек","Preparing buildings");
                do {
                    var b=buildings[modelsDone++];
                    if(!b) continue;
                    if(b.visualLevel!=b.Level) b.RebuildVisual();
                    if(culler) culler.PrimeBuilding(b);
                } while(modelsDone<buildings.Length && Time.realtimeSinceStartupAsDouble<deadline);
            }
            root.loadProgress=.1f+.87f*(treesDone+modelsDone)/total;
            yield return null;
        }
        forest.Clear();
        if(!root || !world || GameBootstrap.World!=world) yield break;
        root.loadStage=Lang.T("Подготовка первого кадра","Preparing first frame");
        root.loadProgress=.99f;
        if(culler && CullingSettings.Enabled) {
            culler.UpdateBody();
            var prepared=new HashSet<int>();
            foreach(var building in culler.lodMiddle) {
                if(!building || !prepared.Add(building.Type)) continue;
                Impostors.Budget=1;
                Impostors.Get(building.Type);
                if(Impostors.Budget==0) yield return null;
            }
            FieldSpriteClusters.Invalidate();
        }
        var camera=Camera.main;
        if(camera) {
            bool rendered=false;
            Camera.CameraCallback seen=c=>{ if(c==camera) rendered=true; };
            Camera.onPostRender+=seen;
            try {
                yield return null;
                if(!rendered) camera.Render();
            } finally {
                Camera.onPostRender-=seen;
            }
        }
        // Let the original ready transition run its normal updates and presentation
        // while it still owns the loading screen, before returning control to the player.
        Active=false;
    }
}
