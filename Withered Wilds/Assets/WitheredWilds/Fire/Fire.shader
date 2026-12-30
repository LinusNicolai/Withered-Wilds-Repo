// Eld som lyser, är genomskinlig och inte påverkas av ljuset i scenen.
// Skriven så enkelt som möjligt, så att den fungerar både i URP och i vanliga Unity.
Shader "WitheredWilds/Fire"
{
    Properties
    {
        _MainTex ("Fire texture", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Brightness ("Brightness", Range(0, 4)) = 1.25
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;
            float _Brightness;

            struct VertexInput
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct VertexOutput
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            VertexOutput vert (VertexInput input)
            {
                VertexOutput output;

                output.position = UnityObjectToClipPos(input.position);

                // Väljer vilken ruta av bilden som visas
                output.uv = input.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return output;
            }

            fixed4 frag (VertexOutput input) : SV_Target
            {
                fixed4 fire = tex2D(_MainTex, input.uv) * _Color;
                fire.rgb = fire.rgb * _Brightness;
                return fire;
            }
            ENDCG
        }
    }
}
