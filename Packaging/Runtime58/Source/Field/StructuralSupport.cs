using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class StructuralSupport : MonoBehaviour
{
    internal sealed class Region
    {
        internal MeshFilter mesh;
        internal Bounds bounds;
        internal List<int> cells;
    }

    MeshFilter[] meshes;
    readonly Dictionary<MeshFilter, float> foot = new Dictionary<MeshFilter, float>();
    bool initialized;

    internal static void Register(GameObject root, MeshFilter[] parts)
    {
        var support = root.GetComponent<StructuralSupport>() ?? root.AddComponent<StructuralSupport>();
        support.meshes = parts;
        support.initialized = false;
        support.foot.Clear();
    }

    internal static StructuralSupport BeforeHit(MeshFilter part)
    {
        if (!UISettings.RealisticDestruction || part.GetComponentInParent<Rigidbody>()) return null;
        var support = part.GetComponentInParent<StructuralSupport>();
        if (!support) {
            Register(part.gameObject, new[]{part});
            support = part.GetComponent<StructuralSupport>();
        }
        if (!support.initialized) support.RememberFeet();
        return support;
    }

    List<Region> Regions(bool intact)
    {
        var regions = new List<Region>();
        foreach (var mesh in meshes) {
            if (!mesh || !mesh.sharedMesh || !FieldGeometry.Surface(mesh)) continue;
            var part = mesh.GetComponent<BreakablePart>();
            if (!intact && part && part.AppendIslands(regions)) continue;
            regions.Add(new Region {mesh=mesh, bounds=WorldBounds(mesh.transform, mesh.sharedMesh.bounds)});
        }
        return regions;
    }

    internal static Bounds WorldBounds(Transform t, Bounds local)
    {
        var m=t.localToWorldMatrix;
        Vector3 dx=m.MultiplyVector(Vector3.right*local.extents.x);
        Vector3 dy=m.MultiplyVector(Vector3.up*local.extents.y);
        Vector3 dz=m.MultiplyVector(Vector3.forward*local.extents.z);
        Vector3 extents=new Vector3(Mathf.Abs(dx.x)+Mathf.Abs(dy.x)+Mathf.Abs(dz.x),
            Mathf.Abs(dx.y)+Mathf.Abs(dy.y)+Mathf.Abs(dz.y), Mathf.Abs(dx.z)+Mathf.Abs(dy.z)+Mathf.Abs(dz.z));
        return new Bounds(m.MultiplyPoint3x4(local.center),extents*2);
    }

    static List<List<Region>> Groups(List<Region> parts)
    {
        var groups = new List<List<Region>>();
        var seen = new bool[parts.Count];
        for (int i=0;i<parts.Count;i++) {
            if (seen[i]) continue;
            var group=new List<Region>{parts[i]};
            seen[i]=true;
            for (int head=0;head<group.Count;head++) {
                var a=group[head];
                var contact=a.bounds;
                contact.Expand(.18f);
                for (int j=0;j<parts.Count;j++) {
                    if (seen[j] || a.mesh==parts[j].mesh || !contact.Intersects(parts[j].bounds)) continue;
                    seen[j]=true;
                    group.Add(parts[j]);
                }
            }
            groups.Add(group);
        }
        return groups;
    }

    void RememberFeet()
    {
        initialized=true;
        // A model can contain assemblies mounted independently (e.g. suspended pipes).
        foreach (var group in Groups(Regions(true))) {
            float low=float.PositiveInfinity;
            foreach (var part in group) low=Mathf.Min(low,part.bounds.min.y);
            foreach (var part in group)
                if (part.bounds.min.y <= low+.12f) foot[part.mesh]=part.bounds.min.y-transform.position.y;
        }
    }

    internal void Resolve(Vector3 hit)
    {
        var owner=GetComponentInParent<Buildable>();
        if (owner && (owner.IsPuppet || owner.Health<=0 || owner.Building || owner.BeingMoved)) return;
        bool lostTurbineHead=false;
        foreach (var group in Groups(Regions(false))) {
            bool supported=false;
            foreach (var region in group) {
                if (foot.TryGetValue(region.mesh,out float height) && region.bounds.min.y<=transform.position.y+height+.12f) {
                    supported=true; break;
                }
            }
            if (supported) continue;
            var debris=PhysicalWreck.Create(group[0].bounds.center);
            foreach (var region in group) {
                var part=FieldGeometry.Damageable(region.mesh);
                if (!part) continue;
                if (owner && owner.Type==FieldGameplay.WindTurbineId && region.mesh.name=="Nacelle") lostTurbineHead=true;
                var snapshot=part.Extract(region.cells);
                debris.AddPart(region.mesh,snapshot);
            }
            debris.Release(hit);
        }
        if (lostTurbineHead && owner && owner.Health>0) owner.TakeDamage(owner.Health+1);
    }
}

