using UnityEngine;

public static class FieldPresentation
{
    // Generated once by EngineerUI.Apply and reused by menus and the build catalogue.
    public static Texture2D Surface(int width,int height,int state,bool panel){
        var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
        var pixels=new Color32[width*height];
        Color top=panel?new Color(.105f,.14f,.17f):state==1?new Color(.19f,.35f,.38f):state==2?new Color(.085f,.19f,.21f):new Color(.15f,.20f,.24f);
        Color bottom=top*.74f;bottom.a=1;
        for(int y=0;y<height;y++){
            var shade=Color.Lerp(bottom,top,y/(float)Mathf.Max(1,height-1));
            for(int x=0;x<width;x++){
                Color c=shade;
                if(x==0||x==width-1||y==0||y==height-1)c=Color.Lerp(shade,Color.white,state==1?.28f:.12f);
                if(!panel && state!=0 && x<3)c=new Color(.37f,.83f,.70f);
                pixels[y*width+x]=c;
            }
        }
        texture.wrapMode=TextureWrapMode.Clamp;texture.SetPixels32(pixels);texture.Apply(false,true);return texture;
    }
}
