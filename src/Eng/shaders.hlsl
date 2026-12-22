// 공용 셰이더. 좌표: X 오른쪽 · Y 앞 · Z 위 (미터)
cbuffer Frame : register(b0)
{
    row_major float4x4 VP; row_major float4x4 LightVP;
    float4 Eye;            // xyz, w = 시간(초)
    float4 Sun;            // 빛 방향(표면→빛), w = 그림자 진하기
    float4 SunC;           // 햇빛 색, w = 번쩍임 줄이기
    float4 AmbU;           // 위에서 오는 주변광
    float4 AmbD;           // 아래에서 오는 주변광
    float4 Fog;            // 안개 색, w = 짙기
    float4 CamR, CamU, CamF;
    float4 Misc;           // x = 점광원 수, yzw = 장면마다 다름
    float4 LP[24];         // 점광원 xyz, w = 1/반경
    float4 LC[24];
    float4 Ext[4];
};
cbuffer Obj : register(b1) { row_major float4x4 World; float4 Tint; float4 Emis; };
Texture2D<float> Shadow : register(t1); Texture2D T2 : register(t2);
SamplerState Lin : register(s0); SamplerComparisonState Cmp : register(s1);

struct VI { float3 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD; };
struct VO { float4 h : SV_Position; float3 w : POSITION1; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD; float4 s : TEXCOORD1; };
VO VsMesh(VI i) { VO o; o.w = i.p; o.h = mul(float4(i.p, 1), VP); o.n = i.n; o.c = i.c; o.uv = i.uv; o.s = mul(float4(i.p, 1), LightVP); return o; }
float4 VsShadow(VI i) : SV_Position { return mul(float4(i.p, 1), LightVP); }

float Shade(float4 s)
{
    float2 u = s.xy * float2(0.5, -0.5) + 0.5; float e = max(abs(s.x), abs(s.y)); if (e > 0.99 || s.z > 1) return 1; float r = 0; const float t = 1.0 / 2048;
    [unroll] for (int y = -1; y <= 1; y++) [unroll] for (int x = -1; x <= 1; x++) r += Shadow.SampleCmpLevelZero(Cmp, u + float2(x, y) * t * 1.4, s.z - 0.0008);
    return lerp(1, lerp(r / 9, 1, saturate((e - 0.85) * 7)), Sun.w);
}
float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
float3 SkyAt(float3 r);
float3 Lit(float3 p, float3 n, float3 alb, float gloss, float sh)
{
    float3 v = normalize(Eye.xyz - p), h = normalize(Sun.xyz + v); float nl = saturate(dot(n, Sun.xyz));
    float3 d = lerp(AmbD.rgb, AmbU.rgb, n.z * 0.5 + 0.5) + SunC.rgb * nl * sh; float pw = lerp(10, 220, gloss); float3 sp = SunC.rgb * pow(saturate(dot(n, h)), pw) * gloss * 1.5 * sh;
    int cnt = (int)Misc.x; [loop] for (int i = 0; i < cnt; i++)
    { float3 q = LP[i].xyz - p; float dist = length(q); q /= max(dist, 1e-3); float at = saturate(1 - dist * LP[i].w); at *= at; d += LC[i].rgb * at * saturate(dot(n, q) * 0.8 + 0.2); sp += LC[i].rgb * at * pow(saturate(dot(n, normalize(q + v))), pw) * gloss; }
    float f = 0.03 + 0.55 * gloss * pow(1 - saturate(dot(n, v)), 5) + gloss * 0.07; return alb * d + sp + SkyAt(reflect(-v, n)) * f;
}
float3 Haze(float3 c, float3 p) { float3 q = p - Eye.xyz; float d = length(q); float k = 1 - exp(-d * Fog.w); return lerp(c, Fog.rgb, k); }
float Seam(float x, float w) { float d = abs(frac(x + 0.5) - 0.5), a = fwidth(x); return saturate(1 - (d - w) / max(a, 1e-4)) * saturate(w * 6 / max(a, 1e-4)); }

// ── 후처리 ──
struct FO { float4 h : SV_Position; float2 uv : TEXCOORD; };
FO VsFull(uint id : SV_VertexID) { FO o; o.uv = float2((id << 1) & 2, id & 2); o.h = float4(o.uv * float2(2, -2) + float2(-1, 1), 0.99999, 1); return o; }
float4 PsSky(FO i) : SV_Target { float2 q = i.uv * float2(2, -2) + float2(-1, 1); return float4(SkyAt(normalize(CamF.xyz + CamR.xyz * q.x + CamU.xyz * q.y)), 1); }
float4 PsDown(FO i) : SV_Target
{
    float2 t = Tint.xy; float3 c = T2.Sample(Lin, i.uv + t * float2(-1, -1)).rgb + T2.Sample(Lin, i.uv + t * float2(1, -1)).rgb + T2.Sample(Lin, i.uv + t * float2(-1, 1)).rgb + T2.Sample(Lin, i.uv + t).rgb; c *= 0.25;
    if (Tint.z > 0) { c = min(c, 12); float l = max(c.r, max(c.g, c.b)); c *= saturate((l - Tint.z) / max(l, 1e-3)); } return float4(c, 1);
}
float4 PsUp(FO i) : SV_Target
{
    float2 t = Tint.xy; float3 c = T2.Sample(Lin, i.uv).rgb * 4; c += (T2.Sample(Lin, i.uv + float2(t.x, 0)).rgb + T2.Sample(Lin, i.uv - float2(t.x, 0)).rgb + T2.Sample(Lin, i.uv + float2(0, t.y)).rgb + T2.Sample(Lin, i.uv - float2(0, t.y)).rgb) * 2;
    c += T2.Sample(Lin, i.uv + t).rgb + T2.Sample(Lin, i.uv - t).rgb + T2.Sample(Lin, i.uv + float2(t.x, -t.y)).rgb + T2.Sample(Lin, i.uv + float2(-t.x, t.y)).rgb; return float4(c / 16 * Tint.w, 1);
}
Texture2D Bloom : register(t3);
float3 Tone(float3 x) { x *= 0.92; return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14)); }
// Tint: x = 번짐, y = 밝기, z = 색 빼기(0..1), w = 가장자리 물들임 · Emis = 물들일 색
float4 PsFinal(FO i) : SV_Target
{
    float3 c = T2.SampleLevel(Lin, i.uv, 0).rgb + Bloom.SampleLevel(Lin, i.uv, 0).rgb * Tint.x; c *= Tint.y; float g = dot(c, float3(0.3, 0.59, 0.11)); c = lerp(c, g, Tint.z);
    float2 q = i.uv - 0.5; float e = dot(q, q); c *= 1 - e * 0.55; c = Tone(c); c = pow(c, 1 / 2.2); c = lerp(c, Emis.rgb, saturate((e - 0.17) * 3.4) * Tint.w);
    float n = Hash(i.h.xy); return float4(c + (n - 0.5) / 255, 1);
}

// ── 빛나는 점 · 줄 (카메라를 보는 네모) ──
struct DI { float3 p : POSITION; float2 uv : TEXCOORD; float4 c : COLOR; float2 k : TEXCOORD1; };
struct DO { float4 h : SV_Position; float2 uv : TEXCOORD; float4 c : COLOR; float2 k : TEXCOORD1; float3 w : TEXCOORD2; };
DO VsSpark(DI i) { DO o; o.h = mul(float4(i.p, 1), VP); o.uv = i.uv; o.c = i.c; o.k = i.k; o.w = i.p; return o; }
float4 PsSpark(DO i) : SV_Target
{
    float r = length(i.uv), a; if (i.k.x < 0.5) a = pow(saturate(1 - r), 2.2); else if (i.k.x < 1.5) a = smoothstep(0.16, 0.0, abs(r - 0.8)) * 0.6; else if (i.k.x < 2.5) a = pow(saturate(1 - abs(i.uv.x)), 2.5) * saturate(1.0 - abs(i.uv.y)); else a = saturate((1 - max(abs(i.uv.x), abs(i.uv.y))) * 12);
    return float4(i.c.rgb * a * i.k.y * exp(-length(i.w - Eye.xyz) * Fog.w * 0.7), 0);
}

// ── 2D ──
struct UI { float2 p : POSITION; float2 uv : TEXCOORD; float4 c : COLOR; float4 k : TEXCOORD1; float m : TEXCOORD2; };
struct UO { float4 h : SV_Position; float2 uv : TEXCOORD; float4 c : COLOR; float4 k : TEXCOORD1; nointerpolation float m : TEXCOORD2; };
UO VsUi(UI i) { UO o; o.h = float4(i.p.x * Tint.x * 2 - 1, 1 - i.p.y * Tint.y * 2, 0, 1); o.uv = i.uv; o.c = i.c; o.k = i.k; o.m = i.m; return o; }
Texture2D<float> Glyph : register(t4);
float Box(float2 p, float2 b) { float2 d = abs(p) - b; return length(max(d, 0)) + min(max(d.x, d.y), 0); }
float4 PsUi(UO i) : SV_Target
{
    if (i.m < 0.5) { float a = Glyph.SampleLevel(Lin, i.uv, 0); return float4(i.c.rgb, i.c.a * a); }
    if (i.m < 1.5) { float d = Box(i.uv, i.k.xy - i.k.z) - i.k.z; float a = saturate(0.5 - d); if (i.k.w > 0) a *= saturate(d + i.k.w + 0.5); return float4(i.c.rgb, i.c.a * a); }
    if (i.m < 2.5) { float r = length(i.uv), a = fwidth(r); float ang = atan2(i.uv.x, -i.uv.y) - i.k.y; ang = ang - floor(ang / 6.2831853) * 6.2831853; float m = saturate((1 - r) / a + 0.5) * saturate((r - i.k.x) / a + 0.5); if (i.k.z < 6.28) m *= saturate((i.k.z - ang) * r / a + 0.5); return float4(i.c.rgb, i.c.a * m); }
    if (i.m < 3.5) { float d = length(i.uv) - 1, a = fwidth(d); return float4(i.c.rgb, i.c.a * saturate(0.5 - d / a)); }
    return i.c;
}
