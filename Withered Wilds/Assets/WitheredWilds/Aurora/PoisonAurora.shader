// Norrskenet runt världsträdet. Lysande, genomskinligt och rör sig långsamt.
// Skriven så enkelt som möjligt, så att den fungerar i URP utan inställningar.
Shader "WitheredWilds/PoisonAurora"
{
    Properties
    {
        _MainTex ("Aurora texture", 2D) = "white" {}
        _Brightness ("Brightness", Range(0, 4)) = 1.2
        _StreakSpeed ("Streak speed", Range(0, 0.2)) = 0.015
        _SwayAmount ("Sway amount", Range(0, 20)) = 5
        _SwaySpeed ("Sway speed", Range(0, 2)) = 0.35
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        // Ljuset läggs ovanpå det som finns bakom
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Brightness;
            float _StreakSpeed;
            float _SwayAmount;
            float _SwaySpeed;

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

                // Bandet svajar mer upptill än nertill
                float3 worldPosition = mul(unity_ObjectToWorld, input.position).xyz;
                float wave = sin(_Time.y * _SwaySpeed + input.uv.x * 14.0);
                worldPosition.x += wave * _SwayAmount * input.uv.y;
                worldPosition.z += cos(_Time.y * _SwaySpeed * 0.8 + input.uv.x * 11.0) * _SwayAmount * input.uv.y;

                output.position = mul(UNITY_MATRIX_VP, float4(worldPosition, 1.0));
                output.uv = input.uv;
                return output;
            }

            fixed4 frag (VertexOutput input) : SV_Target
            {
                fixed4 aurora = tex2D(_MainTex, input.uv);

                // Strimmor som sakta glider längs bandet
                float2 streakUv = float2(frac(input.uv.x * 0.5 + _Time.y * _StreakSpeed), 0.35);
                float streak = tex2D(_MainTex, streakUv).a;

                float alpha = aurora.a * (0.55 + streak);
                return fixed4(aurora.rgb * _Brightness, saturate(alpha));
            }
            ENDCG
        }
    }
}
