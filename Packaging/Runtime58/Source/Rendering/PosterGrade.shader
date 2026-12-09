Shader "Hidden/ZombieEngineer/PosterGrade"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZTest Always ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment grade
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Daylight;
            float3 pigment(float2 uv)
            {
                float3 c = max(0, tex2D(_MainTex, uv).rgb);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = LinearToGammaSpace(c);
                #endif
                return c;
            }
            float luminance(float3 c) { return dot(c, float3(.24,.62,.14)); }
            float4 grade(v2f_img i) : SV_Target
            {
                float2 d = abs(_MainTex_TexelSize.xy) * clamp(_MainTex_TexelSize.w / 640., 1.15, 2.4);
                float3 c = pigment(i.uv);
                float y = luminance(c);
                float3 a = pigment(i.uv + d * float2(-1,-1));
                float3 b = pigment(i.uv + d * float2( 1,-1));
                float3 e = pigment(i.uv + d * float2(-1, 1));
                float3 f = pigment(i.uv + d * float2( 1, 1));
                // Bilateral averaging joins close values into paint masses without smearing silhouettes.
                float4 delta = float4(luminance(a),luminance(b),luminance(e),luminance(f)) - y;
                float4 w = saturate(1. - abs(delta) * 11.);
                c = (c * 2. + a*w.x + b*w.y + e*w.z + f*w.w) / (2. + dot(w,float4(1,1,1,1)));
                y = luminance(c);
                float edge = max(max(delta.x,delta.y),max(delta.z,delta.w));
                float ink = smoothstep(.055,.245,edge);
                float band = y * 15.;
                float steps = (floor(band) + smoothstep(.22,.78,frac(band))) / 15.;
                c += (steps-y) * .68;
                float shadow = 1.-smoothstep(.10,.60,y);
                float sun = smoothstep(.42,.91,y);
                c = lerp(y.xxx, c, 1.14);
                c = (c-.42)*1.12+.42;
                c += _Daylight * (float3(-.025,.002,.058)*shadow + float3(.083,.027,-.06)*sun);
                float foliage = smoothstep(.10,.40,c.g-c.b) * smoothstep(-.05,.14,c.g-c.r);
                c = lerp(c, lerp(y.xxx,c,.76) * float3(.98,.94,.96), foliage);
                float3 dark = float3(.060,.078,.099);
                c = lerp(c, min(c,dark), ink * lerp(.34,.72,_Daylight));
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = GammaToLinearSpace(max(c,0.));
                #endif
                return float4(max(0,c),1);
            }
            ENDCG
        }
    }
}
