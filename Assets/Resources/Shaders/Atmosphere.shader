Shader "Rhodes/Atmosphere" {
    Properties { _MainTex("Scene",2D)="white"{} }
    SubShader { Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img i):SV_Target {
                float4 c=tex2D(_MainTex,i.uv);
                float l=dot(c.rgb,float3(.2126,.7152,.0722));
                c.rgb=lerp(l.xxx,c.rgb,1.06);
                float2 p=(i.uv-.5)*float2(1,.82);
                float vignette=1-.32*saturate(pow(length(p)*1.5,2.4));
                c.rgb*=vignette;c.rgb+=float3(.003,.006,.011)*(1-l);
                return c;
            }
        ENDCG }
    }
}
