// Sprite shader for the vivid copies of the background layers. The colours come back as a soft wipe that crosses the
// screen from right to left: a pixel is vivid once the wipe front (_QattWipeEdge, 0..1 across the screen, set by
// LevelColorRestore) has passed it. The front is in screen space, so it does not depend on the layer's parallax.
Shader "Qatt/SpriteWipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Soft ("Soft edge (screen width)", Float) = 0.3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float _Soft;
            float _QattWipeEdge;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                float sx = i.pos.x / _ScreenParams.x;
                c.a *= saturate((sx - _QattWipeEdge) / _Soft);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
