Shader "Custom/SplitLeftRight_SphericalWarp_RotateAlongSeam"
{
    Properties
    {

        _UseGlobalOverride ("Use Global Override", Float) = 0
        _GlobalOverrideColor ("Global Override Color", Color) = (0.353, 0.353, 0.353, 1)  // RGB(90,90,90)
 

        _GrayLeft     ("Gray Left Hemisphere",               Range(0,1)) = 0
        _GrayRight    ("Gray Right Hemisphere",              Range(0,1)) = 0

        // Seam Blend
        _SeamCenterDeg ("Seam Center Half-Width (°)",       Range(0,90)) = 2
        _SeamFadeDeg   ("Seam Fade  Half-Width (°)",       Range(0,90)) = 3

        // Left Hemisphere
        _SpatialFreqL  ("Freq L (cycles/½-sphere)",        Float)       = 10
        _ContrastL     ("Contrast L",                      Range(0,1))  = 1
        _PhaseL        ("Phase L (cycles)",                Float)       = 0
        _OrientationL  ("Orientation L (°)",               Range(0,180))= 0

        // Right Hemisphere
        _SpatialFreqR  ("Freq R (cycles/½-sphere)",        Float)       = 10
        _ContrastR     ("Contrast R",                      Range(0,1))  = 1
        _PhaseR        ("Phase R (cycles)",                Float)       = 0
        _OrientationR  ("Orientation R (°)",               Range(0,180))= 0

        // Shared
        _HeadYawDeg    ("Head Yaw (°)",                    Float)       = 0
        _BaseGray      ("Base Gray",        Color)                    = (0.5,0.5,0.5,1)
    }
    SubShader
    {
        Cull Front
        ZWrite On
        Lighting Off
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            
            // Global override
            float _UseGlobalOverride;
            fixed4 _GlobalOverrideColor;
            // Gray flags
            float _GrayLeft, _GrayRight;

            // Seam
            float _SeamCenterDeg, _SeamFadeDeg;

            // Left hemi params
            float _SpatialFreqL, _ContrastL, _PhaseL, _OrientationL;
            // Right hemi params
            float _SpatialFreqR, _ContrastR, _PhaseR, _OrientationR;

            // Shared
            float _HeadYawDeg;
            fixed4 _BaseGray;

            struct app { float4 vertex:POSITION; float3 normal:NORMAL; };
            struct v2f { float4 pos:SV_POSITION; float3 worldNorm:TEXCOORD0; };

            v2f vert(app IN)
            {
                v2f OUT;
                OUT.pos = UnityObjectToClipPos(IN.vertex);
                OUT.worldNorm = normalize(mul((float3x3)unity_ObjectToWorld, IN.normal));
                return OUT;
            }

            // Rodrigues' rotation around axis k by angle theta:
            float3 RotateAround(float3 v, float3 k, float theta)
            {
                return v*cos(theta)
                     + cross(k,v)*sin(theta)
                     + k*(dot(k,v)*(1-cos(theta)));
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // 1) Global override
                if (_UseGlobalOverride > 0.5)
				{
					return _GlobalOverrideColor;
				}

                // 4) Compute seam axis = headRight in world-XZ
                float hr = radians(_HeadYawDeg);
                float3 headRight = float3(cos(hr), 0, -sin(hr));
                float dp = dot(IN.worldNorm, headRight);

                // 5) Half gray per side
                if (_GrayLeft  > 0.5 && dp < 0) return _BaseGray;
                if (_GrayRight > 0.5 && dp > 0) return _BaseGray;

                // 6) Seam blending
                float cang = sin(radians(_SeamCenterDeg));
                float fang = sin(radians(_SeamCenterDeg + _SeamFadeDeg));
                float a    = abs(dp);
                float t    = smoothstep(cang, fang, a);

                // 7) Pick hemisphere params
                bool isR = dp > 0;
                float sf  = isR ? _SpatialFreqR  : _SpatialFreqL;
                float cn  = isR ? _ContrastR     : _ContrastL;
                float ph  = isR ? _PhaseR        : _PhaseL;
                float ori = isR ? _OrientationR  : _OrientationL;

                // 8) Rotate normal around seam axis by orientation
                float theta = radians(ori);
                float3 nRot = RotateAround(IN.worldNorm, headRight, theta);

                // 9) Compute "latitude" from rotated normal
                float lat = asin(nRot.y); // –π/2..π/2

                // 10) Sinusoidal grating along latitude
                // float cycles = (sf / UNITY_PI) * lat + ph;
                // float wave   = sin(2 * UNITY_PI * cycles);
                // float lum    = _BaseGray.r * (1 + cn * wave);

                // Alternative: use sign to get -1 or +1, square wave
                float cycles = (sf / (2.0 * UNITY_PI)) * lat + ph;
                float wave   = sign(sin(2.0 * UNITY_PI * cycles)); // Returns -1 or +1
                float lum    = 0.5 + 0.5 * cn * wave; // Scale to [0,1] range


                
                // fixed4 colGr = fixed4(lum, lum, lum, 1);
                fixed4 colGr = fixed4(saturate(lum), saturate(lum), saturate(lum), 1);

                // 11) Blend seam edge
                return lerp(_BaseGray, colGr, t);
            }
            ENDCG
        }
    }
}