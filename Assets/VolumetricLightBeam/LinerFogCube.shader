// Unity URP 3D. Assign to Unity's default Cube and scale its Transform.
// The lamp end is local +Y. Enable Depth Texture on the active URP Asset.
// The Universal Renderer must supply depth before it draws transparent objects.
Shader "False Exit/Local Linear Fog"
{
    Properties
    {
        [HDR][MainColor] _FogColor ("Fog Color (A = Max Opacity)", Color) = (0.09, 0.84, 0.94, 0.90)
        _Brightness ("Brightness", Range(0, 4)) = 1.15
        _FogDistance ("Full Fog Distance (m)", Float) = 0.95
        _FadeDown ("Fade Down", Range(0, 1)) = 1.0
        _TopWidth ("Width at Top", Range(0.25, 1)) = 0.76
        _SideSoftness ("Side Softness", Range(0.01, 1)) = 0.22
        _EndSoftness ("End Softness", Range(0.002, 0.45)) = 0.018
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-10"
            "DisableBatching" = "True"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "LocalFog"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            // Each pixel needs one ray, including when the camera is inside the cube.
            // The fragment shader clips that ray to opaque scene depth.
            Cull Front
            ZWrite Off
            ZTest Always
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _FogColor;
                float _Brightness;
                float _FogDistance;
                float _FadeDown;
                float _TopWidth;
                float _SideSoftness;
                float _EndSoftness;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                return output;
            }

            // Return the part of [0,1] that lies inside the centered, unit-sized mesh.
            float2 ClipToUnitCube(float3 origin, float3 delta)
            {
                float3 axisSign = step(0.0, delta) * 2.0 - 1.0;
                float3 inverseDelta = axisSign / max(abs(delta), 1e-7);
                float3 sideA = (-0.5 - origin) * inverseDelta;
                float3 sideB = ( 0.5 - origin) * inverseDelta;
                float3 nearSides = min(sideA, sideB);
                float3 farSides  = max(sideA, sideB);
                float entry = max(0.0, max(nearSides.x, max(nearSides.y, nearSides.z)));
                float exitT = min(1.0, min(farSides.x,  min(farSides.y,  farSides.z)));
                return float2(entry, exitT);
            }

            float FogWeight(float3 positionOS)
            {
                float down = saturate(0.5 - positionOS.y);
                float halfWidth = 0.5 * lerp(_TopWidth, 1.0, down);
                float sideDistance = halfWidth - max(abs(positionOS.x), abs(positionOS.z));
                float sideMask = smoothstep(0.0, halfWidth * _SideSoftness, sideDistance);
                float capMask = smoothstep(0.0, _EndSoftness, min(down, 1.0 - down));
                return sideMask * capMask * (1.0 - down * _FadeDown);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;
                float rawSceneDepth = SampleSceneDepth(uv);
                // The closer of the opaque surface and the cube's exit ends the ray.
                // Even a sky pixel gets a finite endpoint from the exit face.
                #if UNITY_REVERSED_Z
                    float endDepth = max(rawSceneDepth, input.positionCS.z);
                #else
                    float rawEnd = min(rawSceneDepth, input.positionCS.z);
                    float endDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawEnd);
                #endif
                float3 nearWS = ComputeWorldSpacePosition(uv, UNITY_NEAR_CLIP_VALUE, UNITY_MATRIX_I_VP);
                float3 endWS = ComputeWorldSpacePosition(uv, endDepth, UNITY_MATRIX_I_VP);
                float3 nearOS = TransformWorldToObject(nearWS);
                float3 deltaOS = TransformWorldToObject(endWS) - nearOS;
                float2 interval = ClipToUnitCube(nearOS, deltaOS);
                if (interval.y <= interval.x)
                    return half4(0, 0, 0, 0);

                float3 entryOS = nearOS + deltaOS * interval.x;
                float span = interval.y - interval.x;
                float3 spanOS = deltaOS * span;
                float lengthMeters = length(endWS - nearWS) * span;

                // Midpoints avoid sampling a cube face directly. Opacity accumulates
                // linearly with the number of visible, density-weighted world meters.
                const int sampleCount = 8;
                float weightSum = 0.0;
                [unroll] for (int i = 0; i < sampleCount; ++i)
                {
                    float fraction = (i + 0.5) / sampleCount;
                    weightSum += FogWeight(entryOS + spanOS * fraction);
                }
                float effectiveMeters = lengthMeters * (weightSum / sampleCount);
                float opacity = saturate(effectiveMeters / max(_FogDistance, 0.001)) * saturate(_FogColor.a);
                return half4(_FogColor.rgb * (_Brightness * opacity), opacity);
            }
            ENDHLSL
        }
    }
    FallBack Off
}



