Shader "CardboardXR/SourceFlightSky"
{
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
 Pass {
 Cull Front ZWrite Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 positionOS:POSITION;};
 struct V {float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
 V vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS.xyz);o.direction=i.positionOS.xyz;
 #if UNITY_REVERSED_Z
 o.positionCS.z=0.00001*o.positionCS.w;
 #else
 o.positionCS.z=.99999*o.positionCS.w;
 #endif
 return o;}
 half4 frag(V i):SV_Target{float h=normalize(i.direction).y;float3 c=lerp(float3(.776,.863,.933),float3(.498,.698,.902),smoothstep(0,.18,h));c=lerp(c,float3(.169,.4,.769),smoothstep(.15,.8,h));return half4(c,1);}
 ENDHLSL
 }
 }
}
