// False Exit - procedural code display for LEDSeq. No texture/font dependency.
// Display only: the puzzle decides when state 4 is reached and supplies the digits.
Shader "False Exit/Screens/LED Code Reveal"
{
    Properties
    {
        [Header(Puzzle State)]
        [Enum(Locked,0,Watch,1,Repeat,2,Wrong,3,Solved,4)] _State ("Display State", Float) = 0
        _CodeDigits ("Four Code Digits X Y Z W", Vector) = (0,0,0,0)
        _Progress ("Sequence Or Input Progress", Range(0,1)) = 0
        [Header(Layout)]
        _ScreenAspect ("Physical Screen Width Divided By Height", Range(1.5,8)) = 3.2
        [Toggle] _ShowHeader ("Show ACCESS CODE Header", Float) = 1
        [Toggle] _ShowStatus ("Show Status And Progress", Float) = 1
        [Header(Display)]
        _Power ("Screen Power", Range(0,1)) = 1
        _Brightness ("Brightness", Range(0,5)) = 1.35
        [HDR] _MainColor ("Cyan Interface", Color) = (0.025,0.52,0.62,1)
        [HDR] _CodeColor ("Revealed Code", Color) = (0.28,0.85,0.95,1)
        [HDR] _WarningColor ("Wrong Order Amber", Color) = (0.95,0.4,0.045,1)
        _BackgroundColor ("Dark Blue Background", Color) = (0.002,0.011,0.018,1)
        [Header(CRT Effects)]
        _ScanlineStrength ("Scanline Strength", Range(0,1)) = 0.15
        _ScanlineDensity ("Scanline Count", Range(32,800)) = 160
        _NoiseStrength ("Noise Strength", Range(0,0.1)) = 0.004
        _FlickerStrength ("Flicker Strength", Range(0,0.2)) = 0.008
        _Vignette ("Edge Darkening", Range(0,1)) = 0.15
        _Curvature ("CRT Curvature", Range(0,0.1)) = 0.004
        _AnimationSpeed ("Animation Speed", Range(0,3)) = 1
        [Header(UV Mapping)]
        _UVScaleOffset ("UV Scale XY Offset ZW", Vector) = (1,1,0,0)
        [Toggle] _FlipX ("Flip Horizontally", Float) = 0
        [Toggle] _FlipY ("Flip Vertically", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _CodeDigits, _MainColor, _CodeColor, _WarningColor, _BackgroundColor;
        float4 _UVScaleOffset;
        float _State, _Progress, _ScreenAspect, _ShowHeader, _ShowStatus;
        float _Power, _Brightness, _ScanlineStrength, _ScanlineDensity;
        float _NoiseStrength, _FlickerStrength, _Vignette, _Curvature;
        float _AnimationSpeed, _FlipX, _FlipY;
        CBUFFER_END
        uint2 FE_GlyphBits(uint c) { switch(c) {
        case 32u: return uint2(0u,0u); //  
        case 45u: return uint2(1015808u,0u); // -
        case 48u: return uint2(714286u,14899u); // 0
        case 49u: return uint2(135364u,14468u); // 1
        case 50u: return uint2(279086u,31812u); // 2
        case 51u: return uint2(475663u,15888u); // 3
        case 52u: return uint2(305544u,8479u); // 4
        case 53u: return uint2(492607u,15888u); // 5
        case 54u: return uint2(492590u,14897u); // 6
        case 55u: return uint2(139807u,2114u); // 7
        case 56u: return uint2(476718u,14897u); // 8
        case 57u: return uint2(1001006u,14864u); // 9
        case 65u: return uint2(1033774u,17969u); // A
        case 67u: return uint2(33854u,30753u); // C
        case 68u: return uint2(575023u,15921u); // D
        case 69u: return uint2(492607u,31777u); // E
        case 71u: return uint2(951358u,31281u); // G
        case 72u: return uint2(1033777u,17969u); // H
        case 73u: return uint2(135327u,31876u); // I
        case 75u: return uint2(103729u,17701u); // K
        case 76u: return uint2(33825u,31777u); // L
        case 78u: return uint2(841329u,17969u); // N
        case 79u: return uint2(575022u,14897u); // O
        case 80u: return uint2(509487u,1057u); // P
        case 82u: return uint2(509487u,17701u); // R
        case 83u: return uint2(459838u,15888u); // S
        case 84u: return uint2(135327u,4228u); // T
        case 85u: return uint2(575025u,14897u); // U
        case 87u: return uint2(706097u,10933u); // W
        default: return uint2(0u,0u); }}
        int FE_LabelLength(int label) { switch(label) {
        case 0: return 11;
        case 1: return 12;
        case 2: return 12;
        case 3: return 12;
        case 4: return 11;
        case 5: return 13;
        default: return 0; }}
        uint FE_LabelChar(int label,int index) { uint word=0u; switch(label) {
        case 0: switch(index/4) {
        case 0: word=1162036033u; break;
        case 1: word=1126191955u; break;
        case 2: word=4539471u; break;
        } break;
        case 1: switch(index/4) {
        case 0: word=1431326281u; break;
        case 1: word=1330389076u; break;
        case 2: word=1145391939u; break;
        } break;
        case 2: switch(index/4) {
        case 0: word=1129595223u; break;
        case 1: word=1229725768u; break;
        case 2: word=1398032455u; break;
        } break;
        case 3: switch(index/4) {
        case 0: word=1162888530u; break;
        case 1: word=1327518785u; break;
        case 2: word=1380271186u; break;
        } break;
        case 4: switch(index/4) {
        case 0: word=1313821271u; break;
        case 1: word=1380917319u; break;
        case 2: word=5391684u; break;
        } break;
        case 5: switch(index/4) {
        case 0: word=1162104643u; break;
        case 1: word=1280202016u; break;
        case 2: word=1162560335u; break;
        case 3: word=68u; break;
        } break;
        } return (word>>((uint)(index%4)*8u))&255u; }

        float FE_Cover(float d,float aa) { return 1.0-smoothstep(-aa,aa,d); }
        float FE_Box(float2 p,float2 c,float2 halfSize)
        {
            float2 q=abs(p-c)-halfSize;
            return length(max(q,0.0))+min(max(q.x,q.y),0.0);
        }
        float FE_Hash(float2 p)
        {
            float3 q=frac(float3(p.x,p.y,p.x)*0.1031);
            q+=dot(q,q.yzx+33.33);
            return frac((q.x+q.y)*q.z);
        }
        float FE_Glyph(float2 p,float2 origin,float size,uint code,float aa)
        {
            float2 q=(p-origin)/size;
            if(any(q<0.0)||q.x>=5.0||q.y>=7.0) return 0.0;
            uint index=(uint)floor(q.y)*5u+(uint)floor(q.x);
            uint2 bits=FE_GlyphBits(code);
            uint mask=index<20u?bits.x:bits.y;
            uint shift=index<20u?index:index-20u;
            float lit=(float)((mask>>shift)&1u);
            float2 cell=abs(frac(q)-0.5);
            return lit*FE_Cover(max(cell.x,cell.y)-0.40,max(aa/size,0.012));
        }
        float FE_Text(float2 p,float width,float top,float size,int label,float aa)
        {
            int count=FE_LabelLength(label);
            float2 origin=float2((width-(count*6.0-1.0)*size)*0.5,top);
            float2 q=p-origin;
            if(any(q<0.0)||q.x>=count*6.0*size||q.y>=7.0*size) return 0.0;
            int index=(int)floor(q.x/(6.0*size));
            return FE_Glyph(p,origin+float2(index*6.0*size,0),size,FE_LabelChar(label,index),aa);
        }
        float FE_DigitValue(int index)
        {
            if(index==0)return _CodeDigits.x;
            if(index==1)return _CodeDigits.y;
            if(index==2)return _CodeDigits.z;
            return _CodeDigits.w;
        }
        float3 FE_RenderCode(float2 meshUV,float seconds)
        {
            float2 uv=meshUV*_UVScaleOffset.xy+_UVScaleOffset.zw;
            uv.x=lerp(uv.x,1.0-uv.x,step(0.5,_FlipX));
            uv.y=lerp(uv.y,1.0-uv.y,step(0.5,_FlipY));
            float2 q=uv*2.0-1.0;
            uv+=(uv-0.5)*dot(q,q)*_Curvature;
            float width=96.0*clamp(_ScreenAspect,1.5,8.0);
            float2 p=float2(uv.x,1.0-uv.y)*float2(width,96.0);
            float aa=max(0.12,0.60*max(length(ddx(p)),length(ddy(p))));
            int state=(int)clamp(floor(_State+0.5),0.0,4.0);
            bool solved=state==4;
            bool wrong=state==3;
            float t=seconds*max(0.0,_AnimationSpeed);
            float3 tint=wrong?_WarningColor.rgb:_MainColor.rgb;
            float3 color=_BackgroundColor.rgb;
            float rim=FE_Cover(abs(FE_Box(p,float2(width*0.5,48),float2(width*0.5-3,45)))-0.25,aa);
            color+=tint*rim*0.28;

            float headerSize=min(1.55,(width-28.0)/65.0);
            float headerWidth=65.0*headerSize;
            float hx=abs(p.x-width*0.5);
            float headerLine=FE_Cover(abs(p.y-13.5)-0.35,aa)*step(headerWidth*0.5+8.0,hx)*step(hx,width*0.5-13.0);
            color+=tint*(FE_Text(p,width,8.0,headerSize,0,aa)+headerLine*0.65)*saturate(_ShowHeader);

            float groupWidth=min(width-26.0,264.0);
            float gap=8.0;
            float cellWidth=(groupWidth-gap*3.0)*0.25;
            float left=(width-groupWidth)*0.5;
            float digitSize=min(5.4,(cellWidth-10.0)/5.0);
            [unroll] for(int i=0;i<4;i++)
            {
                float2 center=float2(left+cellWidth*0.5+i*(cellWidth+gap),49.0);
                float border=FE_Cover(abs(FE_Box(p,center,float2(cellWidth*0.5,24.0)))-0.45,aa);
                color+=tint*border*(solved?0.8:0.45);
                // Digits are NEVER sampled for a visible glyph until solved.
                uint code=45u;
                if(solved)code=48u+(uint)clamp(floor(FE_DigitValue(i)+0.5),0.0,9.0);
                float glyph=FE_Glyph(p,center-float2(2.5*digitSize,3.5*digitSize),digitSize,code,aa);
                color+=(solved?_CodeColor.rgb:tint*0.32)*glyph;
            }

            int statusLabel=state+1;
            float footerSize=min(1.04,(width-28.0)/(FE_LabelLength(statusLabel)*6.0-1.0));
            float status=FE_Text(p,width,79.0,footerSize,statusLabel,aa);
            float pulse=state==1?0.85+0.15*sin(t*4.0):1.0;
            color+=tint*status*saturate(_ShowStatus)*pulse;
            float barLeft=width*0.5-groupWidth*0.5;
            float barX=(p.x-barLeft)/groupWidth;
            float track=FE_Cover(abs(p.y-90.0)-0.75,aa)*step(0.0,barX)*step(barX,1.0);
            float value=solved?1.0:saturate(_Progress);
            float filled=step(barX,value)*step(0.0001,value);
            color+=tint*track*(0.10+0.65*filled)*saturate(_ShowStatus);

            float scan=0.5+0.5*cos(uv.y*_ScanlineDensity*6.2831853);
            color*=1.0-saturate(_ScanlineStrength)*scan;
            color*=1.0-_FlickerStrength*(0.5+0.5*sin(t*71.0));
            float noise=FE_Hash(floor(uv*float2(800,300))+floor(t*24.0));
            color+=tint*noise*_NoiseStrength;
            float edge=saturate(dot(uv-0.5,uv-0.5)*1.7);
            color*=1.0-_Vignette*edge;
            float inside=step(0.0,uv.x)*step(uv.x,1.0)*step(0.0,uv.y)*step(uv.y,1.0);
            return max(0.0,lerp(float3(0.001,0.002,0.003),color*max(_Brightness,0.0),saturate(_Power)*inside));
        }
        // END DISPLAY
        struct Attributes
        {
            float4 positionOS:POSITION;
            float2 uv:TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS:SV_POSITION;
            float2 uv:TEXCOORD0;
            UNITY_VERTEX_OUTPUT_STEREO
        };
        Varyings ScreenVertex(Attributes input)
        {
            Varyings output=(Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.positionCS=TransformObjectToHClip(input.positionOS.xyz);
            output.uv=input.uv;
            return output;
        }
        half4 ScreenFragment(Varyings input):SV_Target
        {
            UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
            return half4(FE_RenderCode(input.uv,_Time.y),1.0);
        }
        half4 DepthFragment(Varyings input):SV_Target { return 0; }
        ENDHLSL

        Pass
        {
            Name "ScreenForward"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ScreenVertex
            #pragma fragment ScreenFragment
            #pragma multi_compile_instancing
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            Cull Back
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ScreenVertex
            #pragma fragment DepthFragment
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }
    FallBack Off
}
