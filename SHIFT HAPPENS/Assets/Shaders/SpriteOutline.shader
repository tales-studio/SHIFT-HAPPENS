Shader "Custom/SpriteOutline"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        _OutlineThickness ("Outline Thickness (Screen Pixels)", Range(0, 64)) = 8
        [Toggle] _OutlineEnabled ("Outline Enabled", Float) = 0
        [Toggle] _OutlineOnly ("Outline Only", Float) = 0
        _SweepColor ("Sweep Color", Color) = (1, 1, 1, 1)
        _SweepSpeed ("Sweep Speed (Turns Per Second)", Float) = 0.12
        _SweepLength ("Sweep Length (Fraction Of Turn)", Range(0.01, 1)) = 0.3
        _SweepBaseAlpha ("Outline Opacity Outside Sweep", Range(0, 1)) = 0.35
        _EdgeColor ("Edge Color", Color) = (0.12, 0.1, 0.1, 0.85)
        _EdgeThickness ("Edge Thickness (Screen Pixels)", Range(0, 16)) = 2.5
        [HideInInspector] _SpriteUVRect ("Sprite UV Rect", Vector) = (0, 0, 1, 1)
        [HideInInspector] _SpriteBounds ("Sprite Bounds", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
            "CanUseSpriteAtlas" = "True"
            "DisableBatching" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _OutlineColor;
                float _OutlineThickness;
                float _OutlineEnabled;
                float _OutlineOnly;
                half4 _SweepColor;
                float _SweepSpeed;
                float _SweepLength;
                float _SweepBaseAlpha;
                half4 _EdgeColor;
                float _EdgeThickness;
                float4 _SpriteUVRect;
                float4 _SpriteBounds;
            CBUFFER_END

            #define DIRECTION_COUNT 12
            #define RING_COUNT 3

            static const float2 Directions[DIRECTION_COUNT] =
            {
                float2( 1.0000,  0.0000), float2( 0.8660,  0.5000), float2( 0.5000,  0.8660),
                float2( 0.0000,  1.0000), float2(-0.5000,  0.8660), float2(-0.8660,  0.5000),
                float2(-1.0000,  0.0000), float2(-0.8660, -0.5000), float2(-0.5000, -0.8660),
                float2( 0.0000, -1.0000), float2( 0.5000, -0.8660), float2( 0.8660, -0.5000)
            };

            float WorldUnitsPerPixel(float3 positionWS)
            {
                float w = TransformWorldToHClip(positionWS).w;
                return 2.0 * w / (_ScreenParams.y * abs(UNITY_MATRIX_P._m11));
            }

            float2 ObjectScale()
            {
                return float2(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21));
            }

            bool HasSpriteBounds()
            {
                return _SpriteBounds.z > 0 && _SpriteBounds.w > 0;
            }

            half SampleAlpha(float2 uv)
            {
                float2 inside = step(_SpriteUVRect.xy, uv) * step(uv, _SpriteUVRect.zw);
                return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).a * inside.x * inside.y;
            }

            half SweepIntensity(float2 uv)
            {
                float2 center = (_SpriteUVRect.xy + _SpriteUVRect.zw) * 0.5;
                float2 size = max(_SpriteUVRect.zw - _SpriteUVRect.xy, 0.0001);
                float2 d = (uv - center) / size;
                float angle01 = atan2(d.y, d.x) / TWO_PI;
                float head01 = -_Time.y * _SweepSpeed;
                float behind = frac(angle01 - head01);
                half tail = saturate(1.0 - behind / max(_SweepLength, 0.0001));
                half lead = saturate((behind - 0.98) / 0.02);
                return max(tail * tail, lead);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionOS = input.positionOS.xyz;
                float2 uv = TRANSFORM_TEX(input.uv, _MainTex);

                if (_OutlineEnabled > 0.5 && HasSpriteBounds())
                {
                    float3 positionWS = TransformObjectToWorld(positionOS);
                    float2 paddingOS = (_OutlineThickness + _EdgeThickness + 2.0) * WorldUnitsPerPixel(positionWS) / max(ObjectScale(), 0.0001);
                    float2 direction = sign(positionOS.xy - _SpriteBounds.xy);
                    float2 uvPerUnit = (_SpriteUVRect.zw - _SpriteUVRect.xy) / (2.0 * _SpriteBounds.zw);

                    positionOS.xy += direction * paddingOS;
                    uv += direction * paddingOS * uvPerUnit;
                }

                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 inside = step(_SpriteUVRect.xy, input.uv) * step(input.uv, _SpriteUVRect.zw);
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color * inside.x * inside.y;
                float2 screenPixel = float2(length(ddx(input.uv)), length(ddy(input.uv)));

                if (_OutlineEnabled <= 0.5 || sprite.a >= 0.99)
                    return _OutlineOnly > 0.5 ? half4(0, 0, 0, 0) : sprite;

                half neighbourAlpha = 0;
                float2 offset = screenPixel * _OutlineThickness;

                [unroll]
                for (int ring = 1; ring <= RING_COUNT; ring++)
                {
                    float2 ringOffset = offset * (ring / (float)RING_COUNT);

                    [unroll]
                    for (int i = 0; i < DIRECTION_COUNT; i++)
                    {
                        neighbourAlpha = max(neighbourAlpha, SampleAlpha(input.uv + Directions[i] * ringOffset));
                    }
                }

                half outerAlpha = neighbourAlpha;
                float2 edgeOffset = screenPixel * (_OutlineThickness + _EdgeThickness);

                [unroll]
                for (int j = 0; j < DIRECTION_COUNT; j++)
                {
                    outerAlpha = max(outerAlpha, SampleAlpha(input.uv + Directions[j] * edgeOffset));
                }

                half sweep = SweepIntensity(input.uv);
                half visibility = (1 - sprite.a) * lerp(_SweepBaseAlpha, 1.0, sweep);
                half fillAlpha = neighbourAlpha * _OutlineColor.a * visibility;
                half edgeAlpha = saturate(outerAlpha - neighbourAlpha) * _EdgeColor.a * visibility;
                half3 fillColor = lerp(_OutlineColor.rgb, _SweepColor.rgb, sweep * _SweepColor.a);

                half outlineAlpha = fillAlpha + edgeAlpha;
                half3 outlineColor = (fillColor * fillAlpha + _EdgeColor.rgb * edgeAlpha) / max(outlineAlpha, 0.0001);

                if (_OutlineOnly > 0.5) return half4(outlineColor, outlineAlpha);

                half alpha = sprite.a + outlineAlpha;
                half3 color = (sprite.rgb * sprite.a + outlineColor * outlineAlpha) / max(alpha, 0.0001);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
