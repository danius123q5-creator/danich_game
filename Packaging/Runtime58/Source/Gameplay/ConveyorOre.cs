using UnityEngine;

internal static class ConveyorOre
{
    static Mesh mesh;
    static Material material;
    internal static Transform[] Create(Transform belt) {
        if(!mesh) {
            // An uneven ironstone nodule with a broken, angular crown.
            var vertices=new[]{new Vector3(-.2f,-.1f,-.13f),new Vector3(.16f,-.1f,-.16f),
                new Vector3(.23f,-.08f,.07f),new Vector3(.03f,-.1f,.21f),new Vector3(-.21f,-.08f,.12f),
                new Vector3(-.12f,.09f,-.08f),new Vector3(.09f,.14f,-.03f),new Vector3(-.02f,.06f,.15f)};
            int[] faces={0,5,1,1,5,6,1,6,2,2,6,7,2,7,3,3,7,4,4,7,5,4,5,0,5,7,6,0,1,2,0,2,3,0,3,4};
            var flat=new Vector3[faces.Length];
            for(int i=0;i<faces.Length;i++){flat[i]=vertices[faces[i]];faces[i]=i;}
            mesh=new Mesh{name="Iron ore"};mesh.vertices=flat;mesh.triangles=faces;mesh.RecalculateNormals();
            material=new Material(GameBootstrap.StdShader()){name="Ironstone",color=new Color(.40f,.25f,.15f),enableInstancing=true};
        }
        var pieces=new Transform[2];
        for(int i=0;i<pieces.Length;i++) {
            var rock=new GameObject("Ore");rock.transform.SetParent(belt,false);
            rock.AddComponent<MeshFilter>().sharedMesh=mesh;
            rock.AddComponent<MeshRenderer>().sharedMaterial=material;
            rock.transform.localRotation=Quaternion.Euler(0,37+i*93,0);
            pieces[i]=rock.transform;
        }
        return pieces;
    }
}
