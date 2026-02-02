Shader "Custom/HemisphereDotPattern"
{
    Properties
    {
        _DotIndex   ("Dot Index",           Float) = 0
        _GridAzi    ("Azimuth Grid Count",  Float) = 8
        _GridAlt    ("Altitude Grid Count", Float) = 4
        _DotColor   ("Dot Color (0=black,1=white)", Range(0,1)) = 1
        _BaseGray   ("Gray Color",          Color) = (0.5,0.5,0.5,1)
        _MinAzDeg   ("Min Azimuth (°)",     Float) = -180
        _MaxAzDeg   ("Max Azimuth (°)",     Float) =  10
        _MinAltDeg  ("Min Altitude (°)",    Float) =  -5
        _MaxAltDeg  ("Max Altitude (°)",    Float) =  90
        _UseGlobalOverride ("Use Global Override", Float) = 0
        _GlobalOverrideColor ("Global Override Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100
        Cull Front
        ZWrite On
        Lighting Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            
            // — Properties —
            float _DotIndex;
            float _GridAzi;
            float _GridAlt;
            float _DotColor;
            fixed4 _BaseGray;
            float _MinAzDeg;
            float _MaxAzDeg;
            float _MinAltDeg;
            float _MaxAltDeg;
            float _UseGlobalOverride;
            fixed4 _GlobalOverrideColor;
            
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };
            
            struct v2f
            {
                float4 pos       : SV_POSITION;
                float3 localNorm : TEXCOORD0;
            };
            
            v2f vert(appdata v)
            {
                v2f o;
                o.pos       = UnityObjectToClipPos(v.vertex);
                o.localNorm = normalize(v.normal);
                return o;
            }
            
            fixed4 frag(v2f i) : SV_Target
            {

                if (_UseGlobalOverride > 0.5) {
                    return _GlobalOverrideColor;
                    }

                float3 n = normalize(i.localNorm);
                
                // — Spherical angles in degrees —
                float degAz  = atan2(n.z, n.x) * (180.0 / UNITY_PI);  // [–180,180]
                float degAlt = asin(clamp(n.y, -1.0, 1.0)) * (180.0 / UNITY_PI);  // [–90, 90]
                
                // — Outside your rectangle? Gray. —
                if (degAz  < _MinAzDeg  || degAz  > _MaxAzDeg ||
                    degAlt < _MinAltDeg || degAlt > _MaxAltDeg)
                {
                    return _BaseGray;
                }
                
                // — Normalize to [0,1] over your ranges —
                float azRange = _MaxAzDeg - _MinAzDeg;
                float altRange = _MaxAltDeg - _MinAltDeg;
                
                // Avoid division by zero
                if (azRange <= 0.0 || altRange <= 0.0)
                {
                    return _BaseGray;
                }
                
                float normAz  = (degAz  - _MinAzDeg) / azRange;
                float normAlt = (degAlt - _MinAltDeg) / altRange;
                
                // — Grid indices —
                int Gazi = max(1, (int)_GridAzi);
                int Galt = max(1, (int)_GridAlt);
                
                int aziIndex = clamp((int)(normAz * (float)Gazi), 0, Gazi-1);
                int altIndex = clamp((int)(normAlt * (float)Galt), 0, Galt-1);
                
                int idx = altIndex * Gazi + aziIndex;
                
                bool isDot = abs(idx - (int)_DotIndex) < 0.5;
                
                // — Dot or inverse —
                float lum = isDot ? _DotColor : (1.0 - _DotColor);
                lum = saturate(lum);
                
                return fixed4(lum, lum, lum, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}