using System.Collections.Generic;
using UnityEngine;
using static GravityDebt.World.LandForm;

namespace GravityDebt.World
{
    /// <summary>What one biome's surroundings are made of. Names are SceneParts or PropRecipes.</summary>
    internal sealed class Kit
    {
        public LandForm Form;
        /// <summary>Two shades of the land beside the track, and what shows where it is worn or wet.</summary>
        public Color Verge, Verge2, Second, Plaster, Thatch;
        public int VergePattern, SecondPattern;
        /// <summary>Share of the border taken by buildings, and how thickly trees stand elsewhere (1 is a wood).</summary>
        public float Built, Woods, Ponds;
        public string[] Edges, Rows, Trees, Under, Litter, Overs;
        /// <summary>Pools glow: lava, or water with a light in it.</summary>
        public float PoolGlow;
    }

    internal static class Kits
    {
        const int Grass = 4, Grain = 5, Dirt = 11, Snow = 12, Rock = 13, Plates = 14;
        static readonly Dictionary<string, Kit> All = new Dictionary<string, Kit>();
        static readonly Kit Plain = Make(Rolling, Grass, "7aa84a 94b454 a07c54", 0f, 0.6f, 0f, "postrail shrubs rockline", "", "oak", "bush boulder", "grass gravel", "boughs");
        public static IEnumerable<string> Ids => All.Keys;
        public static Kit Of(Biome biome) => biome.Id != null && All.TryGetValue(biome.Id, out var kit) ? kit : Plain;

        static Kit Make(LandForm form, int pattern, string colours, float built, float woods, float ponds, string edges, string rows, string trees, string under, string litter, string overs,
            string house = "f0e2c4 d2a95c", int second = Dirt, float glow = 0f)
        {
            string[] c = colours.Split(' '), h = house.Split(' ');
            string[] List(string s) => s.Length == 0 ? new string[0] : s.Split(' ');
            return new Kit
            {
                Form = form, VergePattern = pattern, SecondPattern = second, Verge = BiomeCatalog.Hex(c[0]), Verge2 = BiomeCatalog.Hex(c[1]), Second = BiomeCatalog.Hex(c[2]),
                Plaster = BiomeCatalog.Hex(h[0]), Thatch = BiomeCatalog.Hex(h[1]), Built = built, Woods = woods, Ponds = ponds, PoolGlow = glow,
                Edges = List(edges), Rows = List(rows), Trees = List(trees), Under = List(under), Litter = List(litter), Overs = List(overs)
            };
        }

        static void K(string id, LandForm form, int pattern, string colours, float built, float woods, float ponds, string edges, string rows, string trees, string under, string litter, string overs,
            string house = "f0e2c4 d2a95c", int second = Dirt, float glow = 0f) => All.Add(id, Make(form, pattern, colours, built, woods, ponds, edges, rows, trees, under, litter, overs, house, second, glow));

        static Kits()
        {
            // colours: verge, second verge, worn ground | built, woods, ponds | edges | rows | trees | under | litter | overs

            // snow
            K("thawless-shoulder", Steep, Snow, "f4f8fd e2edf9 b9cde6", 0.12f, 1f, 0f, "snowbank rockline snowbank postrail", "snowhouse", "snowfir snowfir bluff", "crag drift stump", "snowlump frosttuft gravel", "boughs beamgate", second: Snow);
            K("bluecreak-glacier", Cliffs, Snow, "e4f2fb c6e2f4 8fc4e2", 0f, 0.7f, 0.25f, "snowbank rockline", "", "icespire icespire bluff", "iceshards iceblock drift", "snowlump shardbits", "icespan icespan rockspan", second: Snow);
            K("pewter-mere", Sea, Snow, "eaf1f7 d5e2ec a8a08c", 0.4f, 0.7f, 0f, "snowbank reedbed roperail", "snowhouse stilted", "snowfir birch", "drift reeds stump", "snowlump frosttuft twigs", "footbridge bunting", second: Dirt);
            K("whiteout-saddle", Steep, Snow, "eef3f8 d8e3ee aebfd2", 0.06f, 0.75f, 0f, "snowbank snowbank rockline", "snowhouse", "snowfir bluff bluff", "crag drift signpost", "snowlump gravel", "rockspan bunting", second: Snow);
            K("ribbonlight-tundra", Rolling, Snow, "c4d6ee aabfe0 7f96c4", 0f, 0.55f, 0.3f, "snowbank rockline crystalbank", "", "snowfir snowfir bluff", "drift standingstones crystal", "snowlump frosttuft shardbits", "crystalspan icespan", second: Snow, glow: 0.35f);
            K("woodsmoke-heights", Steep, Snow, "f4f8fc e0eaf4 b8a48e", 0.62f, 0.8f, 0f, "postrail snowbank lowwall stakes", "snowhouse", "snowfir", "barrels log drift lantern crates", "snowlump twigs frosttuft", "beamgate bunting footbridge lanterns", second: Dirt);

            // sand and salt
            K("slowmelt-dunes", Dunes, Grain, "eccb84 e2b468 c98f52", 0.12f, 0.4f, 0.12f, "sandbags rockline driftwood", "mudhouse", "palm cactus bluff", "slabstack boulder dunelet ribs", "drygrass gravel bonebits", "ribspan rockspan bunting", "e8c48a d2a95c");
            K("rustwind-basin", Cliffs, Grain, "dc9458 cc7a44 a8532f", 0.12f, 0.45f, 0f, "rockline rockline stakes", "cavehouse", "bluff hoodoo cactus", "slabstack boulder tuft", "drygrass gravel stones", "rockspan rockspan footbridge", "e0a878 d2a95c");
            K("half-buried-court", Dunes, Grain, "e8cf92 dabb74 b8935c", 0.5f, 0.45f, 0.18f, "lowwall sandbags rockline", "ruinhouse templefront mudhouse mudtower", "palm palm bluff", "column brokenwall urns obelisk", "drygrass chips gravel", "stonearch stonearch beamgate", "ecd2a0 d2a95c");
            K("kitewind-beach", Sea, Grain, "f4dfa4 ead08a 8fae52", 0.42f, 0.6f, 0f, "driftwood roperail shrubs", "boathouse stilted shopfront", "palm palm scrubtree", "parasol boat bush", "shells drygrass gravel", "bunting bunting footbridge", "fff0d2 d8b468", second: Grass);
            K("blankpage-flats", Flat, Grain, "f2efe6 e2ddd0 a9c4c4", 0.2f, 0.3f, 0.35f, "saltridge rockline postrail", "stonecot workshop", "saltmound bluff scrubtree", "saltpan cart slabstack", "chips gravel drygrass", "bunting beamgate", second: Grain);

            // coast
            K("plankside-pier", Sea, Grain, "e6cd96 d8b878 7fa050", 0.72f, 0.45f, 0f, "roperail bollards planters", "boathouse shopfront stilted longhouse", "palm scrubtree", "boat barrels crates parasol", "shells twigs grass", "bunting lanterns footbridge bunting", "f6ead0 d8b468", second: Grass);
            K("fanreef-shallows", Sea, Grain, "f0ddb0 e8c896 e8a488", 0.12f, 0.7f, 0f, "coralbank driftwood coralbank", "stilted", "palm coralfan", "coraltubes scallop bush boulder", "shells shells grass", "coralspan coralspan rockspan", second: Grain);
            K("twice-daily-flats", Sea, Dirt, "b8a070 9c9458 7a6e5c", 0.35f, 0.45f, 0f, "roperail reedbed driftwood", "stilted boathouse", "scrubtree birch", "boat reeds log boulder", "shells drygrass gravel twigs", "footbridge bunting", second: Dirt);

            // woods and fields
            K("elbowroot-wood", Deep, Grass, "5f9a3c 78a848 8a6844", 0.04f, 1.25f, 0.12f, "rootknot shrubs rockline", "thatchcot", "boughtree boughtree oak", "fern bush log stump", "longgrass daisies leaves clover", "boughs rootspan boughs footbridge");
            K("copperfall-wood", Rolling, Grass, "9c9a44 b08c3c a0643a", 0.08f, 1.2f, 0.12f, "shrubs rockline postrail rootknot", "thatchcot stonecot", "oak oak birch", "bush stump log toadstool", "leaves leaves longgrass twigs", "boughs boughs footbridge");
            K("paleblush-orchard", Rolling, Grass, "7cb350 96bc5c b08c64", 0.35f, 0.95f, 0f, "picket hedgerow drystone", "thatchcot stonecot barn", "orchardtree orchardtree oak", "flowers bush skeps cart barrels", "petals petals daisies grass", "boughs bunting beamgate");
            K("overgreen-tangle", Deep, Grass, "4c8a38 66983c 6e5636", 0.1f, 1.35f, 0.3f, "rootknot shrubs mossbank", "ruinhouse", "vinetree boughtree palm", "fern bush brokenwall log", "longgrass clover leaves", "vines vines rootspan stonearch");
            K("wadewater-fen", Fen, Grass, "7a8c46 8f9450 5e5438", 0.25f, 0.95f, 0f, "reedbed roperail reedbed", "stilted", "weeper stiltroot scrubtree", "reeds pads log fern", "longgrass twigs clover", "footbridge rootspan lanterns");
            K("hollowcane-grove", Cliffs, Grass, "88b04c a0b858 a08a5c", 0.22f, 1.25f, 0.12f, "rockline stakes shrubs", "longhouse roundtower", "cane cane cane bluff", "fern boulder slabstack lantern", "leaves clover stones", "lanterns beamgate boughs", "f0ead0 9fae5c");
            K("loosegrass-meadow", Rolling, Grass, "6cb23e 8cc04a b08a58", 0.2f, 0.75f, 0.15f, "drystone postrail hedgerow", "thatchcot stonecot barn", "oak oak scrubtree", "boulder bush flowers standingstones haystack", "daisies longgrass grass clover", "bunting boughs beamgate");
            K("lowsun-savanna", Rolling, Grass, "c8aa50 b89a40 b07844", 0.15f, 0.6f, 0.15f, "stakes rockline bonefence", "mudhouse roundtower", "flattop flattop bluff", "boulder bush deadtree vertebrae", "drygrass drygrass stones", "ribspan bunting rockspan", "dcae74 d2a95c");

            // underground
            K("softcap-cavern", Cave, Dirt, "6c8a6c 5a7a70 6c5c50", 0.1f, 1.1f, 0.35f, "mossbank mossbank rockline", "cavehouse", "giantcap giantcap cavepillar", "toadstool shelfcap fern dripstone", "sprouts sprouts gravel", "rootspan rockspan lanterns", glow: 0.45f);
            K("prism-gullet", Cave, Dirt, "7c78ac 6a6698 4c4878", 0f, 1f, 0.3f, "crystalbank crystalbank rockline", "", "cavepillar cavepillar crystal", "crystal dripstone boulder", "shardbits gravel shardbits", "crystalspan rockspan", second: Rock, glow: 0.7f);
            K("stillwater-vault", Cave, Dirt, "5c8488 4c7078 3c5860", 0.25f, 0.9f, 0.7f, "lowwall bollards mossbank", "cavehouse templefront", "cavepillar cavepillar", "dripstone pads boat lantern", "gravel sprouts", "stonearch rockspan lanterns", second: Rock, glow: 0.5f);
            K("overdrawn-mine", Cave, Dirt, "9a7e5c 86684a 5c4a38", 0.35f, 0.75f, 0.15f, "pitprops pitprops rockline", "cavehouse workshop", "cavepillar mineprop scaffold", "minecart crates barrels boulder", "gravel stones twigs", "beamgate footbridge pipespan lanterns");
            K("threadbare-hollow", Cave, Dirt, "7c8270 6a7060 54504c", 0.08f, 0.95f, 0.1f, "rootknot bonefence rockline", "ruinhouse", "cavepillar deadtree webframe", "silkbridge dripstone deadtree boulder", "bonebits twigs gravel", "webspan webspan rootspan");
            K("longbone-bed", Cliffs, Grain, "c8a878 b8925c 8a6448", 0.12f, 0.45f, 0f, "bonefence rockline bonefence", "mudhouse", "bluff ribs deadtree", "vertebrae slabstack spiralshell boulder", "bonebits drygrass gravel", "ribspan ribspan rockspan", "e0c090 d2a95c");

            // fire and ash
            K("kettle-cone", Cliffs, Dirt, "6c5654 5c4644 3a3030", 0.08f, 0.8f, 0.6f, "basalt basalt rockline", "cavehouse", "bluff crag deadtree", "vent hotpool boulder", "cinders cinders stones", "rockspan rockspan pipespan", second: Rock, glow: 1.6f);
            K("greyfall-plain", Rolling, Dirt, "9a9288 847c74 5c5654", 0.25f, 0.7f, 0.1f, "rockline stakes basalt", "ruinhouse", "deadtree deadtree bluff", "boulder stump brokenwall vent", "cinders twigs gravel", "rootspan stonearch rockspan");
            K("yolk-springs", Rolling, Grain, "e0c050 c8a83c b0703c", 0.12f, 0.6f, 0.65f, "rockline shrubs saltridge", "stonecot", "terracepool scrubtree bluff", "hotpool vent boulder tuft", "drygrass gravel stones", "rockspan boughs footbridge");
            K("undersmithy", Cave, Rock, "6c5450 5a4440 382c30", 0.6f, 0.6f, 0.5f, "pipework basalt pipework", "workshop cavehouse", "stack furnace cavepillar", "anvil crates chainpost barrels", "bolts cinders bolts", "pipespan gantry pipespan footbridge", second: Plates, glow: 1.7f);

            // strange
            K("murmur-moor", Rolling, Grass, "7a8458 8c7c78 5c4a44", 0.15f, 0.65f, 0.3f, "drystone rockline mossbank", "ruinhouse stonecot", "deadtree scrubtree bluff", "standingstones boulder tuft lantern", "longgrass drygrass sprouts", "rootspan stonearch");
            K("snagbriar-waste", Cliffs, Dirt, "948250 a08c54 684c34", 0.1f, 0.95f, 0f, "rootknot stakes rockline", "ruinhouse", "briar deadtree bluff", "briar boulder stump tuft", "twigs drygrass stones", "rootspan rootspan rockspan");
            K("rodstrike-plateau", Steep, Grass, "5c8454 74906c 5a5048", 0.15f, 0.7f, 0.2f, "rockline pipework postrail", "stonecot workshop", "tallfir skyrod bluff", "crag boulder brokenwall", "longgrass stones grass", "gantry footbridge rockspan", glow: 0.2f);
            K("unmoored-acres", Sky, Grass, "6cb23e 8cc04a a88458", 0.1f, 0.8f, 0f, "shrubs rockline postrail", "thatchcot", "oak", "bush boulder flowers", "daisies longgrass grass", "bunting boughs");
            K("cumulus-shoals", Sky, Snow, "f4f4fa e2e0f0 b8b4d4", 0.05f, 0.7f, 0f, "puffbank puffbank planters", "templefront", "cloudbank", "column pennant", "puffs puffs", "bunting stonearch", second: Snow);
            K("moonrest-rows", Rolling, Grass, "54705c 6a7c70 4c4448", 0.3f, 0.9f, 0f, "ironrail drystone ironrail", "crypt ruinhouse roundtower", "deadtree tallfir", "gravestone gravestone urns lantern", "longgrass leaves twigs", "stonearch rootspan stonearch");
            K("stopped-works", Flat, Grass, "8c9850 a08a58 7a5c40", 0.6f, 0.55f, 0.15f, "pipework lowwall shrubs", "workshop tallhouse", "coghalf scrubtree clockface", "cogwheel crates pipes", "bolts grass gravel", "pipespan gantry footbridge", "e8d6b0 c8a050");
            K("drowned-cloister", Fen, Grass, "5c9484 6ca890 4a6864", 0.55f, 0.65f, 0f, "lowwall coralbank mossbank", "templefront ruinhouse", "coralfan ruinarch", "coraltubes column urns pads", "shells sprouts chips", "stonearch coralspan stonearch", "d0dcc4 a8b478", second: Dirt, glow: 0.2f);
            K("sherbet-saltworks", Sea, Grain, "f6dcc4 f0c4b0 a8dccc", 0.45f, 0.45f, 0f, "saltridge roperail saltridge", "workshop boathouse shopfront", "saltmound terracepool scrubtree", "saltpan cart barrels", "chips gravel shells", "bunting footbridge", "fff0e0 e0b070", second: Grain);
            K("skyfall-bowl", Cliffs, Dirt, "847c84 706874 4c5a48", 0f, 0.75f, 0.2f, "crystalbank rockline basalt", "", "bluff starstone crag", "crystal boulder deadtree", "shardbits cinders gravel", "crystalspan rockspan", glow: 0.8f);

            // cities
            K("cornice-quarter", Flat, 3, "9c8a94 a8949c 7c8450", 0.9f, 0.5f, 0f, "planters ironrail lowwall", "tallhouse shopfront jettyhouse roundtower", "scrubtree townblock", "streetlamp crates barrels", "leaves chips grass", "gatehouse laundry lanterns stonearch bunting", "f4d2b0 d2a95c", second: Grass);
            K("chimney-terraces", Flat, 3, "c09a7c b08a6c 6ca04a", 0.9f, 0.55f, 0f, "planters lowwall picket", "tallhouse jettyhouse longhouse shopfront", "scrubtree chimneys", "rooftopgarden washing crates barrels", "grass daisies chips", "laundry gatehouse laundry footbridge bunting", "f6e6c8 d2a95c", second: Grass);
            K("umbrella-market", Flat, 3, "687490 5c6484 3c4460", 0.92f, 0.3f, 0f, "planters bollards lowwall", "shopfront tallhouse shopfront jettyhouse", "umbrellas scrubtree", "stall crates barrels lantern streetlamp", "chips leaves", "lanterns bunting lanterns gatehouse", "c8b8ac a08c60", second: Dirt);
            K("counterweight-docks", Sea, 3, "9ca4a4 8c9494 74805c", 0.7f, 0.35f, 0f, "bollards bollards roperail", "workshop boathouse longhouse", "container dockcrane", "crates barrels chainpost pilings", "bolts chips grass", "gantry pipespan footbridge bunting", "e8dcc4 d2a95c");
            K("tomorrow-heights", Flat, Plates, "44507c 3c4670 2c3458", 0.92f, 0.5f, 0f, "neonrail neonrail planters", "stacked stacked shopfront", "glasstower podgarden", "podgarden signboard streetlamp", "bolts", "gantry gantry lanterns footbridge", "9aa4d0 d2a95c", second: Plates);
            K("glasshouse-mile", Flat, Grass, "74b85c 8cc46c d0d4c8", 0.75f, 0.7f, 0.2f, "planters neonrail hedgerow", "greenhouse stacked greenhouse", "oak podgarden glasstower", "podgarden rooftopgarden bush", "daisies clover grass", "gantry vines footbridge", "f4f4ec d2a95c", second: Plates);

            // old-world settlements
            K("stumpwall-hold", Rolling, Grass, "6ca83e 88b84a a07a4c", 0.62f, 0.8f, 0f, "stakes postrail stakes drystone", "thatchhouse roundhouse barn thatchcot", "oak tallfir", "barrels crates log haystack well", "grass daisies twigs", "gatehouse beamgate bunting");
            K("heronstilt", Fen, Grass, "88a048 9ca854 74603c", 0.72f, 0.75f, 0f, "reedbed roperail reedbed", "stilted stilted boathouse", "weeper stiltroot", "boat reeds barrels lantern pads", "longgrass twigs clover", "footbridge lanterns bunting footbridge");
            K("crookgable", Flat, Grass, "74a848 8cb450 a89068", 0.92f, 0.7f, 0f, "drystone picket planters lowwall", "jettyhouse shopfront longhouse tallhouse thatchhouse roundtower", "oak scrubtree", "barrels crates cart well signpost bush", "grass daisies leaves clover", "gatehouse bunting stonearch footbridge laundry");
            K("fourwinds-farm", Rolling, Grass, "98ac3c b4b44c a87c48", 0.4f, 0.55f, 0.1f, "crop postrail hedgerow crop picket", "barn thatchcot stonecot", "oak windmill", "haystack crops cart skeps barrels", "daisies longgrass grass", "bunting beamgate boughs");
            K("bellwater-commons", Rolling, Grass, "8fc25a 7fb04c b89a6c", 0.7f, 0.6f, 0.3f, "lowwall postrail shrubs planters", "stonecot shopfront longhouse", "birch scrubtree", "barrels crates cart bush", "grass twigs stones", "bunting stonearch footbridge lanterns", second: Dirt);
            K("old-town-heights", Steep, Grass, "7fae58 6f9c4c a08a6c", 0.85f, 0.35f, 0f, "lowwall planters bollards postrail", "stonecot longhouse shopfront", "birch scrubtree", "barrels crates cart bush", "stones grass twigs", "bunting stonearch lanterns footbridge", second: Dirt);
            K("chiselmark-quarry", Cliffs, Dirt, "c8b48c b49c74 8c9c50", 0.35f, 0.4f, 0f, "rockline lowwall postrail", "stonecot workshop", "bluff quarryhoist scaffold", "cutstone slabstack cart barrels crates", "chips stones chips drygrass", "footbridge rockspan beamgate gantry", second: Grass);
        }
    }
}
