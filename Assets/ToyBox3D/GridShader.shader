Shader "Custom/GridShader"
{
    Properties
    {
        _FadeDistance("Fade Distance", Float) = 50.0
        _FadeOrigin("Fade Origin", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float4 color : COLOR;
            };

            float _FadeDistance;
            float4 _FadeOrigin; // xyz used

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 originXZ = _FadeOrigin.xz;
                float2 posXZ = i.worldPos.xz;
                float dist = length(posXZ - originXZ);

                float fade = 1.0 - saturate(dist / _FadeDistance);
                return i.color * fade;
            }
            ENDCG
        }
    }

    Fallback Off
}
