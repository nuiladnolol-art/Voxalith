using Raylib_cs;

namespace Voxalith.Game;

public static partial class TextureAtlas {
    // One deterministic authoring path for --export-textures and the missing-file fallback.
    // All pixel coordinates below are in a single 16×16 tile, independent of atlas packing.
    public static Image GenerateProceduralImage() {
        if (_itemTiles.Count == 0) Program.RegisterTiles();
        var image = Raylib.GenImageColor(AtlasW, AtlasH, Color.Blank);
        foreach (var (id, name) in TileFiles) {
            var pixels = PaintTile(id, name);
            int x0 = id % Cols * TilePx, y0 = id / Cols * TilePx;
            for (int i = 0; i < pixels.Length; i++)
                Raylib.ImageDrawPixel(ref image, x0 + i % TilePx, y0 + i / TilePx, pixels[i]);
        }
        CropModels.PaintPalette(ref image);
        return image;
    }

    private static Color Ink(int rgb, int tone = 0, int alpha = 255) =>
        new(Math.Clamp((rgb >> 16) + tone, 0, 255), Math.Clamp((rgb >> 8 & 255) + tone, 0, 255),
            Math.Clamp((rgb & 255) + tone, 0, 255), alpha);

    private static Color[] PaintTile(int tile, string name) {
        if (name.StartsWith("items/", StringComparison.Ordinal)) {
            foreach (var pair in _itemTiles)
                if (pair.Value == tile) return ItemModels.Icon(pair.Key);
        }
        var p = new Color[256];
        // Integer hashing gives precisely repeatable clustered grain on different runtimes.
        int Hash(int x, int y, int seed = 0) {
            uint a = unchecked((uint)(x * 736717 + y * 881789 + (tile + 3) * 58909 + seed * 182643));
            a ^= a >> 16;
            a *= 0x7feb352d;
            a ^= a >> 15;
            a *= 0x846ca68b;
            return (int)((a ^ a >> 16) & 255);
        }
        void Dot(int x, int y, int rgb, int tone = 0, int a = 255) {
            if ((uint)x < 16 && (uint)y < 16) p[x + y * 16] = Ink(rgb, tone, a);
        }
        void Box(int x, int y, int w, int h, int rgb, int tone = 0) {
            for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++) Dot(i, j, rgb, tone);
        }
        void Line(int x, int y, int u, int v, int c) {
            int n = Math.Max(1, Math.Max(Math.Abs(u - x), Math.Abs(v - y)));
            for (int i = 0; i <= n; i++) Dot(x + (u - x) * i / n, y + (v - y) * i / n, c);
        }
        void Glint(int x, int y, int color) {
            Box(x - 1, y, 3, 1, color); Box(x, y - 1, 1, 3, color); Dot(x, y, 0xfff9da);
        }
        void Panel(int x, int y, int w, int h, int c) {
            Box(x,y,w,h,c,-36); Box(x,y,w - 1,h - 1,c,32); Box(x + 1,y + 1,w - 2,h - 2,c);
        }
        void Grain(int c, int contrast = 1) {
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++) {
                int tone = Hash(x / 3, y / 2) / 16 - 8 + Hash(x, y, 1) / 24 - 5;
                Dot(x,y,c,tone * contrast);
            }
        }
        void Rock(int c) {
            Grain(c);
            for (int i = 0; i < 10; i++) {
                int x = Hash(i,1) % 15, y = Hash(i,2) % 15;
                Box(x, y, 2 + i % 3, 1, c, -11 - i);
                Box(x - 1, y + 1, 1 + i % 3, 1, c, 13);
            }
        }
        void Wood(int c) {
            Grain(c);
            for (int y = 0; y < 16; y += 4) {
                Box(0,y,16,1,c,16); Box(0,y + 3,16,1,c,-34);
                int joint = y % 8 == 0 ? 4 : 12;
                Box(joint,y,1,4,c,-40);
                Dot(joint - 1,y + 1,0x704329);
                Box(Hash(y,7)%10,y + 1,3 + y%3,1,c,-13);
            }
        }
        const int ink = 0x2e2a37, shade = 0x4c3230, tan = 0xc38247, brass = 0xffc34f;
        int grass = tile switch {
            TGrassTopPlains or TGrassSidePlains or TTallGrassPlains => 0x95bc53,
            TGrassTopSavanna or TGrassSideSavanna or TTallGrassSavanna => 0xc1ac4c,
            TGrassTopSwamp or TGrassSideSwamp or TTallGrassSwamp => 0x568350,
            _ => 0x75a749
        };
        switch (tile) {
            case TGrassTop or TGrassTopPlains or TGrassTopSavanna or TGrassTopSwamp:
                Grain(grass);
                for (int i = 0; i < 19; i++) {
                    int x = Hash(i,1) % 16, y = Hash(i,3) % 16;
                    Dot(x,y,grass,-15); Dot(x+1,y,grass,12); Dot(x+2,y-1,grass,19);
                }
                break;
            case TGrassSide or TGrassSidePlains or TGrassSideSavanna or TGrassSideSwamp:
                Rock(0x91573a);
                for (int x = 0; x < 16; x++) {
                    int h = 3 + Hash(x/2,4) % 3 + (Hash(x,1) % 4 == 0 ? 2 : 0);
                    for (int y = 0; y < h; y++) Dot(x,y,grass,Hash(x,y)/16 + 4 - y*6);
                    Dot(x,h,0x624434);
                }
                break;
            case TLeaves or TLeavesPlains or TLeavesSavanna or TLeavesSwamp: {
                int leaf = tile switch { TLeavesPlains => 0x739b3a, TLeavesSavanna => 0x939336, TLeavesSwamp => 0x33644a, _ => 0x47824a };
                Grain(leaf,2);
                for (int i = 0; i < 44; i++) {
                    int x = Hash(i,4)%16, y = Hash(i,8)%16, k=Hash(i,9)/4 - 30;
                    Box(x,y,3,2,leaf,k); Box(x+1,y-1,2,1,leaf,k+16); Box(x,y+2,2,1,leaf,k-23);
                    if (i%3==1) Dot(x,y,leaf,-25,0);
                }
                break;
            }
            case TDirt: Rock(0x935b3c); break;
            case TStone: Rock(0x85909e); break;
            case TBedrock: Rock(0x363849); Box(1,3,8,2,0x232537); Box(7,11,7,3,0x26263a); break;
            case TSand: Grain(0xe7c880); for(int i=0;i<16;i++) Dot(i,Hash(i,0)%16,0xffdf98); break;
            case TGravel: Rock(0x958986); for(int i=0;i<16;i++) Box(i,Hash(i,2)%16,2,2,0x655e61,Hash(i,4)/4); break;
            case TLogSide: {
                // A single bark tile is used on every trunk. Long, quiet furrows join across
                // the tile edge; no isolated dark knot to stamp a polka-dot grid on walls.
                ReadOnlySpan<int> bases = [0, 3, 7, 10, 14];
                for (int y=0; y<16; y++)
                for (int x=0; x<16; x++) {
                    int tone = Hash(x,y,3)/32 - 4;
                    float best=10f, side=0f;
                    for (int i=0; i<bases.Length; i++) {
                        float t=(y + i*4)*MathF.Tau/16;
                        float crease=bases[i]+.53f*MathF.Sin(t)+.35f*MathF.Sin(2*t+i);
                        float d=x-crease;
                        if(d>8) d-=16; else if(d< -8) d+=16;
                        if(MathF.Abs(d)<best) {best=MathF.Abs(d);side=d;}
                    }
                    int relief = best<.65f ? -26 : best<1.15f ? (side<0?-6:16) : side>0?6:0;
                    int fleck = Hash(x,y/2,11);
                    if(fleck>233 && best>=1.15f) relief+=10;
                    if(fleck<17 && best>=1.15f) relief-=9;
                    Dot(x,y,0x815338,tone+relief);
                }
                break;
            }
            case TLogTop: {
                // Cut sapwood: softly squared on the outside, free-form growth inside.
                for(int y=0;y<16;y++)
                for(int x=0;x<16;x++){
                    float u=x-7.2f,v=y-7.65f;
                    float angle=MathF.Atan2(v,u);
                    float a=MathF.Abs(u),b=MathF.Abs(v);
                    float radius=MathF.Max(a,b)+.29f*MathF.Min(a,b)
                               +.22f*MathF.Sin(3*angle)+.22f*MathF.Sin(2*angle+.8f);
                    int edge=Hash(x,y,6)/32-3;
                    if(x==0 || y==0 || x==15 || y==15)
                        Dot(x,y,0x78472f,edge + (x==0||y==0?6:-5));
                    else if(radius>=7.25f)
                        Dot(x,y,0xc38a51,edge+4);
                    else {
                        int ring=radius switch { <1.55f=>-19, <2.28f=>11, <3.18f=>-23,
                            <4.12f=>10, <5.12f=>-24, <5.94f=>12, <6.79f=>-24, _=>9 };
                        Dot(x,y,0xd7a264,ring+edge);
                    }
                }
                // A single hairline end-check, not a black line across the whole circle.
                Dot(2,10,0xaa7145); Dot(3,10,0xb47c4c); Dot(4,9,0xc38b54);
                break;
            }
            case TPlanks: Wood(tan); break;
            case TCoalOre or TIronOre or TGoldOre or TDiamondOre or TRedstoneOre or TNetherQuartzOre: {
                Rock(tile==TNetherQuartzOre?0x893743:0x788596);
                int ore = tile switch { TCoalOre=>0x383d4b, TIronOre=>0xd39679, TGoldOre=>0xe7b13f,
                    TDiamondOre=>0x46d6d5, TRedstoneOre=>0xdb3936, _=>0xffe7d2 };
                ReadOnlySpan<(int X,int Y,int Size)> chunks = tile switch {
                    TCoalOre => [(2,2,3),(11,3,2),(8,8,4),(3,12,2),(12,12,2)],
                    TIronOre => [(6,2,2),(10,4,3),(2,7,2),(5,11,3),(12,12,2)],
                    TGoldOre => [(11,2,2),(3,5,3),(8,7,2),(2,12,2),(12,10,3)],
                    TDiamondOre => [(6,2,2),(12,5,3),(2,8,2),(8,12,3)],
                    TRedstoneOre => [(3,2,2),(10,3,2),(6,7,3),(12,8,2),(3,12,3)],
                    _ => [(2,4,2),(8,2,3),(12,7,2),(6,10,3),(11,13,2)]
                };
                foreach (var (x,y,size) in chunks) {
                    if(tile is TDiamondOre or TNetherQuartzOre) {
                        Line(x,y+2,x+size,y,ore);
                        for(int k=1;k<=size;k++)
                            Dot(x+k,y+3-k*2/size,ore,-45);
                        if(size>=3) { Dot(x+1,y+3,ore,-26); Dot(x+2,y+2,ore,-12); }
                        Dot(x+size-1,y+1,ore,37);
                        Dot(x+1,y+2,ore,12);
                    } else {
                        Box(x,y+1,size,(size>=3?2:1),ore,-35);
                        Box(x+1,y,size-1,1,ore);
                        Dot(x+Math.Max(0,size-2),y+1,ore,tile==TCoalOre?11:35);
                        if(size>=3)Dot(x,y+2,ore,-22);
                    }
                }
                break;
            }
            case TCobblestone or TMossyCobble: {
                ReadOnlySpan<(int X,int Y)> anchors = [(1,2),(7,1),(12,3),(3,7),(9,8),(14,9),(2,13),(7,14),(12,14)];
                for(int y=0;y<16;y++)
                for(int x=0;x<16;x++){
                    int best=int.MaxValue, next=int.MaxValue, id=0, yy=0;
                    for(int j=0;j<anchors.Length;j++){
                        var (u,v)=anchors[j];
                        int dx=((x-u+24)&15)-8,dy=((y-v+24)&15)-8;
                        int ds=dx*dx*4+dy*dy*5+(dx*dy & 3);
                        if(ds<best) { next=best; best=ds; id=j; yy=dy; }
                        else if(ds<next)next=ds;
                    }
                    int grain=(Hash(x,y,12)&7)-3, tone=(id*7%17)-8;
                    int edge=next-best;
                    bool moss=tile==TMossyCobble && (id is 0 or 3 or 5 or 7) &&
                              (edge<15 || (y+id*5)%16<6 && best>12);
                    if(moss) Dot(x,y,0x597641,tone + (edge<7?-15:7) +grain);
                    else if(edge<13) Dot(x,y,0x4b555d,grain + tone/2);
                    else if(edge<24 && yy<0) Dot(x,y,0x95a1ab,tone+grain);
                    else Dot(x,y,0x798691,tone+grain + (yy<0?10:yy>0?-8:1));
                }
                break;
            }
            case TNetherBrick: {
                const int c=0x6c3440;
                Grain(c-0x252525);
                for (int row=0; row<4; row++)
                for (int x=(row%2)*-4; x<16; x+=8) {
                    int y=row*4;
                    Box(x,y,7,3,c,Hash(x,row)/9-7); Box(x+1,y,5,1,c,22);
                    Dot(x+6,y+2,c,-20);
                }
                break;
            }
            case TGlass:
                for(int i=0;i<16;i++){
                    Dot(i,0,0xc8faff,0,206);Dot(0,i,0xc8faff,0,206);
                    Dot(i,15,0x6897a2,0,166);Dot(15,i,0x6897a2,0,166);
                }
                Line(3,7,7,3,0xe5fcfb); Line(10,13,13,10,0xc1ebea); break;
            case TWater or TWaterSwamp: {
                int c=tile==TWaterSwamp ? 0x397d76 : 0x307dad;
                for(int y=0;y<16;y++)
                for(int x=0;x<16;x++){
                    var u=x*Math.PI/8;
                    var v=y*Math.PI/8;
                    // Soft crossing ripples, periodic at all four edges. Lighting waves
                    // supply the movement; the albedo must not stamp identical stripes.
                    double ripple=Math.Sin(u+2*v+Math.Cos(2*u)*.55) + .45*Math.Sin(2*u-v);
                    int rippleShade=(int)Math.Round(3.5*ripple)+Hash(x,y,16)/64-2;
                    Dot(x,y,c,rippleShade,155);
                }
                break;
            }
            case TLava: {
                // Angular, warm crust between sparse hot seams instead of parallel
                // yellow bands. Periodic distances avoid visible breaks on broad pools.
                ReadOnlySpan<(int X,int Y)> cores = [(0,2),(6,4),(12,1),(3,10),(9,12),(14,8)];
                for(int y=0;y<16;y++)
                for(int x=0;x<16;x++){
                    int near=int.MaxValue, next=int.MaxValue, island=0;
                    for(int k=0;k<cores.Length;k++){
                        var (cx,cy)=cores[k];
                        int a=((x-cx+24)&15)-8,b=((y-cy+24)&15)-8,d=a*a+b*b;
                        if(d<near){next=near; near=d; island=k;} else if(d<next)next=d;
                    }
                    int heat=next-near;
                    int grit=Hash(x,y,5)/32-4;
                    if(heat<=2)Dot(x,y,0xf3983d,grit);
                    else if(heat<=7)Dot(x,y,0xc8572e,grit+near/6);
                    else Dot(x,y,0xa53923,grit+island*3);
                }
                break;
            }
            case TObsidian: Rock(0x322944); Line(1,4,7,2,0x5f467a); Line(7,2,8,9,0x42305e); break;
            case TWorkbench:
                Grain(tan);Panel(0,0,16,16,0xa46138);Box(2,2,12,12,0xe4a759);
                for(int i=2;i<=14;i+=4){Box(i,2,1,13,shade);Box(2,i,13,1,shade);}
                break;
            case TFurnace:
                Rock(0x677483); Panel(1,2,14,12,0x82919c); Box(3,4,10,8,ink);
                Box(4,10,8,2,0xe6632d);Box(5,10,6,1,0xffb343);
                for(int i=4;i<13;i+=3)Box(i,4,1,5,0x637586);
                break;
            case TChestTop or TChestSide or TChestFront:
                Wood(0xc47a39);Box(0,0,2,16,shade);Box(14,0,2,16,shade);
                Box(0,0,16,2,shade);Box(0,14,16,2,shade);
                if(tile!=TChestTop)Box(0,5,16,2,shade);
                if(tile==TChestFront){Panel(6,4,5,6,brass);Box(8,6,1,2,ink);}
                break;
            case TBedHeadTop or TBedFootTop or TBedSide or TBedEnd:
                Grain(0xc73a42);Box(0,0,1,16,0xf36150);Box(15,0,1,16,0x8e2c37);
                if(tile==TBedHeadTop) {Panel(1,1,14,7,0xffefd0);Box(0,9,16,1,0x892f37);}
                if(tile==TBedFootTop) {Box(1,12,14,2,0xe45642);Box(0,15,16,1,shade);}
                if(tile is TBedSide or TBedEnd){Box(0,8,16,8,tan);Box(0,8,16,1,shade);Box(2,11,12,5,shade);}
                if(tile==TBedEnd)Box(1,1,14,1,0xefa263);
                break;
            case TFarmland:
                Grain(0x794430);
                for(int x=0;x<16;x+=4){Box(x,0,1,16,0x492d29);Box(x+1,0,1,16,0xa25b32);}
                break;
            case >= TWheatCrop0 and <= TWheatCrop3:
            case >= TCarrotCrop0 and <= TPotatoCrop3:
            case TTallGrass or TTallGrassPlains or TTallGrassSavanna or TTallGrassSwamp: {
                int stage = tile is >= TWheatCrop0 and <= TWheatCrop3 ? tile - TWheatCrop0 :
                    tile >= TCarrotCrop0 ? (tile - TCarrotCrop0) % 4 : 2;
                bool ripe = tile==TWheatCrop3;
                if (tile==TCarrotCrop3||tile==TPotatoCrop3)
                    for(int i=0;i<3;i++) Panel(5*i+1,12,4,4,tile==TCarrotCrop3?0xf68b33:0xd0a34a);
                for(int x=2;x<16;x+=3){
                    int y=13-stage*4+Hash(x,1)%3;
                    int a=ripe ? 0xe3ac3c : grass;
                    Line(x,15,x-1,y,a); Line(x,15,x+2,y+2,a-0x131308);
                    if(ripe)Box(x-2,y,3,4,0xffcc57);
                    else Dot(x-1,y,a,25);
                }
                break;
            }
            case TRedFlower or TYellowFlower or TSapling or TTorch or TRail or TEnderCrystal:
                return ItemModels.Icon(tile switch { TRedFlower=>129, TYellowFlower=>130, TSapling=>128, TTorch=>9, TRail=>91, _=>108 });
            case TTNT or TTNTSide or TTNTTop or TTNTBottom:
                Grain(0xc6352c);
                for(int x=0;x<16;x+=4) {Box(x,0,1,16,0x96252c); Box(x+1,0,1,16,0xf15d39);}
                if(tile is TTNT or TTNTSide) {
                    Box(0,5,16,6,0xffdeb8);Box(4,6,8,1,ink);Box(7,6,2,4,ink);
                    if(tile==TTNT)Box(1,12,14,2,ink);
                } else {
                    for(int y=0;y<16;y+=4)Box(0,y,16,1,shade);
                    if(tile==TTNTTop){Box(5,5,6,6,ink);Box(7,7,2,2,shade);}
                }
                break;
            case TMobSpawner:
                Grain(0x203341); Glint(7,6,0xffb33d); Glint(10,10,0xd76533);
                for(int x=0;x<=15;x+=5){Box(x,0,1,16,0x50707a);Box(0,x,16,1,0x40576a);}
                break;
            case TWeb:
                for(int i=1;i<9;i+=3){
                    Line(8,i,15-i,8,0xddedef); Line(8,i,i,8,0xcbe5e5);
                    Line(i,8,8,15-i,0xf1faf6); Line(8,15-i,15-i,8,0xd6e6ee);
                }
                Line(0,0,15,15,0xd2e6ee); Line(15,0,0,15,0xe7f0e8);break;
            case TPressurePlate: Panel(0,0,16,16,0x8994a3); Panel(2,2,12,12,0x99a4b3); break;
            case TChiseledSandstone:
                Grain(0xd9b371); Panel(1,1,14,14,0xd5ae6a);
                for(int i=0;i<6;i++) Box(7-i,3+i,2+i*2,10-i*2,i%2==0?0xf0ca80:0xa5784a);
                break;
            case TNetherrack: Rock(0x923a41);Line(3,0,7,9,0x5c2932);Line(7,9,4,12,0x65222c);break;
            case TSoulSand:
                Rock(0x715045);
                foreach(var (x,y) in new[]{(1,2),(8,9)}) {
                    Box(x,y,2,3,shade); Box(x+4,y,2,3,shade); Box(x+2,y+4,2,2,shade);
                }
                break;
            case TGlowstone: {
                // Warm amber mica, with muted borders to retain grain in the bloom pass.
                Grain(0xb87632,2);
                ReadOnlySpan<(int X,int Y,int W,int H)> clasts=[
                    (0,2,3,4),(4,0,3,3),(8,2,3,4),(12,0,4,3),(13,5,3,4),
                    (2,7,4,3),(7,7,4,4),(0,12,4,4),(5,11,3,3),(10,12,4,4)];
                foreach(var (x,y,w,h) in clasts){
                    Box(x,y+1,w,h-1,0xe5a24e);
                    Box(x+1,y,w-2,2,0xe9b763);
                    Dot(x+1,y+1,0xf6d587);
                    Dot(x+w-1,y+h-1,0xd69c54);
                }
                break;
            }
            case TNetherPortal or TEndPortal or TVoidGate:
                Grain(tile==TEndPortal?0x183042:tile==TVoidGate?0x37225a:0x882875,2);
                for(int y=0;y<16;y++) Dot(Hash(y,0)%16,y,0xcca8f7,10,184);
                Glint(4,6,0x55b5e1);Glint(10,11,0xcea1e3);
                break;
            case TDoorLower or TDoorUpper:
                Wood(0xb36739);Panel(2,2,12,12,0x91452d);
                if(tile==TDoorLower){Panel(4,4,8,8,tan); Panel(11,2,3,3,brass);}
                else for(int i=3;i<12;i+=6)for(int y=3;y<12;y+=6)
                    for(int x=0;x<4;x++)for(int j=0;j<4;j++)Dot(x+i,y+j,0xa0cdd9,0,40);
                break;
            case TEndStone: Rock(0xd6cb92);for(int i=0;i<10;i++)Dot(Hash(i,0)%16,Hash(i,1)%16,0xada775);break;
            case TEndPortalFrame:
                Panel(0,0,16,16,0xc6bf86);Panel(2,2,12,12,0x20685f); Panel(5,5,6,6,ink); Glint(7,8,0x79e9bf); break;
            case TChorusPlant or TChorusFlower:
                Grain(0x774773);for(int x=2;x<16;x+=5)Box(x,0,1,16,0x9b548f);
                if(tile==TChorusFlower){Panel(3,3,10,10,0xce69b9);Glint(7,7,0xffce8c);}
                break;
            case TFire:
                for(int x=0;x<16;x++){int y=Hash(x/2,2)%10;Box(x,y,1,16,0xff7424);Box(x,y+4,1,16,0xffcb47);}
                break;
            case TJukeboxTop or TJukeboxSide:
                Wood(0x994738);
                if(tile==TJukeboxTop){Panel(1,1,14,14,0x80372f);Box(3,7,10,2,ink);}
                else for(int i=1;i<=8;i+=7){Panel(i,4,7,8,shade);Box(i+2,6,3,4,0xe99f46);}
                break;
            case THeart or THeartEmpty or THeartParticle or TFood or TFoodEmpty
                or TArmorIcon or TArmorIconEmpty or TArmorIconHalf:
                return Badge(tile);
            // Reserved inventory artwork without an active ItemDefinition.
            case TRedstoneDust: Box(2,10,12,3,0xaf1f31);Box(4,7,8,4,0xe82a34);Glint(9,5,0xff7251); break;
            case TClay: Panel(2,5,12,7,0xb19b91);Box(5,3,7,4,0xdabfa5);break;
            case TSaddle: Panel(2,4,12,8,tan); Panel(5,5,6,5,shade); Box(6,12,3,3,brass); break;
            case TEnchantedBook: Panel(2,2,12,12,0x954680);Box(2,12,11,2,0xfff3c2);Glint(8,7,brass);break;
            default: throw new InvalidDataException($"Missing tile recipe: {name} ({tile})");
        }
        return p;
    }

    private static Color[] Badge(int tile) {
        bool armor = tile is TArmorIcon or TArmorIconEmpty or TArmorIconHalf;
        bool food = tile is TFood or TFoodEmpty;
        string[] art = armor ? [
            "..##......##..",".#oo#....#oo#.","#ohho####ohho#","#ohhofhhfohho#","#ooooffffoooo#",
            ".##offfffo##..","..#offffffo#..","..#ooffffoo#..","..#oooffooo#..","..#oooooooo#..","..##########.."
        ] : food ? [
            "......#####...","....##hhfff#..","...#hhffffff#.","...#hfffffff#.","...#fffffffo#.",
            "...#ffffffoo#.","...#fffoooo#..","..#b#oooo##...","..#bb####.....",".##b#.........","#bbb#.........",".###.........."
        ] : [
            "..####..####..",".#hhff##ffff#.","#hhffffffffff#","#hffffffffffo#","#fffffffffffo#",
            "#ffffffffffoo#",".#ffffffffoo#.","..#ffffffoo#..","...#ffffoo#...","....#ffoo#....",".....#oo#.....","......##......"
        ];
        int fill = armor ? 0x83cde0 : food ? 0xee883e : tile==THeartParticle ? 0xff6791 : 0xec4155;
        var result = new Color[256];
        for(int y=0;y<art.Length;y++)
        for(int x=0;x<art[y].Length;x++) {
            bool empty = tile is TArmorIconEmpty or THeartEmpty or TFoodEmpty || (tile==TArmorIconHalf && x>=7);
            result[x+1+(y+2)*16] = art[y][x] switch {
                '.' => Color.Blank, '#' => Ink(empty ? 0x322b35 : 0x271f2a),
                _ when empty => Ink(art[y][x] == 'o' ? 0x534a55 : 0x736775),
                'o' => Ink(fill,-46), 'h' => Ink(0xffedc8), 'b' => Ink(0xe9d0a6), _ => Ink(fill)
            };
        }
        return result;
    }
}
