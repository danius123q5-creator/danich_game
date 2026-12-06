using UnityEngine;
using UnityEngine.Rendering;

// All jets and impacts in a world share these three bounded particle buffers.
public sealed class WeaponFireVisuals : MonoBehaviour
{
    static WeaponFireVisuals instance;
    static Material material;
    ParticleSystem fire, smoke, sparks;
    readonly System.Random random = new System.Random(7319);

    static WeaponFireVisuals At(Vector3 point, float reach)
    {
        Camera camera = NearEffects.Camera;
        if (!GameBootstrap.World || !camera) return null;
        if (!NearEffects.Visible(point, reach)) return null;
        if (instance && instance.transform.parent == GameBootstrap.World) return instance;
        var root = new GameObject("Fire and impact particles");
        root.transform.SetParent(GameBootstrap.World, false);
        instance = root.AddComponent<WeaponFireVisuals>();
        return instance;
    }

    void Awake()
    {
        if (!material) material = MakeMaterial();
        fire = CreateLayer("Flame", 1400, new Color(1f, .98f, .71f), new Color(1f, .46f, .045f),
            new Color(.72f, .075f, .008f), .85f, 1.65f);
        smoke = CreateLayer("Smoke", 500, new Color(.49f, .32f, .21f), new Color(.29f, .24f, .22f),
            new Color(.24f, .24f, .25f), .39f, 2.3f);
        sparks = CreateLayer("Sparks", 500, new Color(1f, 1f, .88f), new Color(1f, .72f, .13f),
            new Color(1f, .24f, .025f), 1f, .45f);
        var streaks = sparks.GetComponent<ParticleSystemRenderer>();
        streaks.renderMode = ParticleSystemRenderMode.Stretch;
        streaks.lengthScale = 1.5f;
        streaks.velocityScale = .028f;
    }

    readonly ParticleSystem.Particle[] visibilityBuffer = new ParticleSystem.Particle[1400];

    void LateUpdate()
    {
        Cull(fire);
        Cull(smoke);
        Cull(sparks);
    }

    void Cull(ParticleSystem layer)
    {
        if (!layer || layer.particleCount == 0) return;
        int count = layer.GetParticles(visibilityBuffer);
        bool changed = false;
        for (int i = 0; i < count; i++)
        {
            if (NearEffects.Visible(visibilityBuffer[i].position, visibilityBuffer[i].startSize)) continue;
            visibilityBuffer[i].remainingLifetime = -1f;
            changed = true;
        }
        if (changed) layer.SetParticles(visibilityBuffer, count);
    }

    static Material MakeMaterial()
    {
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.name = "Turbulent flame";
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) / size, v = (y + .5f) / size;
            float r = 2f * Mathf.Sqrt((u-.5f)*(u-.5f) + (v-.5f)*(v-.5f));
            float broad = Mathf.PerlinNoise(11f + 5f*u, 27f + 5f*v);
            float detail = Mathf.PerlinNoise(9f + 15f*u, 6f + 15f*v);
            float edge = Mathf.Clamp01((.86f + .43f*(broad-.5f) + .18f*(detail-.5f) - r) * 3.3f);
            float heat = Mathf.Clamp01(1.17f - r*.72f + .44f*(broad-.5f));
            pixels[y*size+x] = new Color(1f, .78f+.22f*heat, .62f+.38f*heat, edge*edge*(.55f+.45f*detail));
        }
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return new Material(Shader.Find("Sprites/Default")) { name = "Soft fire sprites", mainTexture = texture };
    }

    ParticleSystem CreateLayer(string label, int cap, Color hot, Color middle, Color end, float opacity, float growth)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var ps = child.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles = cap;
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.enabled = false;
        var color = ps.colorOverLifetime; color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(hot,0), new GradientColorKey(middle,.42f), new GradientColorKey(end,1) },
            new[] { new GradientAlphaKey(.85f*opacity,0),new GradientAlphaKey(opacity,.21f),new GradientAlphaKey(.7f*opacity,.64f),new GradientAlphaKey(0,1) });
        color.color = gradient;
        var sizes = ps.sizeOverLifetime; sizes.enabled = true;
        sizes.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0,.48f,1,growth));
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.maxParticleSize = .8f;
        ps.Play();
        return ps;
    }

    float Range(float min, float max) { return Mathf.Lerp(min, max, (float)random.NextDouble()); }

    void Emit(ParticleSystem ps, Vector3 p, Vector3 v, float size, float life)
    {
        var data = new ParticleSystem.EmitParams {
            position = p, velocity = v, startSize = size, startLifetime = life,
            rotation = Range(0,360), angularVelocity = Range(-75,75), startColor = Color.white
        };
        ps.Emit(data, 1);
    }

    public static bool Jet(Transform nozzle, float reach, int count)
    {
        Vector3 mouth = nozzle.TransformPoint(new Vector3(0,1.05f,1.37f));
        var fx = At(mouth,reach);
        if (!fx) return false;
        Vector3 axis = nozzle.forward, side = nozzle.right;
        for (int n=0; n<count; n++)
        {
            float life = fx.Range(.35f,.47f);
            Vector3 spread = side*fx.Range(-.12f,.12f) + Vector3.up*fx.Range(-.045f,.15f);
            Vector3 velocity = (axis + spread) * ((reach-1.3f) / life);
            // The small bright core and wider rolling outer flame start together at the mouth.
            fx.Emit(fx.fire, mouth + axis*fx.Range(0,.45f), velocity, fx.Range(1.05f,1.85f),life);
            fx.Emit(fx.fire, mouth, axis*reach*2.6f + spread*3,fx.Range(.30f,.57f),.15f);
            if (fx.random.Next(5)==0)
                fx.Emit(fx.sparks,mouth,velocity*.75f + Vector3.up*fx.Range(1,4),fx.Range(.07f,.13f),life*1.5f);
            if (fx.random.Next(9)==0)
                fx.Emit(fx.smoke,mouth+axis*reach*.57f,axis*fx.Range(2,5)+Vector3.up*fx.Range(2,4),fx.Range(.7f,1.25f),.95f);
        }
        return true;
    }

    public static void Impact(Vector3 position, float radius)
    {
        float size = Mathf.Clamp(radius*.52f, 2f, 8f);
        var fx = At(position,size);
        if (!fx) return;
        Vector3 center = position + Vector3.up*.28f;
        fx.Emit(fx.fire,center,Vector3.up*.6f,size*1.9f,.19f);
        for (int i=0; i<23; i++)
        {
            Vector3 direction = new Vector3(fx.Range(-1,1),fx.Range(-.12f,1.1f),fx.Range(-1,1)).normalized;
            fx.Emit(fx.fire,center+direction*size*.11f,direction*size*fx.Range(1.3f,3.8f),size*fx.Range(.52f,1.04f),fx.Range(.32f,.73f));
            fx.Emit(fx.sparks,center,direction*size*fx.Range(3,7),fx.Range(.07f,.18f),fx.Range(.28f,.81f));
            if (i%3==0)
                fx.Emit(fx.smoke,center+direction*size*.35f,direction*size*.9f+Vector3.up*1.7f,size*fx.Range(.65f,1.05f),fx.Range(.9f,1.7f));
        }
    }
}
