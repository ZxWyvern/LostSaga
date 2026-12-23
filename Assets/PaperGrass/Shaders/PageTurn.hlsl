#ifndef PAGE_TURN_INCLUDED
#define PAGE_TURN_INCLUDED
// Lets page content follow a turning sheet of paper: one half rides on the sheet, the other half is pressed flat
// under it. All values are globals written by PageTurnShaderState.cs; everything is neutral while no page turns.

#define PAGE_POINTS 37
#define PAGE_CEILINGS 33

float4 _PageTurn;  // Active, side that lifts (+1 = +z), press 0..1 of the lifting half, its opacity.
float4 _PageTurn2; // Opacity of things that lie across the spine.
float4 _PageHinge; // World z and y of the hinge, world x of the far end, width.
float _PageLength;
float4 _PageSheetFar[PAGE_POINTS];  // World z and y, normal z and y, from the hinge to the free edge.
float4 _PageSheetNear[PAGE_POINTS];
float4 _PageCeiling[PAGE_CEILINGS]; // Lowest height of the sheet above the covered half: far end, near end.

bool IsPageTurning() { return _PageTurn.x > 0.5; }
bool IsOnLiftingPage(float side) { return side * _PageTurn.y > 0.0; }

float GetPageAcross(float x) { return saturate((x - _PageHinge.z) / max(_PageHinge.w, 0.01)); }
float GetPageAlong(float z) { return saturate(abs(z - _PageHinge.x) / max(_PageLength, 0.01)); }

float3 PutOnSheet(float3 positionWS, float offset)
{
    float along = GetPageAlong(positionWS.z) * (PAGE_POINTS - 1);
    int index = min((int)along, PAGE_POINTS - 2);
    float share = along - index;
    float4 far = lerp(_PageSheetFar[index], _PageSheetFar[index + 1], share);
    float4 near = lerp(_PageSheetNear[index], _PageSheetNear[index + 1], share);
    float4 sheet = lerp(far, near, GetPageAcross(positionWS.x));
    return float3(positionWS.x, sheet.y + sheet.w * offset, sheet.x + sheet.z * offset);
}

// Free height under the sheet. Very large where the sheet is not overhead yet.
float GetPageCeiling(float3 positionWS)
{
    float along = GetPageAlong(positionWS.z) * (PAGE_CEILINGS - 1);
    int index = min((int)along, PAGE_CEILINGS - 2);
    float2 ceiling = lerp(_PageCeiling[index].xy, _PageCeiling[index + 1].xy, along - index);
    return lerp(ceiling.x, ceiling.y, GetPageAcross(positionWS.x));
}

// side: +1 for things on the right page (+z), -1 for the left page, 0 for things that lie across the spine.
float3 GetPageTurnPosition(float3 positionWS, float side, float offset, out float opacity)
{
    opacity = 1.0;
    if (!IsPageTurning())
    {
        return positionWS;
    }

    if (side == 0.0)
    {
        opacity = _PageTurn2.x;
        positionWS.y = lerp(positionWS.y, _PageHinge.y + 0.35 + offset, _PageTurn.z);
        return positionWS;
    }

    if (IsOnLiftingPage(side))
    {
        opacity = _PageTurn.w;
        return lerp(positionWS, PutOnSheet(positionWS, offset), _PageTurn.z);
    }

    float ceiling = GetPageCeiling(positionWS);
    opacity = smoothstep(0.15, 3.0, ceiling - _PageHinge.y - 0.3);
    positionWS.y = min(positionWS.y, ceiling - 0.04);
    return positionWS;
}
#endif
