// =====================================================================================
// SynesthesiaVR / SoundSurface  -  body of the material's CUSTOM node
// =====================================================================================
// Custom node settings
//   Output Type : CMOT Float 3
//   Inputs (names must match exactly):
//     PulseData    <- Texture Object Parameter named "PulseData" (its Texture Object pin)
//     WorldPos     <- Absolute World Position
//     WorldNormal  <- PixelNormalWS
//     ViewDir      <- CameraVector
//   Wire the Custom node's output into Emissive Color.
//
// Material details
//   Shading Model = Unlit, Blend Mode = Opaque
//   Mobile > "Use Full Precision" = ON  (world-space math breaks at half precision on Quest)
//
// Units are Unreal units (cm). MAX_PULSES and TEX_WIDTH must match ASynesthesiaManager.
// The wave data comes from a 25 x 1 float texture rewritten every frame:
//   texel 0          : x = number of live waves
//   texel 1 + 2*i    : xyz = wave origin, w = current radius
//   texel 2 + 2*i    : x = pitch 0..1, y = max radius, z = intensity
// =====================================================================================

// ---- Look (edit freely) -------------------------------------------------------------
const float RING_WIDTH_LOW  = 45.0;    // ring half-width for the lowest pitch (cm): thick rumble
const float RING_WIDTH_HIGH = 8.0;     // ... and for the highest pitch: thin shriek
const float RIPPLE_LOW      = 0.02;    // ripple frequency in rad per cm: broad, slow bands
const float RIPPLE_HIGH     = 0.30;    // ... fine filigree
const float TRAIL_FALLOFF   = 0.012;   // afterglow length (1/cm): smaller = longer
const float TRAIL_GAIN      = 0.5;     // afterglow strength
const float RIM_BOOST       = 1.2;     // silhouettes glow a little brighter
const float3 AMBIENT        = float3(0.0005, 0.0005, 0.0008);   // keep near black

// ---- Must match ASynesthesiaManager ---------------------------------------------------
const int   MAX_PULSES = 12;
const float TEX_WIDTH  = 25.0;         // 1 + 2 * MAX_PULSES

float3 glow = 0;

// texel 0: number of live waves
float count = Texture2DSampleLevel(PulseData, PulseDataSampler, float2(0.5 / TEX_WIDTH, 0.5), 0).x;

for (int i = 0; i < MAX_PULSES; i++)
{
    if ((float)i >= count) break;

    float4 DataA = Texture2DSampleLevel(PulseData, PulseDataSampler, float2((1.5 + 2.0 * i) / TEX_WIDTH, 0.5), 0); // xyz origin, w radius
    float4 DataB = Texture2DSampleLevel(PulseData, PulseDataSampler, float2((2.5 + 2.0 * i) / TEX_WIDTH, 0.5), 0); // x pitch, y max radius, z intensity

    float t = saturate(DataB.x);

    // Pitch -> color: violet, crimson, orange, yellow, aqua, icy white-blue (picked in sRGB)
    float s = t * 5.0;
    float3 col = lerp(float3(0.35, 0.10, 0.80), float3(0.85, 0.10, 0.35), saturate(s));
    col = lerp(col, float3(1.00, 0.45, 0.10), saturate(s - 1.0));
    col = lerp(col, float3(0.95, 0.90, 0.30), saturate(s - 2.0));
    col = lerp(col, float3(0.25, 0.90, 0.65), saturate(s - 3.0));
    col = lerp(col, float3(0.70, 0.90, 1.00), saturate(s - 4.0));
    col = pow(col, 2.2);                                    // the material works in linear space

    float dist   = length(WorldPos - DataA.xyz);
    float behind = DataA.w - dist;                          // > 0: the wave already swept past this spot
    float width  = lerp(RING_WIDTH_LOW, RING_WIDTH_HIGH, t);

    float front  = smoothstep(0.0, 1.0, saturate(1.0 - abs(behind) / width));
    float trail  = step(0.0, behind) * exp(-max(behind, 0.0) * TRAIL_FALLOFF);
    float ripple = 0.5 + 0.5 * cos(behind * lerp(RIPPLE_LOW, RIPPLE_HIGH, t));   // ripples trail the front
    float reach  = saturate(1.0 - DataA.w / max(DataB.y, 1.0));                   // the wave dims as it travels

    float amount = (front + trail * ripple * TRAIL_GAIN) * reach * reach * DataB.z * (0.4 + 0.6 * reach);
    glow += col * amount;
}

// Edges glow a little brighter so silhouettes (and the monster) read in the dark.
float rim = pow(1.0 - saturate(dot(normalize(WorldNormal), normalize(ViewDir))), 3.0);
glow *= 1.0 + rim * RIM_BOOST;

return AMBIENT + glow;
