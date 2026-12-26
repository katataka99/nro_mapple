Shader "Custom/BrightnessShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint Color", Color) = (1,1,1,1)
        _Contrast ("Contrast", Float) = 1.00
        _Saturation ("Saturation", Float) = 1.00
        _Exposure ("Exposure", Float) = 1.00
        _Sharpness ("Sharpness", Float) = 0.00
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        LOD 100

        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            Texture2D _MainTex;
            float4 _MainTex_TexelSize;
            SamplerState sampler_point_clamp;
            float4 _MainTex_ST;
            float4 _Color;
            float _Contrast;
            float _Saturation;
            float _Exposure;
            float _Sharpness;

            // RGB to HSV conversion function
            float3 rgb2hsv(float3 c)
            {
                float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));

                float d = q.x - min(q.w, q.y);
                float e = 1.0e-10;
                return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
            }

            // HSV to RGB conversion function
            float3 hsv2rgb(float3 c)
            {
                float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, clamp(p - K.xxx, 0.0, 1.0), c.y);
            }

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Calculate texel size and sample coordinates
                float2 uv = i.uv;
                float2 texel = _MainTex_TexelSize.xy;

                // Center and neighboring pixels for sharpening filter
                fixed4 center = _MainTex.Sample(sampler_point_clamp, uv);
                fixed4 up     = _MainTex.Sample(sampler_point_clamp, uv + float2(0, texel.y));
                fixed4 down   = _MainTex.Sample(sampler_point_clamp, uv - float2(0, texel.y));
                fixed4 left   = _MainTex.Sample(sampler_point_clamp, uv - float2(texel.x, 0));
                fixed4 right  = _MainTex.Sample(sampler_point_clamp, uv + float2(texel.x, 0));

                // Apply standard Laplacian sharpening kernel
                fixed4 sharpened = center * 5.0 - (up + down + left + right);

                // Blend original pixel with sharpened pixel based on _Sharpness setting
                fixed4 col = lerp(center, sharpened, _Sharpness);
                col.a = center.a; // Maintain perfect pixel-art alpha edges

                float3 rgb = col.rgb;

                // 8. Global adjustments (using vibrant saturation multiplier)
                rgb *= _Exposure;
                rgb = (rgb - 0.5) * _Contrast + 0.5;
                float grayVal = dot(rgb, float3(0.2126, 0.7152, 0.0722));
                float3 gray = float3(grayVal, grayVal, grayVal);
                rgb = lerp(gray, rgb, _Saturation);

                col.rgb = clamp(rgb, 0.0, 1.0);
                return col * _Color;
            }
            ENDCG
        }
    }
}
