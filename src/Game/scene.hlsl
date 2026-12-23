// ShootNow 장면: 시설의 바닥 판 · 하늘(조준원과 격자) · 막
float3 SkyAt(float3 r)
{
    float3 lo = Ext[0].rgb, hi = Ext[1].rgb, ac = Ext[2].rgb; float up = r.z; float3 c = lerp(lo, hi, smoothstep(-0.25, 0.75, up));
    // 큰 조준원: 정면(+Y) 하늘에 떠 있는 고리와 십자 눈금
    float3 f = normalize(float3(0, 0.86, 0.5)); float3 x = float3(1, 0, 0), y = cross(x, f); float z = dot(r, f); if (z > 0.05)
    { float2 q = float2(dot(r, x), dot(r, y)) / z; float d = length(q), w = 0.0035; float ring = smoothstep(w * 2, w, abs(d - 0.62)) + smoothstep(w * 2, w, abs(d - 0.38)) * 0.5; float ar = abs(frac(atan2(q.y, q.x) / 1.5707963 + 0.5) - 0.5) * 1.5707963 * d; ring += smoothstep(0.006, 0.003, ar) * step(0.52, d) * step(d, 0.76); c += ac * ring * 0.8 * Ext[0].w; }
    // 희미한 격자 (천장이 없는 시뮬레이션이라는 느낌)
    if (up > 0.02) { float2 g = r.xy / up * 1.2; float a = max(fwidth(g.x), fwidth(g.y)); float l = max(smoothstep(a * 1.5, 0, abs(frac(g.x) - 0.5) * 1.0), smoothstep(a * 1.5, 0, abs(frac(g.y) - 0.5))); c += ac * l * 0.10 * smoothstep(0.02, 0.35, up) * Ext[1].w; }
    c += ac * exp(-abs(up + 0.05) * 9) * 0.10; return c;
}
float4 PsMesh(VO i, bool front : SV_IsFrontFace) : SV_Target
{
    float3 n = normalize(i.n), v = normalize(Eye.xyz - i.w); if (dot(n, v) < 0) n = -n; float3 a = i.c.rgb; float gl = i.uv.x, em = i.uv.y;
    if (i.c.a < 0.5)
    {   // 바닥 · 벽 판: 2m 이음새, 1m 옅은 줄, 판마다 살짝 다른 밝기
        float s, t, h; if (n.z > 0.5) { s = max(Seam(i.w.x / 2 + 0.5, 0.010), Seam(i.w.y / 2 + 0.5, 0.010)); t = max(Seam(i.w.x, 0.006), Seam(i.w.y, 0.006)); h = Hash(floor(i.w.xy / 2)); }
        else { float u = abs(n.x) > 0.5 ? i.w.y : i.w.x; s = max(Seam(u / 2 + 0.5, 0.010), Seam(i.w.z / 1.0, 0.012)); t = Seam(u, 0.006) * 0.6; h = Hash(float2(floor(u / 2), floor(i.w.z))); a *= 0.90; }
        a *= 0.90 + h * 0.16; a *= 1 - s * 0.55 - t * 0.12; gl *= 1 - s * 0.7; a *= 0.94 + 0.10 * Noise(i.w.xy * 1.7 + i.w.z); a *= lerp(0.35, 1, saturate((i.w.z + 9) / 9));
    }
    float3 c = Lit(i.w, n, a, gl, Shade(i.s)) + i.c.rgb * em * 3.2; return float4(Haze(c, i.w), 1);
}
// 막: 자기장 · 방패 · 나타나는 기둥
float4 PsGlass(VO i) : SV_Target
{
    float3 v = normalize(Eye.xyz - i.w); float f = pow(1 - abs(dot(normalize(i.n), v)), 2); float2 g = abs(i.n.z) > 0.5 ? i.w.xy : float2(i.w.x + i.w.y, i.w.z); g.y -= Eye.w * i.uv.x; float l = max(Seam(g.x * 1.0, 0.02), Seam(g.y * 1.0, 0.02));
    float a = i.c.a * (0.16 + 0.5 * f + 0.5 * l); return float4(i.c.rgb * a * i.uv.y, 0);
}
