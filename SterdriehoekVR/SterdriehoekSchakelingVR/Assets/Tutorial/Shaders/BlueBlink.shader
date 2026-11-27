// Blauw pinkende shader voor alles wat de leerling in de tutorial moet gebruiken:
// knoppen op de controller, het blokje om vast te nemen, de doelcirkels op de vloer.
// Unlit, zodat de gloed overal even goed zichtbaar is, ook in donkere hoeken.
Shader "Sterdriehoek/BlueBlink"
{
    Properties
    {
        _BaseColor ("Basiskleur", Color) = (0.10, 0.30, 0.85, 1)
        _BlinkColor ("Pinkkleur", Color) = (0.35, 0.80, 1.00, 1)
        _Speed ("Snelheid (keer per seconde)", Float) = 1.5
        _Intensity ("Gloed", Float) = 1.6
        _RimPower ("Randgloed", Float) = 2.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _BlinkColor;
                float _Speed;
                float _Intensity;
                float _RimPower;
            CBUFFER_END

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
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                // Zachte puls tussen basiskleur en een felle, lichtblauwe gloed.
                float wave = 0.5 + 0.5 * sin(_Time.y * _Speed * 6.2831853);
                float pulse = smoothstep(0.15, 0.85, wave);

                float3 n = normalize(i.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                float rim = pow(1.0 - saturate(dot(n, viewDir)), _RimPower);

                float3 col = lerp(_BaseColor.rgb, _BlinkColor.rgb * _Intensity, pulse);
                col += rim * _BlinkColor.rgb * (0.4 + 0.6 * pulse);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
