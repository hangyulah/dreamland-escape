// 월드 좌표 기반(트라이플래너) 타일링 셰이더.
// 박스의 크기와 상관없이 텍스처가 미터 단위로 균일하게 반복되어, 회색 박스 느낌을 줄여준다.
Shader "Dreamland/WorldTiled"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Albedo", 2D) = "white" {}
        _Scale ("Tiles per meter", Float) = 0.5
        _Glossiness ("Smoothness", Range(0,1)) = 0.2
        _Metallic ("Metallic", Range(0,1)) = 0.0
        [HDR] _Emission ("Emission", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _Scale;
        half _Glossiness;
        half _Metallic;
        fixed4 _Emission;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 n = abs(IN.worldNormal);
            n = n / (n.x + n.y + n.z + 1e-5);

            float2 uvX = IN.worldPos.zy * _Scale;
            float2 uvY = IN.worldPos.xz * _Scale;
            float2 uvZ = IN.worldPos.xy * _Scale;

            fixed4 c = tex2D(_MainTex, uvX) * n.x + tex2D(_MainTex, uvY) * n.y + tex2D(_MainTex, uvZ) * n.z;

            o.Albedo = c.rgb * _Color.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness * (0.5 + c.r * 0.5);
            o.Emission = _Emission.rgb;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
