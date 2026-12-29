#ifndef TRIAL_RAIN_INCLUDED
#define TRIAL_RAIN_INCLUDED
// Trial: rings that drops make on standing water, worked out: in each cell of 22 cm one drop after the other, each somewhere else. Two layers.
float2 RingDice(float2 p) { float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }

half2 Rings(float2 metres)
{
    half2 sum = 0;
    for (int k = 0; k < 2; k++)
    {
        float2 p = metres * 4.5 + k * 17.3, cell = floor(p);
        float2 own = RingDice(cell + k * 31);
        float clock = _Time.y * 1.7 + own.x * 7, turn = floor(clock), age = clock - turn;
        float2 away = p - cell - (0.3 + 0.4 * RingDice(cell + turn * 1.7));
        float far = length(away), wave = (far - age * 0.32) * 42;
        sum += (half2)(away / max(far, 0.01)) * sin(wave) * exp(-wave * wave * 0.08) * (1 - age) * smoothstep(0.32, 0.22, far);
    }
    return sum * 0.35;
}
#endif
