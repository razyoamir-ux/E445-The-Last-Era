Shader "Hidden/E445/RetroPSX"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _PixelSize ("Pixel Size", Range(1, 5)) = 2
        _ColorSteps ("Color Steps", Range(3, 32)) = 12
        _Contrast ("Contrast", Range(0.8, 1.8)) = 1.18
        _Saturation ("Saturation", Range(0, 1.5)) = 0.82
        _ScanlineStrength ("Scanline Strength", Range(0, 0.25)) = 0.035
        _RedTint ("Red Tint", Range(0, 0.3)) = 0.035
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Overlay" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _PixelSize, _ColorSteps, _Contrast, _Saturation, _ScanlineStrength, _RedTint;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 pixelUV = i.uv;
                float2 pixelCount = max(float2(1,1), _ScreenParams.xy / max(1.0, _PixelSize));
                pixelUV = (floor(pixelUV * pixelCount) + 0.5) / pixelCount;
                fixed3 color = tex2D(_MainTex, pixelUV).rgb;

                float luminance = dot(color, fixed3(0.299, 0.587, 0.114));
                color = lerp(luminance.xxx, color, _Saturation);
                color = (color - 0.5) * _Contrast + 0.5;
                color = saturate(color);
                color = floor(color * _ColorSteps + 0.5) / _ColorSteps;

                float scan = 1.0 - _ScanlineStrength * (0.5 + 0.5 * sin(i.uv.y * _ScreenParams.y * 3.14159));
                color *= scan;
                color.r = saturate(color.r + _RedTint * (1.0 - luminance));
                return fixed4(color, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}