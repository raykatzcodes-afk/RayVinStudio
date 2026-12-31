using System;
using System.Collections.Generic;
using UnityEngine;

namespace GravityDebt.Core
{
    /// <summary>How the player's board looks. Saved with their progress.</summary>
    [Serializable]
    public sealed class BoardStyle
    {
        public Color Deck = new Color(0.93f, 0.36f, 0.24f);
        public Color Accent = new Color(0.98f, 0.75f, 0.3f);
        public Color Wheels = new Color(0.96f, 0.9f, 0.78f);
        public Color Trail = new Color(0.45f, 0.93f, 0.78f);
        /// <summary>0 plain, then stripes, halves, chevrons, dots, flames, grid.</summary>
        public int Pattern;
        /// <summary>0 classic popsicle, 1 square tail, 2 fish, 3 cruiser, 4 coffin.</summary>
        public int Shape;
        public BoardStyle Copy() => (BoardStyle)MemberwiseClone();
    }

    /// <summary>Upgrade = permanent stat or ability levels. The rest are looks, one equipped per category.</summary>
    public enum ShopCategory { Upgrade, Deck, Accent, Wheels, Trail, Pattern, Shape }

    public sealed class ShopItem
    {
        public string Id, Title, Description;
        public ShopCategory Category;
        /// <summary>Price of the next level, or of the item. 0 when there is nothing left to buy.</summary>
        public int Cost;
        public int Level, MaxLevel = 1;
        public bool Owned, Equipped;
        /// <summary>For colour items.</summary>
        public Color Swatch = Color.white;
        /// <summary>For Pattern and Shape items.</summary>
        public int Value;
    }

    public interface IShop
    {
        int BankedCoins { get; }
        IReadOnlyList<ShopItem> Items { get; }
        BoardStyle Style { get; }
        bool Buy(string id);
        bool Equip(string id);
        /// <summary>After any purchase, equip or banked coin change.</summary>
        event Action Changed;
    }
}
