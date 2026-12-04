using System;
using UnityEngine;

public static class FieldWinterRoute
{
    // Keep the original five region IDs so existing station, bridge and salt-flat logic stays valid.
    static readonly int[] order={0,5,1,6,2,8,3,7,4};
    static readonly float[] starts={0,5000,10000,20200,24000,33000,41500,48000,55500};
    const float Fade=850;
    static Texture2D snow,ice;

    static int Section(float z)
    {
        for(int i=starts.Length-1;i>0;i--) if(z>=starts[i]) return i;
        return 0;
    }
    public static int Region(float z) {return order[Section(z)];}
    public static bool WinterChunk(int chunk) {return Region((chunk+.5f)*320)>=5;}
    public static bool LakeAtChunkOrigin(float origin){return Region(origin+160)==8;}
    public static float Blend(float z,out int left,out int right)
    {
        int i=Section(z);
        int boundary=(i>0 && z<starts[i]+Fade)?i:i+1;
        if(boundary<starts.Length && Mathf.Abs(z-starts[boundary])<=Fade) {
            left=order[boundary-1];right=order[boundary];
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(starts[boundary]-Fade,starts[boundary]+Fade,z));
        }
        left=right=order[i];return 0;
    }
    static T[] Append<T>(T[] current,params T[] values)
    {
        int n=current.Length;Array.Resize(ref current,n+values.Length);Array.Copy(values,0,current,n,values.Length);return current;
    }
    public static void Extend(ref string[] names,ref Color[] ridge,ref Color[] floor,ref Color[] haze,ref float[] scale)
    {
        names=Append(names,"Снежные равнины","Снежные скалы","Снежные горы","Ледовое озеро");
        ridge=Append(ridge,new Color(.86f,.91f,.96f),new Color(.54f,.63f,.73f),new Color(.90f,.94f,1),new Color(.79f,.88f,.93f));
        floor=Append(floor,new Color(.93f,.96f,1),new Color(.81f,.88f,.93f),new Color(.87f,.93f,.98f),new Color(.52f,.79f,.88f));
        haze=Append(haze,new Color(.77f,.83f,.89f),new Color(.64f,.72f,.82f),new Color(.63f,.75f,.88f),new Color(.74f,.88f,.91f));
        scale=Append(scale,.16f,1.06f,1.75f,.055f);
    }

    // Both visual and collision meshes call Height with the same world coordinates at chunk seams.
    public static float Relief(float original,float x,float z,int side)
    {
        if(z<starts[1]-Fade || x<38) return original;
        int a,b;float mix=Blend(z,out a,out b);
        if(a<5 && b<5) return original;
        return Mathf.Lerp(WinterHeight(a,original,x,z,side),WinterHeight(b,original,x,z,side),mix);
    }
    static float WinterHeight(int region,float h,float x,float z,int side)
    {
        float edge=Mathf.Clamp01((x-38)/80);
        switch(region) {
            case 5:return h*.20f+edge*(1.5f+Mathf.Sin(z*.011f+x*.027f)*1.4f);
            case 6:return h*.62f+edge*5*Mathf.Floor(Mathf.PerlinNoise(x*.022f,z*.009f+side)*5);
            case 7:
                float crest=1-Mathf.Abs(2*Mathf.PerlinNoise(x*.006f+side*12,z*.0038f)-1);
                float foothill=Mathf.SmoothStep(0,1,Mathf.InverseLerp(48,235,x));
                return h*(.11f+.48f*foothill)+foothill*crest*crest*145;
            case 8:return Mathf.Lerp(h,-.12f,Mathf.Clamp01((x-38)/6))+
                Mathf.Clamp01((x-180)/95)*9*Mathf.PerlinNoise(x*.018f,z*.006f);
            default:return h;
        }
    }

    static int Hash(int x,int y) {unchecked {int h=x*374761393+y*668265263;return (h^(h>>13))*1274126177;}}
    static Texture2D Tile(bool frozen)
    {
        const int n=128;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true){name=frozen?"Route ice fissures":"Route wind-packed snow",wrapMode=TextureWrapMode.Repeat,anisoLevel=4};
        var colors=new Color32[n*n];
        for(int y=0;y<n;y++) for(int x=0;x<n;x++) {
            float grain=(Hash(x,y)&255)/255f;
            float wave=Mathf.Sin(2*Mathf.PI*(y*3f/n+.2f*Mathf.Sin(2*Mathf.PI*x/n)));
            float value=.92f+.012f*wave+.047f*grain;
            if(frozen) {
                float first=10,second=10;
                for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++) {
                    int cx=x/32+i,cy=y/32+j,seed=Hash(cx&3,cy&3);
                    float dx=x/32f-(cx+.15f+.7f*(seed&255)/255f);
                    float dy=y/32f-(cy+.15f+.7f*((seed>>8)&255)/255f);
                    float dist=dx*dx+dy*dy;
                    if(dist<first){second=first;first=dist;}else second=Mathf.Min(second,dist);
                }
                value=Mathf.Lerp(.79f+.035f*grain,.96f,1-Mathf.SmoothStep(0,1,Mathf.Clamp01((second-first)*28)));
            }
            colors[y*n+x]=new Color(value,value,Mathf.Min(1,value+.025f),1);
        }
        tex.SetPixels32(colors);tex.Apply(true,true);return tex;
    }
    public static void Paint(Renderer renderer,MaterialPropertyBlock properties,int chunk,bool floor)
    {
        int region=Region((chunk+.5f)*320);
        if(region>=5) {
            if(!snow) snow=Tile(false);
            bool lake=floor && region==8;
            if(lake && !ice) ice=Tile(true);
            properties.SetTexture("_MainTex",lake?ice:snow);
            properties.SetTexture("_BaseMap",lake?ice:snow);
            properties.SetFloat("_Glossiness",lake?.85f:.14f);
            properties.SetFloat("_Smoothness",lake?.85f:.14f);
            properties.SetFloat("_BumpScale",lake?.04f:.16f);
        }
        renderer.SetPropertyBlock(properties);
    }
}
