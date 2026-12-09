using System.Collections.Generic;
using UnityEngine;

public sealed class PhysicalWreck : MonoBehaviour
{
    const int MaxBodies = 80;
    static readonly Queue<PhysicalWreck> recent = new Queue<PhysicalWreck>();
    readonly List<Mesh> owned = new List<Mesh>();
    readonly List<Material> ownedMaterials = new List<Material>();
    internal static void ClearAll()
    {
        while(recent.Count>0) {
            var wreck=recent.Dequeue();
            if(wreck) {wreck.gameObject.SetActive(false);Destroy(wreck.gameObject);}
        }
    }
    internal static PhysicalWreck Create(Vector3 center)
    {
        while (recent.Count > 0 && !recent.Peek()) recent.Dequeue();
        if (recent.Count >= MaxBodies) {
            var oldest = recent.Dequeue();
            if (oldest) { oldest.gameObject.SetActive(false); Destroy(oldest.gameObject); }
        }
        var root = new GameObject("Falling structure");
        root.layer = 2;
        root.transform.SetParent(GameBootstrap.World, false);
        root.transform.position = center;
        var wreck = root.AddComponent<PhysicalWreck>();
        recent.Enqueue(wreck);
        return wreck;
    }

    internal void AddPart(MeshFilter source, Mesh snapshot, bool copyMaterials=false)
    {
        var renderer = source.GetComponent<MeshRenderer>();
        if (!renderer || !snapshot || snapshot.vertexCount == 0) { if(snapshot) Destroy(snapshot); return; }
        owned.Add(snapshot);
        var piece = new GameObject(source.name);
        piece.layer = 2;
        piece.transform.SetParent(transform, false);
        piece.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        piece.transform.localScale = source.transform.lossyScale;
        piece.AddComponent<MeshFilter>().sharedMesh = snapshot;
        var materials=renderer.sharedMaterials;
        if(copyMaterials) {
            for(int i=0;i<materials.Length;i++) if(materials[i]) {
                materials[i]=new Material(materials[i]);
                ownedMaterials.Add(materials[i]);
            }
        }
        piece.AddComponent<MeshRenderer>().sharedMaterials = materials;
        var box = piece.AddComponent<BoxCollider>();
        box.center = snapshot.bounds.center;
        box.size = Vector3.Max(snapshot.bounds.size, Vector3.one * .015f);
    }

    internal void Release(Vector3 hit)
    {
        if (owned.Count == 0) { Destroy(gameObject); return; }
        var body = gameObject.AddComponent<Rigidbody>();
        body.mass = Mathf.Clamp(owned.Count * 16f, 4f, 600f);
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        var push = Vector3.ProjectOnPlane(body.worldCenterOfMass - hit, Vector3.up);
        if (push.sqrMagnitude < .01f) push = transform.right;
        body.angularVelocity = Vector3.Cross(Vector3.up, push.normalized) * .32f;
        Destroy(gameObject, 18f);
    }

    public static void DropModel(Transform model, Vector3 hit)
    {
        var wreck = Create(model.position);
        foreach (var mesh in model.GetComponentsInChildren<MeshFilter>())
            if (mesh.sharedMesh && mesh.GetComponent<MeshRenderer>() && !mesh.GetComponent<TextMesh>())
                wreck.AddPart(mesh, Instantiate(mesh.sharedMesh));
        wreck.Release(hit);
    }

    public static void DropMesh(MeshFilter source, Mesh snapshot, Vector3 hit)
    {
        var wreck = Create(source.transform.TransformPoint(snapshot.bounds.center));
        wreck.AddPart(source,snapshot,true);
        wreck.Release(hit);
    }

    void OnDestroy()
    {
        foreach (var mesh in owned) if (mesh) Destroy(mesh);
        foreach (var material in ownedMaterials) if (material) Destroy(material);
    }
}

