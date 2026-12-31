using System.Collections.Generic;
using GravityDebt.Core;
using UnityEngine;

namespace GravityDebt.Run
{
    /// <summary>One cosmetic choice. A cost of 0 means everybody owns it.</summary>
    public sealed class BoardLook
    {
        public string Id { get; }
        public string Title { get; }
        public ShopCategory Category { get; }
        public int Cost { get; }
        /// <summary>For the four colour categories.</summary>
        public Color Color { get; }
        /// <summary>For Pattern and Shape: the number BoardStyle uses.</summary>
        public int Value { get; }

        internal BoardLook(string id, string title, ShopCategory category, int cost, Color color, int value)
        { Id = id; Title = title; Category = category; Cost = cost; Color = color; Value = value; }

        public void ApplyTo(BoardStyle style)
        {
            switch (Category)
            {
                case ShopCategory.Deck: style.Deck = Color; break;
                case ShopCategory.Accent: style.Accent = Color; break;
                case ShopCategory.Wheels: style.Wheels = Color; break;
                case ShopCategory.Trail: style.Trail = Color; break;
                case ShopCategory.Pattern: style.Pattern = Value; break;
                case ShopCategory.Shape: style.Shape = Value; break;
            }
        }
    }

    /// <summary>Every colour, pattern and shape in the shop. Ids are in saves, so never rename one.</summary>
    public static class BoardLooks
    {
        public static readonly ShopCategory[] Categories =
        {
            ShopCategory.Deck, ShopCategory.Accent, ShopCategory.Wheels, ShopCategory.Trail,
            ShopCategory.Pattern, ShopCategory.Shape
        };

        /// <summary>Grouped by category. The first of each is the default, and matches a new BoardStyle.</summary>
        public static IReadOnlyList<BoardLook> All { get; } = Build();

        static readonly Dictionary<string, BoardLook> byId = Index();

        public static BoardLook Find(string id) => id != null && byId.TryGetValue(id, out var look) ? look : null;

        public static BoardLook DefaultFor(ShopCategory category)
        {
            foreach (var look in All)
                if (look.Category == category) return look;
            return null;
        }

        static Dictionary<string, BoardLook> Index()
        {
            var index = new Dictionary<string, BoardLook>();
            foreach (var look in All) index.Add(look.Id, look);
            return index;
        }

        static List<BoardLook> Build()
        {
            var style = new BoardStyle();
            var all = new List<BoardLook>();

            void Paint(ShopCategory category, string id, string title, int cost, Color color) =>
                all.Add(new BoardLook(category.ToString().ToLowerInvariant() + "_" + id, title, category, cost, color, 0));
            void Hex(ShopCategory category, string id, string title, int cost, int rgb) =>
                Paint(category, id, title, cost, new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f));
            void Form(ShopCategory category, string id, string title, int cost, int value) =>
                all.Add(new BoardLook(category.ToString().ToLowerInvariant() + "_" + id, title, category, cost, Color.white, value));

            const ShopCategory deck = ShopCategory.Deck, accent = ShopCategory.Accent,
                wheels = ShopCategory.Wheels, trail = ShopCategory.Trail,
                pattern = ShopCategory.Pattern, shape = ShopCategory.Shape;

            Paint(deck, "brick", "Brick Dust", 0, style.Deck);
            Hex(deck, "slate", "Wet Slate", 0, 0x4A5568);
            Hex(deck, "maple", "Bare Maple", 0, 0xD9B07A);
            Hex(deck, "bottle", "Bottle Green", 25, 0x1F7A5A);
            Hex(deck, "harbour", "Harbour Blue", 25, 0x2463A8);
            Hex(deck, "plum", "Bruised Plum", 25, 0x6B3074);
            Hex(deck, "mustard", "Mustard", 40, 0xD8A21B);
            Hex(deck, "bubble", "Bubblegum", 40, 0xF486B4);
            Hex(deck, "mint", "Mint Tin", 40, 0x9BE3C5);
            Hex(deck, "coal", "Coal Cellar", 60, 0x17181C);
            Hex(deck, "bone", "Bone White", 60, 0xF3EDE0);
            Hex(deck, "voltage", "High Voltage", 100, 0xC6FF1A);

            Paint(accent, "amber", "Streetlight Amber", 0, style.Accent);
            Hex(accent, "chalk", "Chalk", 0, 0xF7F4EC);
            Hex(accent, "ink", "Ink", 0, 0x1B2033);
            Hex(accent, "cherry", "Cherry", 20, 0xD42B3C);
            Hex(accent, "sky", "Clear Sky", 20, 0x6EC3F4);
            Hex(accent, "moss", "Moss", 20, 0x6F8F3A);
            Hex(accent, "lilac", "Lilac", 30, 0xB79CED);
            Hex(accent, "coral", "Coral", 30, 0xFF7A66);
            Hex(accent, "teal", "Deep Teal", 30, 0x0E7C86);
            Hex(accent, "copper", "Copper Pipe", 50, 0xB8693A);
            Hex(accent, "magenta", "Hot Magenta", 50, 0xF01E8C);
            Hex(accent, "gilt", "Gilt Edge", 90, 0xFFD447);

            Paint(wheels, "cream", "Cream", 0, style.Wheels);
            Hex(wheels, "soot", "Soot", 0, 0x24262B);
            Hex(wheels, "clay", "Clay", 0, 0xB5583B);
            Hex(wheels, "lime", "Lime", 20, 0x9AD62F);
            Hex(wheels, "ocean", "Ocean", 20, 0x1E88C9);
            Hex(wheels, "rose", "Rose", 20, 0xF0708F);
            Hex(wheels, "grape", "Grape", 30, 0x7B45B8);
            Hex(wheels, "tangerine", "Tangerine", 30, 0xFF8A1F);
            Hex(wheels, "seafoam", "Seafoam", 30, 0x7FE0C4);
            Hex(wheels, "scarlet", "Scarlet", 40, 0xE0202A);
            Hex(wheels, "steel", "Brushed Steel", 60, 0xAEB6C2);
            Hex(wheels, "lemon", "Glow Lemon", 80, 0xF4FF52);

            Paint(trail, "mint", "Mint Wake", 0, style.Trail);
            Hex(trail, "ember", "Ember", 0, 0xFF8B3D);
            Hex(trail, "frost", "Frost", 0, 0xBFE8FF);
            Hex(trail, "blush", "Blush", 25, 0xFF9EC4);
            Hex(trail, "violet", "Violet Hour", 25, 0x9A6BFF);
            Hex(trail, "acid", "Acid Rain", 25, 0xB4FF3B);
            Hex(trail, "azure", "Azure", 40, 0x2FA8FF);
            Hex(trail, "crimson", "Crimson", 40, 0xFF2F4E);
            Hex(trail, "sunbeam", "Sunbeam", 40, 0xFFE15A);
            Hex(trail, "smoke", "Smoke", 60, 0x8C8F99);
            Hex(trail, "fuchsia", "Fuchsia Flash", 80, 0xFF3BE0);
            Hex(trail, "starlight", "Starlight", 120, 0xFFFFFF);

            Form(pattern, "plain", "Plain", 0, 0);
            Form(pattern, "stripes", "Stripes", 0, 1);
            Form(pattern, "halves", "Half and Half", 40, 2);
            Form(pattern, "chevrons", "Chevrons", 60, 3);
            Form(pattern, "dots", "Dots", 60, 4);
            Form(pattern, "flames", "Flames", 120, 5);
            Form(pattern, "grid", "Grid", 90, 6);

            Form(shape, "popsicle", "Classic Popsicle", 0, 0);
            Form(shape, "square", "Square Tail", 50, 1);
            Form(shape, "fish", "Fish", 80, 2);
            Form(shape, "cruiser", "Cruiser", 80, 3);
            Form(shape, "coffin", "Coffin", 150, 4);
            return all;
        }
    }
}
