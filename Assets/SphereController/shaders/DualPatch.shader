Shader "Custom/HemisphereDualPatch"
{
    Properties
    {
        // Left Patch
        _LeftMinAzDeg   ("Left Min Azimuth (°)",     Float) = -180
        _LeftMaxAzDeg   ("Left Max Azimuth (°)",     Float) = 0
        _LeftMinAltDeg  ("Left Min Altitude (°)",    Float) = -5
        _LeftMaxAltDeg  ("Left Max Altitude (°)",    Float) = 90
        _LeftColor      ("Left Patch Color",         Color) = (1,0,0,1)
        
        // Right Patch
        _RightMinAzDeg  ("Right Min Azimuth (°)",    Float) = 0
        _RightMaxAzDeg  ("Right Max Azimuth (°)",    Float) = 180
        _RightMinAltDeg ("Right Min Altitude (°)",   Float) = -5
        _RightMaxAltDeg ("Right Max Altitude (°)",   Float) = 90
        _RightColor     ("Right Patch Color",        Color) = (0,0,1,1)
        
        // Global
        _BaseGray       ("Background Gray",          Color) = (0.5,0.5,0.5,1)
        _UseGlobalOverride ("Use Global Override",   Float) = 0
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
            
            // — Left Patch Properties —
            float _LeftMinAzDeg;
            float _LeftMaxAzDeg;
            float _LeftMinAltDeg;
            float _LeftMaxAltDeg;
            fixed4 _LeftColor;
            
            // — Right Patch Properties —
            float _RightMinAzDeg;
            float _RightMaxAzDeg;
            float _RightMinAltDeg;
            float _RightMaxAltDeg;
            fixed4 _RightColor;
            
            // — Global Properties —
            fixed4 _BaseGray;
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
            
            // Helper function to check if azimuth is in range (handles wrapping)
            bool IsAzInRange(float degAz, float minAz, float maxAz)
            {
                if (minAz <= maxAz)
                {
                    // Normal range: e.g., -90 to 90
                    return (degAz >= minAz && degAz <= maxAz);
                }
                else
                {
                    // Wrapping range: e.g., 90 to -90 (wraps around ±180)
                    // This means: (degAz >= 90) OR (degAz <= -90)
                    return (degAz >= minAz || degAz <= maxAz);
                }
            }
            
            v2f vert(appdata v)
            {
                v2f o;
                o.pos       = UnityObjectToClipPos(v.vertex);
                o.localNorm = normalize(v.normal);
                return o;
            }
            
            fixed4 frag(v2f i) : SV_Target
            {
                // — Global Override Check —
                if (_UseGlobalOverride > 0.5)
                {
                    return _GlobalOverrideColor;
                }
                
                float3 n = normalize(i.localNorm);
                
                // — Spherical angles in degrees —
                float degAz  = atan2(n.z, n.x) * (180.0 / UNITY_PI);  // [–180,180]
                float degAlt = asin(clamp(n.y, -1.0, 1.0)) * (180.0 / UNITY_PI);  // [–90, 90]
                
                // — Check Left Patch (with wrapping support) —
                bool inLeftAz = IsAzInRange(degAz, _LeftMinAzDeg, _LeftMaxAzDeg);
                bool inLeftAlt = (degAlt >= _LeftMinAltDeg && degAlt <= _LeftMaxAltDeg);
                
                if (inLeftAz && inLeftAlt)
                {
                    return _LeftColor;
                }
                
                // — Check Right Patch (with wrapping support) —
                bool inRightAz = IsAzInRange(degAz, _RightMinAzDeg, _RightMaxAzDeg);
                bool inRightAlt = (degAlt >= _RightMinAltDeg && degAlt <= _RightMaxAltDeg);
                
                if (inRightAz && inRightAlt)
                {
                    return _RightColor;
                }
                
                // — Default: Background Gray —
                return _BaseGray;
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}