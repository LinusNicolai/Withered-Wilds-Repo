// Gräset på ängen och i skogen. Stråna vajar i vinden och krymper långt bort, så att kanten inte syns.
// Ändra vinden på materialet World/Materials/World_Meadow.
Shader "Withered Wilds/Meadow Grass"
{
    Properties
    {
        [MainTexture] _BaseMap ("Colors", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _WindStrength ("Wind Strength", Range(0, 0.5)) = 0.14
        _WindSpeed ("Wind Speed", Range(0, 5)) = 1.5
        _FadeStart ("Fade Start (meters)", Float) = 52
        _FadeEnd ("Fade End (meters)", Float) = 70
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        HLSLINCLUDE

        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float _WindStrength;
            float _WindSpeed;
            float _FadeStart;
            float _FadeEnd;
        CBUFFER_END

        // Flyttar en punkt på strået: vind upptill, stilla vid marken
        float3 MoveInWind(float3 positionOS)
        {
            float3 plantPosition = TransformObjectToWorld(float3(0, 0, 0));
            float distanceToCamera = distance(plantPosition, _WorldSpaceCameraPos);
            float plantSize = 1.0 - smoothstep(_FadeStart, _FadeEnd, distanceToCamera);

            float height = max(positionOS.y, 0.0);
            positionOS.y *= plantSize;

            float3 positionWS = TransformObjectToWorld(positionOS);

            // En stor långsam våg över hela fältet och en liten snabb darrning
            float time = _Time.y * _WindSpeed;
            float bigWave = sin(time + positionWS.x * 0.16 + positionWS.z * 0.11);
            float smallWave = sin(time * 2.7 + positionWS.x * 1.3 + positionWS.z * 1.7);
            float sway = (bigWave * 0.7 + 0.35 + smallWave * 0.25) * _WindStrength * height * height * 2.0;

            positionWS.x += sway * plantSize;
            positionWS.z += sway * plantSize * 0.6;

            return positionWS;
        }

        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForwardOnly" }

            Cull Off
            ZWrite On

            HLSLPROGRAM

            #pragma target 3.0
            #pragma vertex GrassVertex
            #pragma fragment GrassFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings GrassVertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionWS = MoveInWind(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);

                return output;
            }

            half4 GrassFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;

                // Alla strån får samma ljus som marken. Då ser fältet mjukt och jämnt ut
                half3 normalWS = half3(0, 1, 0);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = color;
                surfaceData.alpha = 1;
                surfaceData.occlusion = 1;
                surfaceData.normalTS = half3(0, 0, 1);

                half4 result = UniversalFragmentBlinnPhong(inputData, surfaceData);
                result.rgb = MixFog(result.rgb, input.fogFactor);
                result.a = 1;

                return result;
            }

            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            Cull Off
            ZWrite On
            ColorMask R

            HLSLPROGRAM

            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthVertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformWorldToHClip(MoveInWind(input.positionOS.xyz));

                return output;
            }

            half DepthFragment(Varyings input) : SV_Target
            {
                return input.positionCS.z;
            }

            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }

            Cull Off
            ZWrite On

            HLSLPROGRAM

            #pragma target 3.0
            #pragma vertex DepthVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthVertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = TransformWorldToHClip(MoveInWind(input.positionOS.xyz));

                return output;
            }

            half4 DepthNormalsFragment(Varyings input) : SV_Target
            {
                return half4(0, 1, 0, 0);
            }

            ENDHLSL
        }
    }

    Fallback Off
}
