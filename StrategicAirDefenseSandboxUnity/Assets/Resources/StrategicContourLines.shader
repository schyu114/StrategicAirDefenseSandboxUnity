Shader "Hidden/StrategicAirDefense/ContourLines"
{
	SubShader
	{
		Tags { "Queue"="Overlay" "IgnoreProjector"="True" "RenderType"="Transparent" }
		Pass
		{
			Cull Off
			ZWrite Off
			ZTest Always
			Blend SrcAlpha OneMinusSrcAlpha
			Fog { Mode Off }
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			struct appdata
			{
				float4 vertex : POSITION;
				fixed4 color : COLOR;
			};

			struct v2f
			{
				float4 position : SV_POSITION;
				fixed4 color : COLOR;
			};

			v2f vert(appdata input)
			{
				v2f output;
				output.position = UnityObjectToClipPos(input.vertex);
				output.color = input.color;
				return output;
			}

			fixed4 frag(v2f input) : SV_Target
			{
				return input.color;
			}
			ENDCG
		}
	}
}
