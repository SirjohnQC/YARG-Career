Shader "YARG/GarageGlow"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Pulse;
            struct Varyings {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 tint : COLOR;
            };
            Varyings vert(float3 vertex : POSITION, float3 corner : NORMAL, float4 tint : COLOR)
            {
                Varyings o;
                float3 view = TransformWorldToView(TransformObjectToWorld(vertex));
                view.xy += corner.xy*tint.a;
                view.z += .105;
                o.pos = mul(UNITY_MATRIX_P,float4(view,1));
                o.uv = corner.xy;
                o.tint = tint.rgb * (tint.a>1 ? 1.22+.42*_Pulse : 1);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.uv);
                return half4(i.tint*pow(saturate(1-r),3)*.56,0);
            }
            ENDHLSL
        }
    }
}
