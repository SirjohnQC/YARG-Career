Shader "YARG/Garage"
{
    Properties
    {
        _Banner ("Band banner", 2D) = "black" {}
        _Rug ("Woven rug", 2D) = "white" {}
        _Interior ("Rooms", 2D) = "black" {}
        _Relief ("Timber, concrete, brick, grain", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Interior); SAMPLER(sampler_Interior);
            TEXTURE2D(_Banner); SAMPLER(sampler_Banner);
            TEXTURE2D(_Rug); SAMPLER(sampler_Rug);
            TEXTURE2D(_Relief); SAMPLER(sampler_Relief);
            float4 _Origin;
            float4 _Audience[10];
            float _Pulse, _Sweep, _Surface;
            struct Varyings {
                float4 pos : SV_POSITION;
                float3 p : TEXCOORD0;
                float3 n : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 color : COLOR;
            };
            Varyings vert(float4 vertex : POSITION, float3 normal : NORMAL, float4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(vertex.xyz);
                o.pos = TransformWorldToHClip(w);
                o.p = w - _Origin.xyz;
                o.n = TransformObjectToWorldNormal(normal);
                o.color = color;
                o.uv = uv;
                return o;
            }
            float3 lamp(float3 d, float3 n, float3 tint)
            {
                return tint * (.09 + saturate(dot(normalize(d), n))) / (1 + dot(d,d));
            }
            float contact(float2 p)
            {
                p *= float2(1.16,1.94);
                return .91 * exp2(-3*dot(p,p));
            }

            // Every pane has its own 0..1 UVs. The window frames stay on the facade.
            // Trace into a shallow box behind the glass, folding UVs at the side walls.
            float3 room(float2 uv, float3 view, float lit, float3 p)
            {
                float2 ray = float2(view.x,-view.y)/max(view.z,.18);
                float2 dist = lerp(uv,1-uv,step(0,ray))/max(abs(ray),.0001);
                float depth = min(.67,min(dist.x,dist.y));
                float2 back = uv + ray*depth;
                float2 sampleUV = back;
                if (frac(floor(p.x/8.55+.5)*.63)>.5) sampleUV.x=1-sampleUV.x;
                float3 inside = SAMPLE_TEXTURE2D(_Interior,sampler_Interior,clamp(sampleUV,.02,.98)).rgb;
                float shade = .36 + smoothstep(0,.67,depth);
                // Shade the reveal separately so furniture stays on the far plane.
                float3 lining = lerp(float3(.14,.036,.019),float3(.87,.4,.13),back.y);
                inside = lerp(lining,inside,smoothstep(.63,.67,depth));
                float curtain = smoothstep(.29,.48,abs(uv.x-.5 + .055*ray.x));
                float3 glow = lerp(inside*shade,float3(.52,.18,.05)*(.8+.2*sin(uv.x*116)),curtain);
                float3 sky = float3(.11,.10,.23)*(.32+.56*uv.y+.27*abs(view.x));
                return sky + lerp(glow*float3(.04,.09,.23),glow*1.64,lit);
            }

            float relief(float2 uv, float4 channels)
            {
                return dot(SAMPLE_TEXTURE2D(_Relief,sampler_Relief,uv),channels);
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 p=i.p, n=normalize(i.n), view=normalize(_WorldSpaceCameraPos-_Origin.xyz-p);
                if (p.z < -23)
                    return half4(lerp(float3(1,.21,.12),float3(.069,.024,.23),smoothstep(1,10,p.y)),1);

                // Surface IDs follow GarageVenue.Surface.
                bool timber = _Surface==1, slab = _Surface==2, rug = _Surface==3;
                bool house = _Surface==4, fabric = _Surface==5;
                if (house && i.color.a>.2 && n.z>.9)
                    return half4(room(i.uv,view,step(.45,i.color.a),p),1);
                float3 baseColor = i.color.rgb;
                float3 u = abs(n.x)>.71 ? float3(0,0,1) : float3(1,0,0);
                float3 v = abs(n.y)>.71 ? float3(0,0,1) : float3(0,1,0);
                float2 plane = float2(dot(p,u),dot(p,v));
                float2 uv = plane * (slab?.32:.63);
                float sheen = 0;
                if (slab || timber || house || rug || fabric)
                {
                    bool brick = house && abs(n.z)>.9 && p.y<2.65 && i.color.r>i.color.g*1.45;
                    float4 channel = float4(timber,slab,brick,!(timber||slab||brick));
                    if (brick) uv = plane*.49;
                    if (rug || fabric) uv = plane*1.35;
                    float2 slope = float2(dot(view,u),dot(view,v))/max(dot(view,n),.34);
                    float height = relief(uv,channel)-.5;
                    uv += slope*height*(timber?.012:.006);
                    height = relief(uv,channel);
                    float2 delta = float2(1.0/1024,0);
                    float2 grad = float2(relief(uv+delta,channel),relief(uv+delta.yx,channel))-height;
                    n = normalize(n-(u*grad.x+v*grad.y)*(slab?.52:.35));
                    if (rug)
                        baseColor = SAMPLE_TEXTURE2D(_Rug,sampler_Rug,clamp(i.uv,.002,.998)).rgb*1.45;
                    if (fabric)
                    {
                        float fold = sin(plane.x*14+plane.y*2) + .45*sin(plane.x*23-plane.y*3);
                        float2 bannerUV = (i.uv-.5)*1.13 + .5 + float2(.004*fold,0);
                        baseColor = SAMPLE_TEXTURE2D(_Banner,sampler_Banner,clamp(bannerUV,.002,.998)).rgb;
                        baseColor *= .81 + .17*fold;
                        n = normalize(n+u*.27*fold);
                    }
                    baseColor *= max(.18,1+(height-.5)*(timber?1.24:slab?1.65:brick?1.4:.53));
                    if (slab)
                    {
                        float2 edge = abs(frac(plane/2.5+.5)-.5);
                        baseColor *= .5+.5*smoothstep(0,.0035,min(edge.x,edge.y));
                        sheen = .04+.19*height;
                    }
                }
                else
                    baseColor *= .88+.23*relief(plane*1.4,float4(0,0,0,1));

                float3 light=float3(.062,.056,.14)+.046*n.y;
                light += lamp(float3(0,2.85,-.7)-p,n,float3(3.2,1.7,1.34));
                light += lamp(float3(-.65,3,2.5)-p,n,float3(8,2.7,.64));
                float3 left=float3(-3.24,1.64,-.9)-p, right=float3(3.24,1.64,-.9)-p;
                float3 cyan=float3(.015,5.3,13)*(1+.37*_Sweep+.4*_Pulse);
                float3 pink=float3(13,.045,3.85)*(1-.37*_Sweep+.4*_Pulse);
                float3 sides=lamp(left,n,cyan)+lamp(right,n,pink);
                light += sides;
                // Narrow beams from the work lamps cross over the back wall.
                float3 axisL=normalize(float3(.68+.18*_Sweep,.16,1));
                float3 axisR=normalize(float3(-.68+.18*_Sweep,.15,1));
                float beamL=pow(saturate(dot(-normalize(left),axisL)),38);
                float beamR=pow(saturate(dot(-normalize(right),axisR)),38);
                light += (cyan*beamL+pink*beamR)*.26;
                if (timber && p.z>3.32)
                {
                    float shadow=smoothstep(.34,.5,abs(frac(p.x+.05)-.5));
                    light *= 1-.54*shadow;
                }
                if (p.z>2.7 || timber)
                {
                    float x=round(p.x/.48)*.48;
                    float y=3.18-.49*abs(sin(x*.818));
                    float3 d=float3(x,y,p.z>1?2.96:-.36)-p;
                    light += float3(2.2,.89,.19)/(1+14*dot(d,d));
                }
                float3 c=baseColor*(light+i.color.a*3)+sides*.008;
                if (p.z>-.9 && p.z<3.7)
                {
                    float haze = saturate((p.z+.9)*.57) * saturate((3.7-p.z)*.9);
                    c += (beamL*cyan+beamR*pink)*haze*.009;
                }
                if (slab)
                {
                    float3 r=reflect(-view,n);
                    c += sheen*(cyan*pow(saturate(dot(normalize(left),r)),19)
                        + pink*pow(saturate(dot(normalize(right),r)),19))*.12;
                }
                if (fabric) c /= 1 + .85*max(c.r,max(c.g,c.b));
                if (slab || rug)
                {
                    float occlusion = contact(p.xz-float2(-1.92,.06)) + contact(p.xz-float2(.78,-.34))
                        + contact(p.xz-float2(1.98,.25)) + contact((p.xz-float2(-.82,1.65))*.6)
                        + contact(float2(abs(p.x),p.z)-float2(2.28,2.68));
                    if (p.z < -1.9)
                        for (int j=0; j<10; j++)
                            occlusion += contact((p.xz-_Audience[j].xy)*1.5);
                    c *= 1-saturate(occlusion);
                }
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
