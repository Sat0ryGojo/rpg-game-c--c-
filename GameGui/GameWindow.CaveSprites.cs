using System.Collections.Generic;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GameGui.Models;
using GameGui.World;

namespace GameGui;

public sealed partial class GameWindow
{
    private readonly Dictionary<BlockKind, WriteableBitmap> blockSprites = new();
    private WriteableBitmap entranceSprite = null!;
    private WriteableBitmap caveFloor = null!;
    private WriteableBitmap mineFloor = null!;
    private WriteableBitmap horizontalRails = null!;
    private WriteableBitmap verticalRails = null!;
    private WriteableBitmap mineSupports = null!;
    private WriteableBitmap caveWater = null!;
    private WriteableBitmap caveLava = null!;
    private WriteableBitmap slateMite = null!;
    private WriteableBitmap crystalRay = null!;
    private WriteableBitmap vaultWarden = null!;
    private readonly Pen buildValidPen = new(Brushes.PaleGreen, 1);
    private readonly Pen buildInvalidPen = new(Brushes.Tomato, 1);
    private readonly IBrush crystalShotBrush = new SolidColorBrush(Color.Parse("#6FF2E5"));

    private static WriteableBitmap Paint(string shade, string baseColor, string light, string accent, string[] rows) =>
        CreateSprite(rows, new Dictionary<char, Color>
        {
            ['s'] = Color.Parse(shade),
            ['b'] = Color.Parse(baseColor),
            ['l'] = Color.Parse(light),
            ['a'] = Color.Parse(accent)
        });

    private void InitCaveSprites()
    {
        string[] rock = { "llllllll", "lbbbbbbs", "lbslbbbs", "lbbssbbs", "lbbbblls", "lbbsbbbs", "lbbbbbbs", "ssssssss" };
        string[] boards = { "llllllll", "lbbbbbbs", "lbsbbsbs", "ssssssss", "llllllll", "lbbsbbbs", "lbbbbbbs", "ssssssss" };
        string[] ore = { "llllllll", "lbbbbbbs", "lbabbabs", "lbaaaabs", "lbblabbs", "lbbbsbbs", "lbabbbbs", "ssssssss" };
        string[] brick = { "llllllll", "lbbbsbbs", "lbbbsbbs", "ssssssss", "llllllll", "lsbbbbbs", "lsbbbbbs", "ssssssss" };

        blockSprites.Add(BlockKind.Dirt, Paint("#493323", "#865538", "#A8764C", "#BA8E5B", rock));
        blockSprites.Add(BlockKind.Stone, Paint("#323740", "#626B77", "#929BA4", "#B9C1CB", rock));
        blockSprites.Add(BlockKind.Wood, Paint("#634225", "#A57543", "#CE9B5A", "#E8BC77", boards));
        blockSprites.Add(BlockKind.DarkWood, Paint("#3A2937", "#6F4A50", "#956060", "#BC8471", boards));
        blockSprites.Add(BlockKind.Slate, Paint("#28293E", "#454861", "#696B8A", "#9CA0C3", rock));
        blockSprites.Add(BlockKind.Crystal, Paint("#243448", "#3F5370", "#7291AA", "#65F0DD", ore));
        blockSprites.Add(BlockKind.Brick, Paint("#33252F", "#704650", "#AA7070", "#CB9790", brick));
        blockSprites.Add(BlockKind.Iron, Paint("#372D37", "#615460", "#8D7F88", "#E0A481", ore));
        blockSprites.Add(BlockKind.Diamond, Paint("#26384F", "#4A5C78", "#88B1CE", "#B2F4FF", ore));
        blockSprites.Add(BlockKind.Gold, Paint("#392E30", "#6D5450", "#A28269", "#F4CE63", ore));
        blockSprites.Add(BlockKind.Cache, Paint("#382939", "#885340", "#CD8E50", "#FFE49C",
            new[] { "..llll..", ".lbbbbl.", "lbbabbbs", "laaaaaas", "sbbalbbs", "sbbalbbs", "sbbbbbbs", "ssssssss" }));

        foreach (var block in new[] { BlockKind.Dirt, BlockKind.Slate, BlockKind.Crystal, BlockKind.Brick, BlockKind.Diamond })
            itemSprites.Add(Blocks.Material(block), blockSprites[block]);

        caveFloor = Paint("#211D31", "#2A263B", "#353047", "#433B55",
            new[] { "bbbbbbbb", "bbslbbbb", "bbbbbbbb", "bbbbabbb", "bbbbbbbb", "sbbbbbbb", "bbbbbblb", "bbbbbbbb" });
        mineFloor = Paint("#3C2D2A", "#574333", "#6B5340", "#886C4E",
            new[] { "llllllll", "bbbbbbbb", "bbsbbbbb", "ssssssss", "llllllll", "bbbbbabb", "bbbbbbbb", "ssssssss" });
        string[] tracks = { "sbbbbbbb", "aaaaaaal", "lbbbbbbb", "lbbbbbbb", "sbbbbbbb", "aaaaaaal", "lbbbbbbb", "lbbbbbbb" };
        horizontalRails = Paint("#563B2F", "#483629", "#987452", "#B9AAA0", tracks);
        verticalRails = Paint("#563B2F", "#483629", "#987452", "#B9AAA0", RotateSprite(tracks));
        mineSupports = Paint("#38251E", "#604234", "#A77E54", "#D1A571",
            new[] { "llllllll", "laaaaabl", "lssssssl", "lbsbbsbl", "lbsbbsbl", "lbsbbsbl", "lbsbbsbl", "ssssssss" });
        caveWater = Paint("#12364C", "#185269", "#217489", "#3395A0",
            new[] { "bsbbbbbb", "bbllllll", "bbbbbbbb", "bbbaabbb", "bbbbbbbb", "sbbbbbbs", "llllbbbb", "bbbbbbbb" });
        caveLava = Paint("#9A321B", "#C95421", "#EC7925", "#FFB951",
            new[] { "ssbllabs", "bbbllaab", "llbbblab", "allaabbs", "bblabssb", "sbllbbbl", "sbabblla", "blaabbbs" });
        entranceSprite = Paint("#211825", "#392B39", "#A37B59", "#F6C37B",
            new[] { ".llllll.", "lsbbbbsl", "lsalalsl", "lsaaalsl", "lsalalsl", "lsaaalsl", "lsbbsbsl", ".llllll." });
        slateMite = Paint("#35242A", "#9A543B", "#D58A56", "#FFE0AF",
            new[] { "...ll...", "..lbbl..", "slsbbsls", ".lbaabl.", "slbbbbls", ".slllls.", "s.s..s.s", "........" });
        crystalRay = Paint("#253450", "#44658A", "#69D8E3", "#D2FFF1",
            new[] { "...ll...", "..lbbl..", ".lbaalb.", "lbbaabbl", "llblblll", ".lbbbbl.", "..lssl..", "...ll..." });
        vaultWarden = Paint("#392534", "#734450", "#B37A5C", "#FFD272",
            new[] { "..llll..", ".lbbbbl.", ".lbaabl.", "slbbbbls", "slbaabls", "slbaabls", ".sbbbbs.", ".ss..ss." });
    }

    private static string[] RotateSprite(string[] pixels)
    {
        int size = pixels.Length;
        var rotated = new string[size];
        for (int y = 0; y < size; y++)
        {
            var row = new char[size];
            for (int x = 0; x < size; x++) row[x] = pixels[size - 1 - x][y];
            rotated[y] = new string(row);
        }
        return rotated;
    }

    private WriteableBitmap UndergroundSprite(TileData tile) => tile.Type switch
    {
        ChunkManager.WaterFloor => caveWater,
        ChunkManager.LavaFloor => caveLava,
        ChunkManager.MineFloor => tile.Decoration switch
        {
            1 => horizontalRails,
            2 => verticalRails,
            3 => mineSupports,
            _ => mineFloor
        },
        _ => caveFloor
    };

    private void DisposeCaveSprites()
    {
        foreach (var (kind, sprite) in blockSprites)
        {
            // The inventory owns the shared material sprites.
            if (kind is not (BlockKind.Dirt or BlockKind.Slate or BlockKind.Crystal or BlockKind.Brick or BlockKind.Diamond))
                sprite.Dispose();
        }
        entranceSprite.Dispose();
        caveFloor.Dispose();
        mineFloor.Dispose();
        horizontalRails.Dispose();
        verticalRails.Dispose();
        mineSupports.Dispose();
        caveWater.Dispose();
        caveLava.Dispose();
        slateMite.Dispose();
        crystalRay.Dispose();
        vaultWarden.Dispose();
    }
}
