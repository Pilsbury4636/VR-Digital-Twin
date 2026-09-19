Shader "MERIT/LinearEyeDepth"
{
    // Converts Unity's nonlinear depth buffer into linear eye-space distance
    // in metres, written to the red channel. Render into an RFloat target.
    //
    // Create a Material from this shader is NOT required -- ROSCameraPublisher
    // builds one at runtime. Just assign the shader in the inspector.

    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _CameraDepthTexture;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv     : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float rawDepth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv);

                // LinearEyeDepth returns distance along the view axis in
                // world units. With Unity set to 1 unit = 1 metre (which the
                // URDF import assumes), this is metres directly.
                float eyeDepth = LinearEyeDepth(rawDepth);

                // Skybox / far plane reads as max depth; publish 0 so it is
                // treated as an invalid reading, matching real sensors.
                if (rawDepth <= 0.0001)
                    eyeDepth = 0.0;

                return float4(eyeDepth, 0, 0, 1);
            }
            ENDCG
        }
    }

    Fallback Off
}
