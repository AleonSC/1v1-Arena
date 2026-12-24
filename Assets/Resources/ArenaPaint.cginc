// Paints the tiling surfaces used by the Arena/Art shaders: what a square of stone, planks or grass looks
// like. Skins.cs runs it once per surface when it is first needed. `uv` is 0..1 across the tile, and all the
// noise here repeats, so the edges meet. Needs ArenaArt.cginc.
#ifndef ARENA_PAINT_INCLUDED
#define ARENA_PAINT_INCLUDED

struct ArtPaint
{
    float3 tone;  // colour, where 0.5 leaves the colour it is painted with alone
    float rough;
    float high;   // 0..1 height, for the bumps
    float mask;   // holes in leaves
};

float PHash(float2 p, float2 per) { return ArtHash(p - per * floor(p / per) + 0.37); }

float PNoise(float2 p, float2 per)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(PHash(i, per), PHash(i + float2(1.0, 0.0), per), f.x), lerp(PHash(i + float2(0.0, 1.0), per), PHash(i + float2(1.0, 1.0), per), f.x), f.y);
}

float PFbm(float2 p, float2 per)
{
    float s = 0.0, a = 0.5;
    for (int i = 0; i < 5; i++) { s += a * PNoise(p, per); p = p * 2.0 + 13.0; per *= 2.0; a *= 0.5; }
    return s / 0.96875;
}

/// Pebbles, cracks: x: distance to the nearest centre, y: distance to the border, z: a number for the cell.
float3 PCell(float2 p, float2 per, float jitter)
{
    float2 i = floor(p), f = p - i;
    float best = 9.0, next = 9.0, id = 0.0;
    for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
        {
            float2 o = float2(float(x), float(y));
            float h = PHash(i + o, per);
            float2 d = o + 0.5 + (float2(h, PHash(i + o + 71.0, per)) - 0.5) * jitter - f;
            float l = length(d);
            if (l < best) { next = best; best = l; id = h; }
            else if (l < next) next = l;
        }
    return float3(best, next - best, id);
}

/// Courses of blocks of uneven width. p and per count blocks. x, y: distance to the joints, z, w: numbers for the block.
float4 PWall(float2 p, float2 per, float shift, float vary)
{
    float row = floor(p.y), fy = p.y - row, wrapped = row - per.y * floor(row / per.y);
    float x = p.x + frac(wrapped * 0.5) * 2.0 * shift, i = floor(x), f = x - i;
    float a = (PHash(float2(i, row), per) - 0.5) * vary, b = 1.0 + (PHash(float2(i + 1.0, row), per) - 0.5) * vary;
    if (f < a) { i -= 1.0; b = a; a = -1.0 + (PHash(float2(i, row), per) - 0.5) * vary; }
    else if (f > b) { i += 1.0; a = b; b = 2.0 + (PHash(float2(i + 1.0, row), per) - 0.5) * vary; }
    return float4(min(f - a, b - f), min(fy, 1.0 - fy), PHash(float2(i, row) + 31.0, per), PHash(float2(i, row) + 57.0, per));
}

ArtPaint PaintSkin(float kind, float2 uv)
{
    ArtPaint o;
    o.tone = float3(0.5, 0.5, 0.5); o.rough = 0.6; o.high = 0.5; o.mask = 1.0;
    float fine = PFbm(uv * 32.0, float2(32.0, 32.0)), broad = PFbm(uv * 4.0, float2(4.0, 4.0));

    if (kind < 0.5) // Plain: paint, plastic, skin
    {
        o.tone *= 0.97 + 0.06 * broad;
        o.rough = 0.5 + 0.12 * (fine - 0.5);
        o.high = 0.5 + 0.12 * (fine - 0.5);
    }
    else if (kind < 1.5) // Stone: courses of cut blocks
    {
        float4 w = PWall(uv * float2(4.0, 8.0) + (float2(fine, broad) - 0.5) * 0.03, float2(4.0, 8.0), 0.5, 0.45);
        float edge = min(w.x * 0.9, w.y * 0.45); // metres to the joint
        float chip = PFbm(uv * 16.0 + 5.0, float2(16.0, 16.0));
        float block = smoothstep(0.004, 0.03 + 0.03 * chip, edge);
        float pits = smoothstep(0.62, 0.8, PNoise(uv * 96.0, float2(96.0, 96.0)) * 0.6 + fine * 0.5);
        o.high = block * (0.62 + 0.2 * w.z + 0.16 * chip - 0.05 * pits) + 0.05 * fine;
        float shade = 0.82 + 0.34 * w.z + (chip - 0.5) * 0.26 - pits * 0.06;
        o.tone = lerp(float3(0.33, 0.315, 0.29), lerp(float3(0.5, 0.49, 0.47), float3(0.53, 0.5, 0.44), w.w) * shade, block);
        o.tone *= 0.88 + 0.24 * broad;
        o.rough = lerp(0.95, 0.8, block) + 0.1 * (fine - 0.5);
    }
    else if (kind < 2.5) // Cobble: worn round stones
    {
        float3 c = PCell(uv * 12.0 + (fine - 0.5) * 0.12, float2(12.0, 12.0), 0.75);
        float stone = smoothstep(0.03, 0.22, c.y);
        o.high = stone * (0.7 + 0.25 * c.z) * (1.0 - c.x * 0.35) + fine * 0.08;
        o.tone = lerp(float3(0.25, 0.22, 0.17), float3(0.5, 0.49, 0.47) * (0.75 + 0.5 * c.z), stone) * (0.8 + 0.4 * fine);
        o.rough = lerp(0.95, 0.7, stone);
    }
    else if (kind < 4.5) // Planks, then Wood without the gaps. The grain runs along u.
    {
        float boards = kind < 3.5 ? 8.0 : 1.0, v = uv.y * boards, board = floor(v), f = v - board;
        float h = PHash(float2(board, 3.0), float2(64.0, 64.0)), along = uv.x + h;
        float2 q = float2(along * 3.0, uv.y * 24.0);
        float knots = PFbm(q, float2(3.0, 24.0)), grain = PNoise(float2(along * 8.0, uv.y * 160.0), float2(8.0, 160.0));
        float rings = 0.5 + 0.5 * sin((knots * 5.0 + uv.y * boards) * 6.2832);
        float gap = kind < 3.5 ? smoothstep(0.0, 0.05, min(f, 1.0 - f)) : 1.0;
        float butt = kind < 3.5 ? smoothstep(0.0, 0.006, abs(frac(along) - 0.5)) : 1.0;
        float seam = gap * butt;
        o.high = seam * (0.6 + 0.2 * h + 0.13 * rings + 0.15 * grain);
        float shade = (0.8 + 0.3 * h * step(kind, 3.5) + 0.1 * step(3.5, kind)) * (0.82 + 0.2 * rings + 0.24 * (grain - 0.5) + 0.2 * (knots - 0.5));
        o.tone = float3(0.5, 0.48, 0.455) * shade * lerp(0.35, 1.0, seam);
        o.rough = 0.68 + 0.2 * (grain - 0.5) + 0.2 * (1.0 - seam);
        if (kind < 3.5) // nails
        {
            float2 d = float2((abs(frac(along) - 0.5) - 0.02) * 8.0, abs(f - 0.5) - 0.28);
            float nail = smoothstep(0.075, 0.05, length(d));
            o.tone = lerp(o.tone, float3(0.16, 0.15, 0.15), nail);
            o.rough = lerp(o.rough, 0.45, nail);
        }
    }
    else if (kind < 5.5) // Grass, seen from above: clumps of blades
    {
        float2 bend = (float2(PFbm(uv * 6.0, float2(6.0, 6.0)), PFbm(uv * 6.0 + 3.0, float2(6.0, 6.0))) - 0.5) * 0.5;
        float a = PNoise((uv + bend * 0.12) * float2(150.0, 36.0), float2(150.0, 36.0)), b = PNoise((uv + bend * 0.12) * float2(40.0, 170.0), float2(40.0, 170.0));
        float blades = max(a, b * 0.95), clump = PFbm(uv * 9.0, float2(9.0, 9.0));
        o.high = blades * 0.7 + clump * 0.4;
        float light = 0.55 + 0.55 * blades + 0.5 * (clump - 0.5);
        o.tone = lerp(float3(0.42, 0.5, 0.3), float3(0.62, 0.56, 0.4), smoothstep(0.52, 0.75, broad)) * light;
        o.rough = 0.85;
    }
    else if (kind < 6.5) // Sand, raked and trampled
    {
        float wave = 0.5 + 0.5 * sin((uv.x * 20.0 + (broad - 0.5) * 2.4) * 6.2832);
        float3 c = PCell(uv * 7.0, float2(7.0, 7.0), 1.0);
        float dent = smoothstep(0.34, 0.12, c.x) * step(0.45, c.z), grit = PNoise(uv * 220.0, float2(220.0, 220.0));
        o.high = 0.5 + 0.16 * wave * (1.0 - dent) - 0.42 * dent + 0.3 * (fine - 0.5) + 0.16 * grit;
        o.tone = float3(0.5, 0.49, 0.47) * (0.82 + 0.2 * broad + 0.1 * wave - 0.12 * dent + 0.2 * (grit - 0.5) + 0.2 * fine);
        o.rough = 0.92;
    }
    else if (kind < 7.5) // Dirt with pebbles and straw trodden in
    {
        float3 c = PCell(uv * 22.0, float2(22.0, 22.0), 1.0);
        float pebble = smoothstep(0.3, 0.14, c.x) * step(0.72, c.z);
        o.high = 0.4 + 0.5 * (fine - 0.5) + 0.45 * (broad - 0.5) + pebble * 0.4;
        o.tone = float3(0.5, 0.48, 0.45) * (0.68 + 0.36 * broad + 0.34 * fine);
        o.tone = lerp(o.tone, float3(0.52, 0.52, 0.52) * (0.8 + c.z * 0.3), pebble);
        o.rough = 0.93 - pebble * 0.2;
    }
    else if (kind < 8.5) // RoofTiles: rows of rounded tiles, each over the next. v runs up the roof.
    {
        float2 q = uv * float2(12.0, 8.0);
        float row = floor(q.y), f = q.y - row, x = q.x + 0.5 * frac(row * 0.5) * 2.0, col = floor(x), g = x - col - 0.5;
        float lip = f - 0.30 + 0.30 * sqrt(max(1.0 - 4.0 * g * g, 0.0)); // rounded lower end
        if (lip < 0.0) { row -= 1.0; f += 1.0; x = q.x + 0.5 * frac(row * 0.5) * 2.0; col = floor(x); g = x - col - 0.5; }
        float h = PHash(float2(col, row), float2(12.0, 8.0)), side = smoothstep(0.5, 0.45, abs(g));
        o.high = (1.0 - 0.55 * saturate(f)) * side * (0.9 + 0.1 * h) + 0.06 * fine;
        o.tone = float3(0.5, 0.49, 0.48) * (0.66 + 0.55 * h) * (0.8 + 0.4 * fine) * lerp(0.45, 1.0, side) * (1.0 - 0.45 * smoothstep(0.75, 1.3, f));
        o.rough = 0.72 + 0.12 * h;
    }
    else if (kind < 9.5) // Cloth
    {
        float2 q = uv * 64.0;
        float over = frac((floor(q.x) + floor(q.y)) * 0.5) * 2.0;
        float2 f = frac(q) - 0.5;
        float thread = lerp(1.0 - abs(f.y) * 1.6, 1.0 - abs(f.x) * 1.6, over);
        o.high = 0.3 + 0.6 * thread;
        o.tone *= 0.8 + 0.2 * thread + 0.12 * (broad - 0.5) + 0.12 * fine;
        o.rough = 0.88;
    }
    else if (kind < 10.5) // Plaster
    {
        o.high = 0.6 * broad + 0.2 * fine;
        o.tone *= 0.975 + 0.04 * broad + 0.01 * fine;
        o.rough = 0.82;
    }
    else if (kind < 11.5) // Concrete: cast in panels, with the holes left by the ties
    {
        float2 q = uv * 2.0, f = abs(frac(q) - 0.5);
        float seam = smoothstep(0.5, 0.492, max(f.x, f.y));
        float3 bubble = PCell(uv * 36.0, float2(36.0, 36.0), 1.0);
        float pit = smoothstep(0.03 + 0.1 * frac(bubble.z * 7.0), 0.02, bubble.x) * step(0.72, bubble.z);
        float tie = smoothstep(0.022, 0.016, length(f - 0.25));
        o.high = seam * (0.7 + 0.1 * fine - 0.1 * pit) - tie * 0.4;
        o.tone = float3(0.5, 0.495, 0.485) * (0.88 + 0.14 * broad + 0.1 * fine - 0.2 * pit) * lerp(0.6, 1.0, seam) * (1.0 - tie * 0.25);
        o.rough = 0.78 + 0.12 * (fine - 0.5);
    }
    else if (kind < 12.5) // Carpet
    {
        float tuft = PNoise(uv * 130.0, float2(130.0, 130.0)), fleck = PNoise(uv * 64.0 + 9.0, float2(64.0, 64.0));
        o.high = tuft;
        o.tone *= 0.84 + 0.22 * tuft + 0.1 * (fleck - 0.5) + 0.12 * (broad - 0.5);
        o.rough = 0.96;
    }
    else if (kind < 13.5) // Parquet: herringbone
    {
        float2 q = uv * 8.0;
        float2 cell = floor(q);
        float lane = cell.x - cell.y - 4.0 * floor((cell.x - cell.y) / 4.0);
        // Each strip covers two cells: lying along u in lanes 0 and 1, along v in lanes 2 and 3.
        float lying = step(lane, 1.5);
        float2 start = lying > 0.5 ? cell - float2(lane, 0.0) : cell - float2(0.0, 3.0 - lane);
        float2 local = q - start, l = lying > 0.5 ? local : local.yx;
        float h = PHash(start, float2(8.0, 8.0)), gap = smoothstep(0.0, 0.035, min(min(l.x, 2.0 - l.x), min(l.y, 1.0 - l.y)));
        float grain = PNoise(lying > 0.5 ? float2(uv.x * 10.0, uv.y * 180.0) : float2(uv.y * 10.0 + 5.0, uv.x * 180.0), lying > 0.5 ? float2(10.0, 180.0) : float2(10.0, 180.0));
        o.high = gap * (0.85 + 0.1 * h) + 0.05 * grain;
        o.tone = float3(0.5, 0.475, 0.44) * (0.72 + 0.44 * h) * (0.86 + 0.28 * grain) * lerp(0.35, 1.0, gap);
        o.rough = 0.36 + 0.16 * grain + 0.3 * (1.0 - gap);
    }
    else if (kind < 14.5) // Marble slabs
    {
        float2 q = uv * 2.0, id = floor(q), f = abs(frac(q) - 0.5);
        float2 turn = uv * 4.0 + PHash(id, float2(2.0, 2.0)) * 3.0;
        float warp = PFbm(uv * 4.0 + 2.0, float2(4.0, 4.0)), vein = abs(PFbm(uv * 5.0 + floor(turn * 0.0), float2(5.0, 5.0)) + (warp - 0.5) * 0.7 - 0.5);
        float thin = smoothstep(0.05, 0.0, vein), wide = smoothstep(0.22, 0.0, vein), joint = smoothstep(0.5, 0.494, max(f.x, f.y));
        o.high = joint;
        o.tone = lerp(float3(0.52, 0.515, 0.51), float3(0.3, 0.295, 0.3), thin * 0.7 + wide * 0.22) * (0.94 + 0.12 * PHash(id + 4.0, float2(2.0, 2.0))) * lerp(0.5, 1.0, joint);
        o.rough = 0.13 + 0.1 * thin + 0.5 * (1.0 - joint);
    }
    else if (kind < 15.5) // Metal, brushed along u
    {
        float brush = PNoise(float2(uv.x * 6.0, uv.y * 240.0), float2(6.0, 240.0)), wear = smoothstep(0.55, 0.8, broad * 0.6 + fine * 0.5);
        o.high = 0.5 + 0.2 * brush;
        o.tone *= 0.9 + 0.12 * brush + 0.08 * (fine - 0.5) - 0.14 * wear;
        o.rough = 0.36 + 0.16 * (brush - 0.5) + 0.2 * wear;
    }
    else if (kind < 16.5) // Bark, along v
    {
        float2 q = float2(uv.x * 14.0 + (broad - 0.5) * 3.0, uv.y * 4.0);
        float ridge = abs(PFbm(q, float2(14.0, 4.0)) - 0.5) * 2.0;
        o.high = smoothstep(0.0, 0.5, ridge) * 0.9 + fine * 0.1;
        o.tone = float3(0.5, 0.48, 0.46) * (0.45 + 0.75 * smoothstep(0.0, 0.5, ridge)) * (0.8 + 0.4 * fine);
        o.rough = 0.92;
    }
    else if (kind < 17.5) // Leaves: a spray of them, with gaps
    {
        float best = 0.0, id = 0.0, rib = 1.0;
        for (int k = 0; k < 22; k++)
        {
            float a = float(k) * 2.4, r = sqrt((float(k) + 0.5) / 22.0) * 0.36;
            float2 d = uv - 0.5 - float2(cos(a), sin(a)) * r;
            float turn = a + (ArtHash(float2(float(k), 3.0)) - 0.5) * 2.2, c = cos(turn), s = sin(turn);
            d = float2(d.x * c + d.y * s, d.y * c - d.x * s);
            float leaf = 1.0 - length(d * float2(1.0, 2.0 + 1.8 * abs(d.x) / 0.1)) / 0.115;
            if (leaf > 0.0) { best = leaf; id = ArtHash(float2(float(k), 9.0)); rib = smoothstep(0.0, 0.006, abs(d.y)); }
        }
        o.mask = smoothstep(0.0, 0.05, best);
        o.high = best * 0.6 + id * 0.4;
        o.tone = lerp(float3(0.4, 0.5, 0.33), float3(0.6, 0.62, 0.42), id) * (0.72 + 0.3 * rib);
        o.rough = 0.62;
    }
    else if (kind < 18.5) // Straw
    {
        float a = PNoise((uv + (broad - 0.5) * 0.05) * float2(20.0, 200.0), float2(20.0, 200.0)), b = PNoise((uv.yx * float2(1.0, 1.0) + uv.xy * float2(2.0, 1.0)) * float2(14.0, 120.0), float2(14.0, 120.0));
        float c = PNoise((uv * float2(1.0, 1.0) + uv.yx * float2(1.0, -1.0)) * float2(12.0, 130.0), float2(12.0, 130.0));
        float strands = max(a, max(b, c) * 0.95);
        o.high = strands;
        o.tone = float3(0.53, 0.49, 0.4) * (0.35 + 0.85 * strands + 0.2 * (broad - 0.5));
        o.rough = 0.86;
    }
    else if (kind < 19.5) // Leather
    {
        float3 c = PCell(uv * 46.0, float2(46.0, 46.0), 1.0);
        o.high = smoothstep(0.0, 0.25, c.y) * 0.7 + 0.3 * broad;
        o.tone *= 0.72 + 0.2 * smoothstep(0.0, 0.2, c.y) + 0.28 * (broad - 0.3);
        o.rough = 0.56 + 0.16 * (1.0 - smoothstep(0.0, 0.2, c.y)) + 0.1 * broad;
    }
    else if (kind < 20.5) // TechFloor: raised tiles, some of them grilles
    {
        float2 q = uv * 4.0, id = floor(q), f = frac(q) - 0.5;
        float joint = smoothstep(0.5, 0.485, max(abs(f.x), abs(f.y))), grille = step(0.72, PHash(id, float2(4.0, 4.0)));
        float2 g = frac(f * 14.0) - 0.5;
        float hole = grille * smoothstep(0.34, 0.26, length(g)) * step(max(abs(f.x), abs(f.y)), 0.43);
        o.high = joint * (1.0 - hole * 0.8);
        o.tone = float3(0.49, 0.5, 0.51) * (0.86 + 0.2 * PHash(id + 7.0, float2(4.0, 4.0)) + 0.1 * (fine - 0.5)) * lerp(0.4, 1.0, joint) * (1.0 - hole * 0.86);
        o.rough = 0.42 + 0.2 * fine;
    }
    else if (kind < 21.5) // Ceiling panels in a thin metal grid
    {
        float2 q = uv * 4.0, f = abs(frac(q) - 0.5);
        float bar = smoothstep(0.476, 0.484, max(f.x, f.y)), dots = smoothstep(0.6, 0.8, PNoise(uv * 200.0, float2(200.0, 200.0)));
        o.high = lerp(0.6 - 0.07 * dots, 0.75, bar);
        o.tone = lerp(float3(0.5, 0.5, 0.49) * (0.98 - 0.08 * dots), float3(0.42, 0.42, 0.43), bar);
        o.rough = lerp(0.9, 0.5, bar);
    }
    else if (kind < 22.5) // Water: ripples only
    {
        o.high = PFbm(uv * float2(5.0, 7.0), float2(5.0, 7.0)) * 0.7 + 0.3 * PNoise(uv * 24.0, float2(24.0, 24.0));
        o.rough = 0.06;
    }
    else // Rock: cracked and layered
    {
        float3 c = PCell(uv * 5.0 + (fine - 0.5) * 0.4, float2(5.0, 5.0), 1.0);
        float crack = smoothstep(0.0, 0.1, c.y);
        o.high = crack * (0.4 + 0.35 * c.z) + 0.3 * fine + 0.2 * broad;
        o.tone = float3(0.5, 0.49, 0.47) * (0.72 + 0.16 * crack + 0.2 * c.z + 0.4 * (fine - 0.5));
        o.rough = 0.9;
    }
    return o;
}

/// Slopes (xy), how deep in a hollow this is (z) and the holes (w), from a picture of the heights.
/// relief: how tall the tallest bump is, in texels.
float4 ArtBump(sampler2D heights, float2 uv, float texel, float relief)
{
    float l = tex2D(heights, uv - float2(texel, 0.0)).r, r = tex2D(heights, uv + float2(texel, 0.0)).r;
    float d = tex2D(heights, uv - float2(0.0, texel)).r, u = tex2D(heights, uv + float2(0.0, texel)).r;
    float2 here = tex2D(heights, uv).rg;
    float3 n = normalize(float3((l - r) * relief * 0.5, (d - u) * relief * 0.5, 1.0));
    float around = 0.0;
    for (int k = 0; k < 8; k++)
    {
        float a = float(k) * 0.7854, reach = texel * (k - 2 * (k / 2) == 0 ? 5.0 : 11.0);
        around += tex2D(heights, uv + float2(cos(a), sin(a)) * reach).r;
    }
    float open = saturate(1.0 - max(around * 0.125 - here.r, 0.0) * 1.7);
    return float4(n.xy * 0.5 + 0.5, open, here.g);
}

#endif
