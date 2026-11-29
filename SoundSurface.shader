// SynesthesiaVR/SoundSurface  (Universal Render Pipeline)
// Unlit surface that stays almost black until a sound wave sweeps over it.
// Put a material using this shader on your level geometry AND on the monster.
// Waves are fed in globally every frame by SynesthesiaPulseManager.
Shader "SynesthesiaVR/SoundSurface"
{
    Properties
    {
        _BaseColor    ("Ambient (keep near black)", Color) = (0.012, 0.012, 0.02, 1)
        _TrailFalloff ("Afterglow falloff", Range(0.2, 6)) = 1.2
        _TrailGain    ("Afterglow strength", Range(0, 1)) = 0.5
        _RimBoost     ("Edge glow boost", Range(0, 3)) = 1.2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "SoundSurface"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MAX_PULSES 12   // keep in sync with SynesthesiaPulseManager.MaxPulses

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half  _TrailFalloff;
                half  _TrailGain;
                half  _RimBoost;
            CBUFFER_END

            // Set globally every frame by SynesthesiaPulseManager.
            float4 _SynOrigins[MAX_PULSES];   // xyz = wave origin, w = current radius
            float4 _SynShape[MAX_PULSES];     // x = ring half-width, y = ripple frequency, z = fade, w = max radius
            float4 _SynColors[MAX_PULSES];    // rgb = color, a = intensity (0 = unused slot)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

                VertexPositionInputs pos = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = pos.positionCS;
                OUT.positionWS = pos.positionWS;
                OUT.normalWS   = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);

                float3 glow = 0;

                for (int i = 0; i < MAX_PULSES; i++)
                {
                    float4 tint = _SynColors[i];
                    if (tint.a < 0.001) continue;                        // unused slot (cheap: uniform branch)

                    float4 org = _SynOrigins[i];
                    float4 shp = _SynShape[i];

                    float dist   = distance(IN.positionWS, org.xyz);
                    float behind = org.w - dist;                         // > 0: the wave has already swept past here

                    float front  = smoothstep(0.0, 1.0, saturate(1.0 - abs(behind) / max(shp.x, 0.001)));
                    float trail  = step(0.0, behind) * exp(-max(behind, 0.0) * _TrailFalloff);
                    float ripple = 0.5 + 0.5 * cos(behind * shp.y);      // ripples trail the front: low pitch = broad, high = fine
                    float reach  = saturate(1.0 - org.w / max(shp.w, 0.001));   // wave dims as it travels outward

                    float amount = (front + trail * ripple * _TrailGain) * shp.z * tint.a * (0.4 + 0.6 * reach);
                    glow += tint.rgb * amount;
                }

                // Edges glow a little brighter so silhouettes (and the monster) read in the dark.
                float3 viewDir = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float  rim     = pow(1.0 - saturate(dot(normalize(IN.normalWS), viewDir)), 3.0);
                glow *= 1.0 + rim * _RimBoost;

                return half4(_BaseColor.rgb + (half3)glow, 1.0h);
            }
            ENDHLSL
        }
    }
}
