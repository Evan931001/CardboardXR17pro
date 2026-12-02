Shader "CardboardXR/SourceFlightSurface"
{
 Properties { _Color("Color",Color)=(1,1,1,1) _MainTex("Surface",2D)="white"{} }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass {
 Tags { "LightMode"="UniversalForward" }
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
 CBUFFER_START(UnityPerMaterial)
 half4 _Color;
 CBUFFER_END
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;float4 color:COLOR;};
 struct V {float4 positionCS:SV_POSITION;float3 normal:TEXCOORD0;float3 position:TEXCOORD1;float2 uv:TEXCOORD2;float4 color:COLOR;};
 V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.position=TransformObjectToWorld(i.positionOS.xyz);o.normal=TransformObjectToWorldNormal(i.normalOS);o.uv=i.uv;o.color=i.color;return o;}
 half4 frag(V i):SV_Target{Light light=GetMainLight();float3 n=normalize(i.normal);float3 hemi=lerp(float3(.357,.416,.267),float3(.737,.847,1),n.y*.5+.5)*.62;
 float3 albedo=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb*_Color.rgb*i.color.rgb;
 float3 col=albedo*(hemi+light.color*saturate(dot(n,light.direction)));
 float fog=saturate((distance(i.position,_WorldSpaceCameraPos)-4000)/32000);return half4(lerp(col,float3(.776,.863,.933),fog),1);}
 ENDHLSL
 }
 }
}
