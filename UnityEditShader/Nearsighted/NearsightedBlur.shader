Shader "Hidden/NearsightBlurV2"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            float4 _StartUV;       
            float4 _EndUV;         
            float  _BeamWidthUV;   
            float  _PlayerRadiusUV; 
            float  _MaxBlurRadius; 
            float  _GlobalBlurWeight; 
            float  _BlackoutWeight;   
            float  _NightvisionWeight; //夜视权重

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f    { float2 uv : TEXCOORD0; float4 vertex : SV_POSITION; };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            half4 blur13(float2 uv, float2 texelSize, float radius)
            {
                float2 step = texelSize * radius;
                float2 noise = frac(sin(dot(uv, float2(12.9898, 78.233))) * 43758.5453) * 0.002;
                uv += noise;

                half4 totalColor = half4(0.0, 0.0, 0.0, 0.0);
                
                [unroll(3)]
                for (int k = 0; k < 3; k++)
                {
                    float offsetScale = 1.0 + k * 0.5;
                    float2 s = step * offsetScale;

                    half4 c = tex2D(_MainTex, uv) * 0.167117;
                    c += tex2D(_MainTex, uv + float2( 0.5,  0.5) * s) * 0.083282;
                    c += tex2D(_MainTex, uv + float2(-0.5,  0.5) * s) * 0.083282;
                    c += tex2D(_MainTex, uv + float2( 0.5, -0.5) * s) * 0.083282;
                    c += tex2D(_MainTex, uv + float2(-0.5, -0.5) * s) * 0.083282;
                    c += tex2D(_MainTex, uv + float2( 1.5,  0.0) * s) * 0.041743;
                    c += tex2D(_MainTex, uv + float2(-1.5,  0.0) * s) * 0.041743;
                    c += tex2D(_MainTex, uv + float2( 0.0,  1.5) * s) * 0.041743;
                    c += tex2D(_MainTex, uv + float2( 0.0, -1.5) * s) * 0.041743;
                    c += tex2D(_MainTex, uv + float2( 1.0,  2.0) * s) * 0.024511;
                    c += tex2D(_MainTex, uv + float2(-1.0,  2.0) * s) * 0.024511;
                    c += tex2D(_MainTex, uv + float2( 1.0, -2.0) * s) * 0.024511;
                    c += tex2D(_MainTex, uv + float2(-1.0, -2.0) * s) * 0.024511;

                    totalColor += c;
                }
                return totalColor / 3.0;
            }

            half4 frag (v2f i) : SV_Target
            {
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 p = float2(i.uv.x * aspect, i.uv.y);
                float2 a = float2(_StartUV.x * aspect, _StartUV.y);
                float2 b = float2(_EndUV.x * aspect, _EndUV.y);

                float distToPlayer = length(p - a);
                
                float blurStartDist = lerp(_PlayerRadiusUV, -0.2, _GlobalBlurWeight);
                float distanceBlurFactor = smoothstep(blurStartDist, blurStartDist + 0.8, distToPlayer);
                float currentBlurRadius = _MaxBlurRadius * distanceBlurFactor;

                float2 ab = b - a;
                float beamLength = length(ab);
                float2 ap = p - a;
                
                float t = saturate(dot(ap, ab) / max(beamLength * beamLength, 0.0001));
                float2 proj = a + t * ab;
                float distToBeam = length(p - proj);

                float distanceAlongBeam = t * beamLength;
                float currentWidth = _BeamWidthUV + distanceAlongBeam * 0.25; 
                
                float beamMask = smoothstep(currentWidth - 0.4, currentWidth + 0.4, distToBeam);

                float playerMask = smoothstep(_PlayerRadiusUV - 0.6, _PlayerRadiusUV + 0.2, distToPlayer);

                beamMask = lerp(beamMask, 1.0, _GlobalBlurWeight);
                playerMask = lerp(playerMask, 1.0, _GlobalBlurWeight);

                float finalMask = min(beamMask, playerMask); 

                half4 original = tex2D(_MainTex, i.uv);
                half4 finalColor = original;

                if (currentBlurRadius >= 0.1)
                {
                    half4 blurred = blur13(i.uv, _MainTex_TexelSize.xy, currentBlurRadius);
                    finalColor = lerp(original, blurred, finalMask);
                }

                if (_BlackoutWeight > 0.01)
                {
                    float vignetteRadius = lerp(1.5, _PlayerRadiusUV * 0.8, _BlackoutWeight);
                    float vignetteMask = smoothstep(vignetteRadius, vignetteRadius + 0.15, distToPlayer);
                    finalColor = lerp(finalColor, half4(0, 0, 0, 1), vignetteMask);
                }

                if (_NightvisionWeight > 0.01)
                {
                    // 整体提亮
                    finalColor.rgb *= (1.0 + _NightvisionWeight * 1.5);
                    
                    // 提取高光部分进行泛光 (Bloom)
                    float luminance = dot(finalColor.rgb, float3(0.299, 0.587, 0.114));
                    float bloomMask = smoothstep(0.6, 1.0, luminance);
                    finalColor.rgb += bloomMask * _NightvisionWeight * 0.5 * float3(0.8, 0.9, 1.0);
                }

                return finalColor;
            }
            ENDCG
        }
    }
}