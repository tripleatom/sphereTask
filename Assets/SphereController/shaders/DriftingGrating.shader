Shader "Custom/SplitLeftRight_SphericalWarp_RotateAlongSeam_Drifting"
{
    Properties
    {
        _UseGlobalOverride ("Use Global Override", Float) = 0
        _GlobalOverrideColor ("Global Override Color", Color) = (0.353, 0.353, 0.353, 1)

        _GrayLeft     ("Gray Left Hemisphere",               Range(0,1)) = 0
        _GrayRight    ("Gray Right Hemisphere",              Range(0,1)) = 0

        // Patch Bounds (azimuth measured perpendicular to seam axis)
        // Left hemisphere: -90 to 90 (front half)
        // Right hemisphere: 90 to 180, -180 to -90 (back half, wraps)
        _LeftMinAzDeg  ("Left Min Azimuth (°)",    Range(-180, 180)) = -90
        _LeftMaxAzDeg  ("Left Max Azimuth (°)",    Range(-180, 180)) = 90
        _LeftMinAltDeg ("Left Min Altitude (°)",   Range(-90, 90)) = -90
        _LeftMaxAltDeg ("Left Max Altitude (°)",   Range(-90, 90)) = 90

        _RightMinAzDeg  ("Right Min Azimuth (°)",  Range(-180, 180)) = 90
        _RightMaxAzDeg  ("Right Max Azimuth (°)",  Range(-180, 180)) = -90  // Wraps: 90->180->-180->-90
        _RightMinAltDeg ("Right Min Altitude (°)", Range(-90, 90)) = -90
        _RightMaxAltDeg ("Right Max Altitude (°)", Range(-90, 90)) = 90

        // Patch Edge Fade (degrees from patch boundary to fade)
        _LeftEdgeFadeDeg  ("Left Patch Edge Fade (°)",   Range(0, 45)) = 5
        _RightEdgeFadeDeg ("Right Patch Edge Fade (°)",  Range(0, 45)) = 5

        // Left Hemisphere
        _SpatialFreqL  ("Spatial Freq L (cycles/degree)",  Float)       = 0.1
        _ContrastL     ("Contrast L",                      Range(0,1))  = 1
        _PhaseL        ("Phase L (cycles)",                Float)       = 0
        _OrientationL  ("Orientation L (°)",               Range(0,360))= 0
        _TemporalFreqL ("Temporal Freq L (Hz)",            Float)       = 2
        _DriftSpeedL   ("Drift Speed L",                   Float)       = 1

        // Right Hemisphere
        _SpatialFreqR  ("Spatial Freq R (cycles/degree)",  Float)       = 0.1
        _ContrastR     ("Contrast R",                      Range(0,1))  = 1
        _PhaseR        ("Phase R (cycles)",                Float)       = 0
        _OrientationR  ("Orientation R (°)",               Range(0,360))= 0
        _TemporalFreqR ("Temporal Freq R (Hz)",            Float)       = 2
        _DriftSpeedR   ("Drift Speed R",                   Float)       = 1

        // Global drift controls
        _GlobalDriftSpeed ("Global Drift Speed Multiplier", Float) = 1
        _DriftDirection   ("Drift Direction",              Range(-1,1)) = 1

        // Shared
        _HeadYawDeg    ("Head Yaw in Object Space (°)",    Float)       = 0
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

            // Patch bounds
            float _LeftMinAzDeg, _LeftMaxAzDeg, _LeftMinAltDeg, _LeftMaxAltDeg;
            float _RightMinAzDeg, _RightMaxAzDeg, _RightMinAltDeg, _RightMaxAltDeg;

            // Patch edge fade
            float _LeftEdgeFadeDeg, _RightEdgeFadeDeg;

            // Left hemi params
            float _SpatialFreqL, _ContrastL, _PhaseL, _OrientationL, _TemporalFreqL, _DriftSpeedL;
            
            // Right hemi params
            float _SpatialFreqR, _ContrastR, _PhaseR, _OrientationR, _TemporalFreqR, _DriftSpeedR;

            // Global drift controls
            float _GlobalDriftSpeed, _DriftDirection;

            // Shared
            float _HeadYawDeg;
            fixed4 _BaseGray;

            struct app { float4 vertex:POSITION; float3 normal:NORMAL; };
            struct v2f { 
                float4 pos:SV_POSITION; 
                float3 localNorm:TEXCOORD0;
            };

            v2f vert(app IN)
            {
                v2f OUT;
                OUT.pos = UnityObjectToClipPos(IN.vertex);
                OUT.localNorm = normalize(IN.normal);
                return OUT;
            }

            // Rodrigues' rotation around axis k by angle theta:
            float3 RotateAround(float3 v, float3 k, float theta)
            {
                return v*cos(theta)
                     + cross(k,v)*sin(theta)
                     + k*(dot(k,v)*(1-cos(theta)));
            }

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
                    // This means: degAz >= 90 OR degAz <= -90
                    return (degAz >= minAz || degAz <= maxAz);
                }
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                // 1) Global override
                if (_UseGlobalOverride > 0.5)
                {
                    return _GlobalOverrideColor;
                }

                // 2) Work in LOCAL space
                float3 nLocal = normalize(IN.localNorm);

                // 3) Compute seam-based coordinate system in LOCAL space
                float hr = radians(_HeadYawDeg);
                float3 headRight = float3(cos(hr), 0, -sin(hr));      // Seam axis (splits left/right)
                float3 headForward = float3(-sin(hr), 0, -cos(hr));   // Perpendicular to seam in XZ
                float3 headUp = float3(0, 1, 0);                      // Vertical axis

                // 4) Calculate spherical coordinates with azimuth perpendicular to seam
                // Azimuth: angle around vertical axis, measured from headForward (perpendicular to seam)
                // This makes left = -90 to 90, right = 90 to -90 (wrapping)
                
                // Project normal onto XZ plane
                float3 nXZ = normalize(float3(nLocal.x, 0, nLocal.z));
                
                // Calculate angle from headForward (perpendicular to seam)
                float crossY = cross(headForward, nXZ).y;
                float dotVal = dot(headForward, nXZ);
                float degAz = atan2(crossY, dotVal) * (180.0 / UNITY_PI);  // [-180, 180]
                
                // degAz = 0 perpendicular to seam (headForward direction)
                // degAz = -90 at left seam (headRight direction, dp < 0 side)
                // degAz = +90 at right seam (headRight direction, dp > 0 side)
                // degAz = ±180 opposite to headForward
                
                // Altitude: angle from equator
                float degAlt = asin(clamp(nLocal.y, -1.0, 1.0)) * (180.0 / UNITY_PI);  // [-90, 90]

                // 5) Determine hemisphere by seam
                float dp = dot(nLocal, headRight);
                bool isR = dp > 0;

                // 6) Check if point is in patch bounds
                bool inLeftAz = IsAzInRange(degAz, _LeftMinAzDeg, _LeftMaxAzDeg);
                bool inLeftAlt = (degAlt >= _LeftMinAltDeg && degAlt <= _LeftMaxAltDeg);
                bool inLeft = inLeftAz && inLeftAlt;

                bool inRightAz = IsAzInRange(degAz, _RightMinAzDeg, _RightMaxAzDeg);
                bool inRightAlt = (degAlt >= _RightMinAltDeg && degAlt <= _RightMaxAltDeg);
                bool inRight = inRightAz && inRightAlt;

                // Check if we're in the correct patch for this hemisphere
                // isR (dp > 0) is the side where degAz approaches +90, which is the Left patch boundary
                // !isR (dp < 0) is the side where degAz approaches -90, which is the Right patch boundary (wrapping)
                bool inCorrectPatch = (isR && inLeft) || (!isR && inRight);
                
                // If outside the correct patch, show base gray
                if (!inCorrectPatch)
                {
                    return _BaseGray;
                }

                // 7) Half gray per side
                // isR (dp > 0) = Left patch, !isR (dp < 0) = Right patch
                if (_GrayLeft  > 0.5 && isR) return _BaseGray;
                if (_GrayRight > 0.5 && !isR) return _BaseGray;

                // 8) Patch edge fading - compute distance from each edge
                float edgeFade = isR ? _LeftEdgeFadeDeg : _RightEdgeFadeDeg;

                // Get the patch bounds for this hemisphere
                float minAz = isR ? _LeftMinAzDeg : _RightMinAzDeg;
                float maxAz = isR ? _LeftMaxAzDeg : _RightMaxAzDeg;
                float minAlt = isR ? _LeftMinAltDeg : _RightMinAltDeg;
                float maxAlt = isR ? _LeftMaxAltDeg : _RightMaxAltDeg;

                // Calculate distance from each edge (in degrees)
                float distFromMinAz, distFromMaxAz;
                if (minAz <= maxAz)
                {
                    // Normal range
                    distFromMinAz = degAz - minAz;
                    distFromMaxAz = maxAz - degAz;
                }
                else
                {
                    // Wrapping range (e.g., 90 to -90)
                    if (degAz >= minAz)
                    {
                        distFromMinAz = degAz - minAz;
                        distFromMaxAz = (180.0 - degAz) + (180.0 + maxAz);
                    }
                    else
                    {
                        distFromMinAz = (180.0 - minAz) + (180.0 + degAz);
                        distFromMaxAz = maxAz - degAz;
                    }
                }

                float distFromMinAlt = degAlt - minAlt;
                float distFromMaxAlt = maxAlt - degAlt;

                // Find minimum distance to any edge
                float minEdgeDist = min(min(distFromMinAz, distFromMaxAz), min(distFromMinAlt, distFromMaxAlt));

                // Compute fade factor (0 at edge, 1 when fully inside)
                float t = (edgeFade > 0.001) ? saturate(minEdgeDist / edgeFade) : 1.0;

                // 9) Pick hemisphere params
                // isR (dp > 0) corresponds to Left patch (inLeft), use Left params
                // !isR (dp < 0) corresponds to Right patch (inRight), use Right params
                float sf   = isR ? _SpatialFreqL  : _SpatialFreqR;
                float cn   = isR ? _ContrastL     : _ContrastR;
                float ph   = isR ? _PhaseL        : _PhaseR;
                float ori  = isR ? _OrientationL  : _OrientationR;
                float tf   = isR ? _TemporalFreqL : _TemporalFreqR;
                float drift = isR ? _DriftSpeedL  : _DriftSpeedR;

                // 10) Apply orientation rotation
                float oriAdjusted = isR ? -ori : ori;
                float theta = radians(oriAdjusted);
                float3 nRot = RotateAround(nLocal, headRight, theta);

                // 11) Compute "latitude" from rotated normal (in radians)
                float lat = asin(clamp(nRot.y, -1.0, 1.0));

                // 12) Convert latitude to degrees for spatial frequency calculation
                float latDeg = degrees(lat);

                // 13) Drifting square wave grating
                float spatialCycles = sf * latDeg;
                float temporalOffset = tf * _Time.y * drift * _GlobalDriftSpeed * _DriftDirection;
                float cycles = spatialCycles + ph + temporalOffset;
                
                float wave = sign(sin(2.0 * UNITY_PI * cycles));
                float lum = 0.5 + 0.5 * cn * wave;

                fixed4 colGr = fixed4(saturate(lum), saturate(lum), saturate(lum), 1);

                // 14) Blend seam edge
                return lerp(_BaseGray, colGr, t);
            }
            ENDCG
        }
    }
}