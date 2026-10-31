// Two-tone cel shader for URP (forward). Reads vertex colour as albedo, so one material can draw a whole
// multi-coloured mesh. Receives main-light shadows; casts them via Lit's passes.
// If this ever fails to compile, ToonMaterials falls back to Sprites/Default and logs an error.
Shader "Ludo/Toon"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _ShadeColor ("Shade Colour", Color) = (0.6, 0.55, 0.75, 1)
        _Glow ("Glow (0 = sun lit, 1 = self lit)", Range(0, 1)) = 0
        _RimColor ("Rim Colour", Color) = (1, 1, 1, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadeColor;
                half _Glow;
                half4 _RimColor;
                half _RimStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
                half4 color : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.positionWS = p.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.shadowCoord = GetShadowCoord(p);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 n = normalize(IN.normalWS);
                Light mainLight = GetMainLight(IN.shadowCoord);

                half lit = dot(n, mainLight.direction) * mainLight.shadowAttenuation;
                half band = smoothstep(0.02h, 0.14h, lit);

                half3 albedo = IN.color.rgb * _BaseColor.rgb;
                half3 amb = SampleSH(n);
                half3 shadeCol = albedo * _ShadeColor.rgb * saturate(amb * 1.2h + 0.25h);
                half3 litCol = albedo * (mainLight.color + amb * 0.2h);

                half3 col = lerp(shadeCol, litCol, band);
                col = lerp(col, albedo, _Glow);

                half3 viewDir = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                half rim = pow(1.0h - saturate(dot(n, viewDir)), 3.0h) * _RimStrength;
                col += rim * _RimColor.rgb;

                return half4(col, 1.0h);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }

    FallBack Off
}
