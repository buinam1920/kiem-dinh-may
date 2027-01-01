cbuffer C : register(b0) { uint Seed; uint Mode; uint Iter; uint N; }
RWByteAddressBuffer A : register(u0);
RWByteAddressBuffer R : register(u1);   // 0: số lỗi, 4: địa chỉ lỗi nhỏ nhất, 8: các bit sai
RWByteAddressBuffer Ref : register(u2);

uint P(uint i)
{
    if (Mode == 2) return (i & 1) ? 0xFFFFFFFF : 0;
    if (Mode == 3) return (i & 1) ? 0x55555555 : 0xAAAAAAAA;
    if (Mode == 4) return 1u << ((i + Seed) & 31);
    uint x = (i * 2654435761u) ^ Seed; x ^= x >> 15; x *= 0x85ebca6bu; x ^= x >> 13; x *= 0xc2b2ae35u; x ^= x >> 16;
    return Mode == 1 ? ~x : x;
}
[numthreads(256, 1, 1)]
void Fill(uint3 id : SV_DispatchThreadID)
{
    uint i = id.x * 4;
    A.Store4(i * 4, uint4(P(i), P(i + 1), P(i + 2), P(i + 3)));
}
[numthreads(256, 1, 1)]
void Verify(uint3 id : SV_DispatchThreadID)
{
    uint i = id.x * 4;
    uint4 d = A.Load4(i * 4) ^ uint4(P(i), P(i + 1), P(i + 2), P(i + 3));
    if (any(d)) { R.InterlockedAdd(0, dot(uint4(d != 0), 1)); R.InterlockedMin(4, i); R.InterlockedOr(8, d.x | d.y | d.z | d.w); }
}
[numthreads(1, 1, 1)]
void Poke(uint3 id : SV_DispatchThreadID) { A.Store(4096, A.Load(4096) ^ 8); }

[numthreads(256, 1, 1)]
void Burn(uint3 id : SV_DispatchThreadID)
{
    float4 a = float4(id.x & 255, (id.x >> 8) & 255, 3, 5) * 0.00390625 + 0.1;
    float4 b = a.wzyx * 0.7 + 0.01, c = a.yxwz * 0.3 + 0.2, e = a.zwxy * 0.9 + 0.05;
    uint h = id.x ^ Seed;
    [loop] for (uint i = 0; i < Iter; i++)
    {
        a = mad(a, b, c); b = mad(b, c, e); c = mad(c, e, a); e = mad(e, a, b);
        a = frac(a); b = frac(b); c = frac(c); e = frac(e);
        h = (h ^ (h >> 13)) * 0x5bd1e995u + i;
    }
    A.Store(id.x * 4, asuint(a.x + b.y) ^ asuint(c.z + e.w) ^ h);
}
[numthreads(256, 1, 1)]
void Compare(uint3 id : SV_DispatchThreadID)
{
    uint d = A.Load(id.x * 4) ^ Ref.Load(id.x * 4);
    if (d) { R.InterlockedAdd(0, 1); R.InterlockedMin(4, id.x); R.InterlockedOr(8, d); }
}

Texture2D<float4> T0 : register(t0);
Texture2D<float4> T1 : register(t1);
SamplerState Smp : register(s0);
struct VO { float4 p : SV_Position; float2 uv : TEXCOORD0; nointerpolation uint k : TEXCOORD1; };
VO VSMain(uint v : SV_VertexID, uint k : SV_InstanceID)
{
    VO o; float2 t = float2((v << 1) & 2, v & 2); o.p = float4(t * float2(2, -2) + float2(-1, 1), 0, 1); o.uv = t; o.k = k; return o;
}
float4 PSMain(VO i) : SV_Target
{
    float2 u = i.uv * 3 + i.k * 0.137; float4 s = 0;
    [loop] for (uint n = 0; n < Iter; n++) { float4 t = T0.SampleLevel(Smp, frac(u), 0); s = mad(s, 0.6, t * 0.4); u += t.xy * 0.11 + s.zw * 0.07 + 0.013; }
    return float4(s.rgb, 0.35);
}
[numthreads(8, 8, 1)]
void CompareTex(uint3 id : SV_DispatchThreadID)
{
    uint4 d = uint4(round(T0.Load(int3(id.xy, 0)) * 255)) ^ uint4(round(T1.Load(int3(id.xy, 0)) * 255));
    if (any(d)) { R.InterlockedAdd(0, 1); R.InterlockedMin(4, id.y * 1920 + id.x); R.InterlockedOr(8, d.x | d.y | d.z | d.w); }
}
