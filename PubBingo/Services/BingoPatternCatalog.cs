// Created on Dec 9, 2026 @ 12:15:00 -> Built-in Pub Bingo winning pattern catalog (Standard, 4-Corners, Z-Diagonal, X, Blackout, etc.)
using PubBingo.Models;

namespace PubBingo.Services;

public static class BingoPatternCatalog
{
    public static IReadOnlyList<BingoPatternDefinition> GetBuiltInPatterns() =>
    [
        Create(
            key: "standard",
            name: "Standard Bingo (Any Line)",
            category: "Classic",
            shortRule: "Any 5 in a row — Horizontal, Vertical, or Diagonal",
            description: "Classic 75-ball Bingo! Complete any single 5-square horizontal row, vertical column, or corner-to-corner diagonal.",
            rows:
            [
                "10000",
                "01000",
                "11111",
                "00010",
                "00001"
            ],
            isAnyLine: true),

        Create(
            key: "four_corners",
            name: "4-Corners",
            category: "Quick Hit",
            shortRule: "Mark all 4 outside corner squares (B & O corners)",
            description: "Fast pub warm-up round! Cover the top-left, top-right, bottom-left, and bottom-right corners of your card.",
            rows:
            [
                "10001",
                "00000",
                "00000",
                "00000",
                "10001"
            ],
            freeSpaceIncluded: false),

        Create(
            key: "z_diagonal",
            name: "Z-Diagonal (Letter Z)",
            category: "Letters",
            shortRule: "Top row + Bottom row + Top-Right to Bottom-Left diagonal",
            description: "Form a bold Letter Z across your card: cover the entire top row, the diagonal from O-top through FREE to B-bottom, and the entire bottom row.",
            rows:
            [
                "11111",
                "00010",
                "00100",
                "01000",
                "11111"
            ]),

        Create(
            key: "double_bingo",
            name: "Double Bingo (Any 2 Lines)",
            category: "Classic",
            shortRule: "Complete any TWO separate 5-in-a-row lines on the same card",
            description: "Cover any two distinct horizontal, vertical, or diagonal lines on a single Bingo card.",
            rows:
            [
                "11111",
                "00100",
                "00100",
                "00100",
                "00100"
            ],
            isAnyLine: true),

        Create(
            key: "six_pack",
            name: "Pub Six-Pack (2×3 Block)",
            category: "Pub Specials",
            shortRule: "Any solid 2×3 or 3×2 block of 6 squares (shown centered)",
            description: "A bar-night favorite! Cover the 2×3 six-pack block highlighted on screen (or any 6-pack block if announced by the host).",
            rows:
            [
                "00000",
                "01110",
                "01110",
                "00000",
                "00000"
            ]),

        Create(
            key: "postage_stamp",
            name: "Postage Stamp (Top-Right 2×2)",
            category: "Quick Hit",
            shortRule: "Cover the 2×2 corner stamp in the top-right (G & O)",
            description: "Quick sprint game: cover the four squares forming a 2×2 postage stamp in the upper-right corner.",
            rows:
            [
                "00011",
                "00011",
                "00000",
                "00000",
                "00000"
            ],
            freeSpaceIncluded: false),

        Create(
            key: "double_postage",
            name: "Double Postage Stamp",
            category: "Pub Specials",
            shortRule: "Cover both top-left (B/I) and bottom-right (G/O) 2×2 stamps",
            description: "Cover two 2×2 postage stamps in opposite corners (top-left B/I and bottom-right G/O — 8 squares total).",
            rows:
            [
                "11000",
                "11000",
                "00000",
                "00011",
                "00011"
            ],
            freeSpaceIncluded: false),

        Create(
            key: "letter_x",
            name: "Letter X (Criss-Cross)",
            category: "Letters",
            shortRule: "Both full corner-to-corner diagonals intersecting at FREE",
            description: "Cover both corner-to-corner 5-square diagonals to form a giant X across the card.",
            rows:
            [
                "10001",
                "01010",
                "00100",
                "01010",
                "10001"
            ]),

        Create(
            key: "letter_t",
            name: "Letter T",
            category: "Letters",
            shortRule: "Entire top row + middle N column",
            description: "Cover all 5 squares across the top row plus the entire center N column straight down.",
            rows:
            [
                "11111",
                "00100",
                "00100",
                "00100",
                "00100"
            ]),

        Create(
            key: "letter_l",
            name: "Letter L",
            category: "Letters",
            shortRule: "Entire left B column + entire bottom row",
            description: "Cover all 5 squares down the B column and all 5 squares across the bottom row.",
            rows:
            [
                "10000",
                "10000",
                "10000",
                "10000",
                "11111"
            ],
            freeSpaceIncluded: false),

        Create(
            key: "plus_sign",
            name: "Plus Sign / Cross (+)",
            category: "Shapes",
            shortRule: "Middle row + middle N column intersecting at FREE",
            description: "Cover the 3rd horizontal row and the middle N vertical column to form a + cross.",
            rows:
            [
                "00100",
                "00100",
                "11111",
                "00100",
                "00100"
            ]),

        Create(
            key: "diamond",
            name: "Diamond",
            category: "Shapes",
            shortRule: "8-square diamond ring surrounding the center FREE space",
            description: "Cover the diamond ring connecting the middle of each outer edge around the center square.",
            rows:
            [
                "00100",
                "01010",
                "10001",
                "01010",
                "00100"
            ],
            freeSpaceIncluded: false),

        Create(
            key: "inside_square",
            name: "Small Picture Frame (Inside 3×3 Ring)",
            category: "Shapes",
            shortRule: "All 8 squares immediately surrounding the center FREE space",
            description: "Form a tight 3×3 picture frame directly around the center FREE square.",
            rows:
            [
                "00000",
                "01110",
                "01010",
                "01110",
                "00000"
            ],
            freeSpaceIncluded: false),

        Create(
            key: "picture_frame",
            name: "Outside Picture Frame (Border)",
            category: "Shapes",
            shortRule: "All 16 outer border squares around the edge of the card",
            description: "Cover the entire outer perimeter: top row, bottom row, B column, and O column (16 squares).",
            rows:
            [
                "11111",
                "10001",
                "10001",
                "10001",
                "11111"
            ],
            freeSpaceIncluded: false),

        Create(
            key: "kite",
            name: "Flying Kite",
            category: "Pub Specials",
            shortRule: "Top-left 2×2 diamond head + diagonal tail to bottom-right",
            description: "Cover the 2×2 square in the top-left (B/I) plus the diagonal tail running through FREE to the bottom-right O corner.",
            rows:
            [
                "11000",
                "11000",
                "00100",
                "00010",
                "00001"
            ]),

        Create(
            key: "blackout",
            name: "Blackout / Coverall (Full Card)",
            category: "Jackpot",
            shortRule: "Cover ALL 25 squares on the entire Bingo card!",
            description: "Grand Finale Jackpot round! Every single number on the player's 5×5 Bingo card must be called.",
            rows:
            [
                "11111",
                "11111",
                "11111",
                "11111",
                "11111"
            ])
    ];

    public static BingoPatternDefinition GetByKeyOrDefault(string? key)
    {
        var all = GetBuiltInPatterns();
        if (!string.IsNullOrWhiteSpace(key))
        {
            var found = all.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase));
            if (found != null) return Clone(found);
        }
        return Clone(all[0]);
    }

    public static BingoPatternDefinition Clone(BingoPatternDefinition source) => new()
    {
        Id = source.Id,
        Key = source.Key,
        Name = source.Name,
        Category = source.Category,
        ShortRule = source.ShortRule,
        Description = source.Description,
        Cells = [.. source.Cells],
        IsAnyLinePattern = source.IsAnyLinePattern,
        FreeSpaceIncluded = source.FreeSpaceIncluded,
        IsBuiltIn = source.IsBuiltIn
    };

    private static BingoPatternDefinition Create(
        string key,
        string name,
        string category,
        string shortRule,
        string description,
        string[] rows,
        bool isAnyLine = false,
        bool freeSpaceIncluded = true)
    {
        if (rows.Length != 5 || rows.Any(r => r.Length != 5))
            throw new ArgumentException($"Pattern '{key}' must specify five 5-character rows.");

        var cells = new bool[25];
        for (int r = 0; r < 5; r++)
        {
            for (int c = 0; c < 5; c++)
            {
                cells[r * 5 + c] = rows[r][c] == '1';
            }
        }

        return new BingoPatternDefinition
        {
            Key = key,
            Name = name,
            Category = category,
            ShortRule = shortRule,
            Description = description,
            Cells = cells,
            IsAnyLinePattern = isAnyLine,
            FreeSpaceIncluded = freeSpaceIncluded,
            IsBuiltIn = true
        };
    }
}
