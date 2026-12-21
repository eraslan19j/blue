// Blue için minimal, tek geçişli (built-in render pipeline) aydınlatmalı shader.
// Projede hazır materyal/doku yok: tüm renkler çalışma zamanında _Color üzerinden gelir.
// Dosya Resources klasöründe durduğu için derlemeye her zaman dahil edilir ve
// Shader.Find("Blue/FlatLit") derleme çıktısında da çalışır.
Shader "Blue/FlatLit"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Ambient ("Ambient", Range(0, 1)) = 0.38
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 100

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed3 color : COLOR0;
                UNITY_FOG_COORDS(1)
            };

            fixed4 _Color;
            float _Ambient;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);

                float3 worldNormal = UnityObjectToWorldNormal(v.normal);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = saturate(dot(worldNormal, lightDir));
                float shade = _Ambient + (1.0 - _Ambient) * ndl;

                o.color = _Color.rgb * shade;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 color = fixed4(i.color, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }

    Fallback Off
}
