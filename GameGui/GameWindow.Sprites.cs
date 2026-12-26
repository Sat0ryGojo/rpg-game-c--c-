using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using GameGui.Models;

namespace GameGui;

public sealed partial class GameWindow
{
#pragma warning disable CS8618
    private WriteableBitmap sprHero = null!;
    private WriteableBitmap sprHeroLeft = null!;
    private WriteableBitmap sprSlime = null!;
    private WriteableBitmap sprGoblin = null!;
    private WriteableBitmap sprWisp = null!;
    private WriteableBitmap sprTreant = null!;
    private WriteableBitmap sprTree = null!;
    private WriteableBitmap sprDarkTree = null!;
    private WriteableBitmap sprRock = null!;
    private WriteableBitmap sprIronOre = null!;
    private WriteableBitmap sprGoldOre = null!;
    private WriteableBitmap sprBush = null!;
    private WriteableBitmap sprMushroom = null!;
    private WriteableBitmap sprPotion = null!;
#pragma warning restore CS8618

    private readonly Dictionary<ItemId, WriteableBitmap> itemSprites = new();

    private void InitSprites()
    {
        var heroRows = new[]
        {
            "....dd....",
            "...dggd...",
            "..dggggd..",
            "..dssssd..",
            "..dsesed..",
            "..dggggd..",
            ".dggggggd.",
            ".dgbyybgd.",
            ".dggggggd.",
            "..dd..dd..",
            "..bb..bb..",
            "..bb..bb.."
        };
        var heroPalette = new Dictionary<char, Color>
        {
            ['d'] = Color.FromRgb(24, 72, 42),
            ['g'] = Color.FromRgb(63, 163, 77),
            ['s'] = Color.FromRgb(242, 201, 160),
            ['e'] = Color.FromRgb(30, 30, 35),
            ['b'] = Color.FromRgb(92, 58, 33),
            ['y'] = Color.FromRgb(255, 209, 102)
        };
        sprHero = CreateSprite(heroRows, heroPalette, false);
        sprHeroLeft = CreateSprite(heroRows, heroPalette, true);

        sprSlime = CreateSprite(new[]
        {
            "...dddd...",
            "..dggggd..",
            ".dglggggd.",
            ".dggggggd.",
            "dggegggegd",
            "dggggggggd",
            "dggggggggd",
            ".dddddddd."
        }, new Dictionary<char, Color>
        {
            ['d'] = Color.FromRgb(22, 105, 62),
            ['g'] = Color.FromRgb(76, 224, 122),
            ['l'] = Color.FromRgb(180, 255, 205),
            ['e'] = Color.FromRgb(20, 20, 20)
        });

        sprGoblin = CreateSprite(new[]
        {
            "g..dddd..g",
            ".gdggggdg.",
            "..dgrrgd..",
            "..dggggd..",
            ".dbbbbbbd.",
            "gdbbbbbbdm",
            "g.dbbbbd.m",
            "..dggggd..",
            "..dd..dd..",
            "..bb..bb.."
        }, new Dictionary<char, Color>
        {
            ['d'] = Color.FromRgb(44, 74, 30),
            ['g'] = Color.FromRgb(94, 140, 49),
            ['r'] = Color.FromRgb(255, 59, 48),
            ['b'] = Color.FromRgb(110, 66, 38),
            ['m'] = Color.FromRgb(205, 215, 225)
        });

        sprWisp = CreateSprite(new[]
        {
            "....oo....",
            "..ooppoo..",
            ".oppppppo.",
            ".oppwwppo.",
            "opwcwwcwpo",
            "opwwwwwwpo",
            ".oppwwppo.",
            ".oppppppo.",
            "..oo..oo..",
            "..o....o.."
        }, new Dictionary<char, Color>
        {
            ['o'] = Color.FromRgb(106, 13, 173),
            ['p'] = Color.FromRgb(199, 125, 255),
            ['w'] = Colors.White,
            ['c'] = Color.FromRgb(0, 245, 212)
        });

        sprTreant = CreateSprite(new[]
        {
            "....gggggg....",
            "..ggllllllgg..",
            ".ggllggggllgg.",
            ".gllgkkkkglgg.",
            "..ggkbbbbkgg..",
            "..kkbbbbbbkk..",
            ".kkbbybbybbkk.",
            "kkbbbbbbbbbbkk",
            "kbbkbbkkbbkbbk",
            "kbbkbbbbbbkbbk",
            "kk.kbbbbbbk.kk",
            "...kbbbbbbk...",
            "...kbbkkbbk...",
            "..kkbk..kbkk..",
            ".kkbbk..kbbkk.",
            ".kkkk....kkkk."
        }, new Dictionary<char, Color>
        {
            ['k'] = Color.FromRgb(59, 35, 20),
            ['b'] = Color.FromRgb(107, 66, 38),
            ['g'] = Color.FromRgb(45, 106, 79),
            ['l'] = Color.FromRgb(82, 183, 136),
            ['y'] = Color.FromRgb(255, 183, 3)
        });

        var treeRows = new[]
        {
            "......dddd......",
            "....ddmmmmdd....",
            "...dmmggggmmd...",
            "..dmggllllggmd..",
            "..dmglcgglggmd..",
            ".dmmggggggggmmd.",
            ".dmggllggllggmd.",
            "dmmggggcgggggmmd",
            "dmmggggggggggmmd",
            "ddmmmmggggmmmmdd",
            ".dmmggllllggmmd.",
            "dmmggggggcgggmmd",
            "dmmmggggggggmmmd",
            ".ddmmmmmmmmmmdd.",
            "..dddmmmmmmddd..",
            ".....kkbbkk.....",
            ".....kkbbkk.....",
            ".....kkbbkk.....",
            "....kkbbbbkk....",
            "....kkkkkkkk...."
        };

        sprTree = CreateSprite(treeRows, new Dictionary<char, Color>
        {
            ['d'] = Color.FromRgb(13, 43, 36),
            ['m'] = Color.FromRgb(27, 77, 62),
            ['g'] = Color.FromRgb(46, 125, 91),
            ['l'] = Color.FromRgb(82, 183, 136),
            ['c'] = Color.FromRgb(114, 239, 221),
            ['k'] = Color.FromRgb(59, 35, 20),
            ['b'] = Color.FromRgb(92, 58, 33)
        });

        sprDarkTree = CreateSprite(treeRows, new Dictionary<char, Color>
        {
            ['d'] = Color.FromRgb(16, 18, 32),
            ['m'] = Color.FromRgb(30, 38, 60),
            ['g'] = Color.FromRgb(44, 62, 80),
            ['l'] = Color.FromRgb(74, 105, 122),
            ['c'] = Color.FromRgb(185, 130, 255),
            ['k'] = Color.FromRgb(36, 22, 18),
            ['b'] = Color.FromRgb(64, 40, 32)
        });

        sprRock = CreateSprite(new[]
        {
            "..kkkkkk..",
            ".kssSSssk.",
            "kssSSsssdk",
            "ksssssdddk",
            "kssdddsddk",
            "kdddddddkk",
            ".kkkkkkkk.",
            ".........."
        }, new Dictionary<char, Color>
        {
            ['k'] = Color.FromRgb(42, 46, 52),
            ['d'] = Color.FromRgb(84, 90, 100),
            ['s'] = Color.FromRgb(130, 136, 146),
            ['S'] = Color.FromRgb(185, 192, 202)
        });

        var oreRows = new[]
        {
            "..kkkkkk..",
            ".kssiiSsk.",
            "ksIIisssdk",
            "kssiisIidk",
            "ksddiIdddk",
            "kdddddddkk",
            ".kkkkkkkk.",
            ".........."
        };

        sprIronOre = CreateSprite(oreRows, new Dictionary<char, Color>
        {
            ['k'] = Color.FromRgb(42, 46, 52),
            ['d'] = Color.FromRgb(74, 80, 92),
            ['s'] = Color.FromRgb(120, 128, 138),
            ['S'] = Color.FromRgb(170, 178, 190),
            ['i'] = Color.FromRgb(105, 155, 195),
            ['I'] = Color.FromRgb(185, 225, 250)
        });

        sprGoldOre = CreateSprite(oreRows, new Dictionary<char, Color>
        {
            ['k'] = Color.FromRgb(42, 46, 52),
            ['d'] = Color.FromRgb(84, 82, 76),
            ['s'] = Color.FromRgb(128, 126, 120),
            ['S'] = Color.FromRgb(178, 176, 168),
            ['i'] = Color.FromRgb(218, 158, 22),
            ['I'] = Color.FromRgb(255, 228, 92)
        });

        sprBush = CreateSprite(new[]
        {
            "...dddd...",
            ".ddgllgdd.",
            "dgglgglggd",
            "dgrggggrgd",
            "dggggggggd",
            ".dgdggdgd.",
            "..dddddd..",
            ".........."
        }, new Dictionary<char, Color>
        {
            ['d'] = Color.FromRgb(22, 66, 36),
            ['g'] = Color.FromRgb(56, 142, 72),
            ['l'] = Color.FromRgb(120, 210, 108),
            ['r'] = Color.FromRgb(235, 92, 92)
        });

        sprMushroom = CreateSprite(new[]
        {
            "..dddd..",
            ".dppppd.",
            "dpcpppcd",
            "dppppppd",
            ".dddddd.",
            "..dssd..",
            "..dssd..",
            "..dddd.."
        }, new Dictionary<char, Color>
        {
            ['d'] = Color.FromRgb(36, 0, 70),
            ['p'] = Color.FromRgb(123, 44, 191),
            ['c'] = Color.FromRgb(0, 245, 212),
            ['s'] = Color.FromRgb(224, 225, 221)
        });

        sprPotion = CreateSprite(new[]
        {
            "..kkk..",
            "..kck..",
            ".kkwkk.",
            "krwrrrk",
            "krrrrrk",
            "krrrrrk",
            ".krrrk.",
            "..kkk.."
        }, new Dictionary<char, Color>
        {
            ['k'] = Color.FromRgb(30, 30, 35),
            ['c'] = Color.FromRgb(200, 159, 114),
            ['r'] = Color.FromRgb(230, 57, 70),
            ['w'] = Color.FromRgb(255, 179, 193)
        });

        InitItemSprites();
        InitCaveSprites();
    }

    private void InitItemSprites()
    {
        var pal = new Dictionary<char, Color>
        {
            ['b'] = Color.FromRgb(107, 66, 38),
            ['B'] = Color.FromRgb(156, 102, 57),
            ['d'] = Color.FromRgb(62, 36, 20),
            ['D'] = Color.FromRgb(94, 58, 36),
            ['s'] = Color.FromRgb(125, 130, 138),
            ['S'] = Color.FromRgb(182, 188, 198),
            ['k'] = Color.FromRgb(68, 72, 80),
            ['i'] = Color.FromRgb(107, 146, 178),
            ['I'] = Color.FromRgb(176, 216, 240),
            ['g'] = Color.FromRgb(212, 155, 26),
            ['G'] = Color.FromRgb(255, 223, 89),
            ['f'] = Color.FromRgb(61, 139, 55),
            ['F'] = Color.FromRgb(115, 201, 91),
            ['r'] = Color.FromRgb(201, 48, 48),
            ['R'] = Color.FromRgb(255, 102, 102),
            ['w'] = Color.FromRgb(242, 232, 213),
            ['c'] = Color.FromRgb(90, 200, 250),
            ['C'] = Color.FromRgb(190, 235, 255)
        };

        itemSprites[ItemId.Wood] = CreateSprite(new[]
        {
            "........",
            ".bbbbbb.",
            ".bBBBBb.",
            ".bBbbBb.",
            ".bBBBBb.",
            ".bbbbbb.",
            "........",
            "........"
        }, pal);

        itemSprites[ItemId.DarkWood] = CreateSprite(new[]
        {
            "........",
            ".dddddd.",
            ".dDDDDd.",
            ".dDddDd.",
            ".dDDDDd.",
            ".dddddd.",
            "........",
            "........"
        }, pal);

        itemSprites[ItemId.Stone] = CreateSprite(new[]
        {
            "........",
            "..kkkk..",
            ".kssssk.",
            ".ksSSsk.",
            ".kssssk.",
            "..kkkk..",
            "........",
            "........"
        }, pal);

        itemSprites[ItemId.IronOre] = CreateSprite(new[]
        {
            "........",
            "...ii...",
            "..iIIi..",
            ".kIiiIk.",
            ".kiIIik.",
            "..kkkk..",
            "........",
            "........"
        }, pal);

        itemSprites[ItemId.GoldOre] = CreateSprite(new[]
        {
            "........",
            "...gg...",
            "..gGGg..",
            ".kGggGk.",
            ".kgGGgk.",
            "..kkkk..",
            "........",
            "........"
        }, pal);

        itemSprites[ItemId.Fiber] = CreateSprite(new[]
        {
            "....F...",
            "..F.f...",
            "..f.F.F.",
            "...ff.f.",
            "..fFff..",
            "...ff...",
            "...f....",
            "........"
        }, pal);

        itemSprites[ItemId.Mushroom] = CreateSprite(new[]
        {
            "..rrrr..",
            ".rRrrRr.",
            "rrrrrrrr",
            "..wwww..",
            "...ww...",
            "...ww...",
            "..wwww..",
            "........"
        }, pal);

        itemSprites[ItemId.PotionHP] = CreateSprite(new[]
        {
            "...bb...",
            "...ww...",
            "..wRRw..",
            ".wRRRRw.",
            ".wRrrRw.",
            ".wrrrrw.",
            "..wwww..",
            "........"
        }, pal);

        itemSprites[ItemId.ArmorShard] = CreateSprite(new[]
        {
            "...cc...",
            "..cCCc..",
            ".cCccCc.",
            ".cCCCCc.",
            "..cCCc..",
            "...cc...",
            "........",
            "........"
        }, pal);

        string[] MakeAxe(char m, char M) => new[]
        {
            "..........",
            $".....{M}{M}{m}..",
            $"....{M}{M}{m}{m}..",
            $"....{m}{m}b...",
            ".....b....",
            "....b.....",
            "...b......",
            "..b.......",
            ".b........",
            ".........."
        };

        string[] MakePickaxe(char m, char M) => new[]
        {
            "..........",
            $"..{M}{M}{M}{m}....",
            $".....{M}{m}...",
            $".....b{m}...",
            $"....b..{m}..",
            "...b......",
            "..b.......",
            ".b........",
            "..........",
            ".........."
        };

        string[] MakeSword(char m, char M) => new[]
        {
            "..........",
            $".......{M}{M}.",
            $"......{M}{m}{M}.",
            $".....{M}{m}...",
            $"....{M}{m}....",
            $"...{m}{m}.....",
            "..bbb.....",
            ".b.b......",
            "b.........",
            ".........."
        };

        itemSprites[ItemId.AxeWooden] = CreateSprite(MakeAxe('b', 'B'), pal);
        itemSprites[ItemId.AxeStone] = CreateSprite(MakeAxe('s', 'S'), pal);
        itemSprites[ItemId.AxeIron] = CreateSprite(MakeAxe('i', 'I'), pal);
        itemSprites[ItemId.PickaxeWooden] = CreateSprite(MakePickaxe('b', 'B'), pal);
        itemSprites[ItemId.PickaxeStone] = CreateSprite(MakePickaxe('s', 'S'), pal);
        itemSprites[ItemId.PickaxeIron] = CreateSprite(MakePickaxe('i', 'I'), pal);
        itemSprites[ItemId.SwordWooden] = CreateSprite(MakeSword('b', 'B'), pal);
        itemSprites[ItemId.SwordStone] = CreateSprite(MakeSword('s', 'S'), pal);
        itemSprites[ItemId.SwordIron] = CreateSprite(MakeSword('i', 'I'), pal);
    }

    private WriteableBitmap GetItemSprite(ItemId id) =>
        itemSprites.TryGetValue(id, out var bmp) ? bmp : sprPotion;

    private static WriteableBitmap CreateSprite(string[] rows, Dictionary<char, Color> palette, bool flipX = false)
    {
        int h = rows.Length;
        int w = rows[0].Length;
        var bmp = new WriteableBitmap(
            new PixelSize(w, h),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Premul);

        using var fb = bmp.Lock();
        var rowBuf = new byte[w * 4];
        for (int y = 0; y < h; y++)
        {
            Array.Clear(rowBuf, 0, rowBuf.Length);
            string row = rows[y];
            for (int x = 0; x < w; x++)
            {
                int sx = flipX ? (w - 1 - x) : x;
                char ch = row[sx];
                if (ch is not '.' && palette.TryGetValue(ch, out Color col))
                {
                    int i = x * 4;
                    rowBuf[i] = (byte)(col.B * col.A / 255);
                    rowBuf[i + 1] = (byte)(col.G * col.A / 255);
                    rowBuf[i + 2] = (byte)(col.R * col.A / 255);
                    rowBuf[i + 3] = col.A;
                }
            }
            Marshal.Copy(rowBuf, 0, IntPtr.Add(fb.Address, y * fb.RowBytes), rowBuf.Length);
        }

        return bmp;
    }

    private void DisposeSprites()
    {
        sprHero.Dispose();
        sprHeroLeft.Dispose();
        sprSlime.Dispose();
        sprGoblin.Dispose();
        sprWisp.Dispose();
        sprTreant.Dispose();
        sprTree.Dispose();
        sprDarkTree.Dispose();
        sprRock.Dispose();
        sprIronOre.Dispose();
        sprGoldOre.Dispose();
        sprBush.Dispose();
        sprMushroom.Dispose();
        sprPotion.Dispose();
        DisposeCaveSprites();
        foreach (var bmp in itemSprites.Values)
            bmp.Dispose();
        itemSprites.Clear();
    }
}
