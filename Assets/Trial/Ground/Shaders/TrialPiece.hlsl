#ifndef TRIAL_PIECE_INCLUDED
#define TRIAL_PIECE_INCLUDED
// One thing of many, as Scatter and Grove write it (32 bytes).
struct Piece { float3 at; float size; float turn; float2 lean; float look; };
StructuredBuffer<Piece> _Pieces;
float _First;

// Turned round the upright and then leant over, without size and place.
float3 Turned(Piece piece, float3 p)
{
    float s, c;
    sincos(piece.turn, s, c);
    p = float3(p.x * c + p.z * s, p.y, p.z * c - p.x * s);
    float3 up = float3(piece.lean.x, sqrt(saturate(1 - dot(piece.lean, piece.lean))), piece.lean.y);
    return float3(p.x, 0, p.z) - up * dot(float3(p.x, 0, p.z), up) + up * p.y;
}
#endif
