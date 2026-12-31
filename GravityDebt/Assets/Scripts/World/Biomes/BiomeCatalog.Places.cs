using static GravityDebt.Core.RideKind;
using static GravityDebt.World.CourseStyle;
using W = GravityDebt.World.Weather;

namespace GravityDebt.World
{
    public static partial class BiomeCatalog
    {
        static void AddAll()
        {
            // theme: sky, horizon, sun, ground, edge, ramp, accent, masonry, water | look: stone, wood, leaf, bloom, roof, glow

            // ---- snow ----
            Add("thawless-shoulder", "Thawless Shoulder", Snow, Slopes, W.Snow, 1, 8, 0f,
                "3f86d6 6fb0e8 fff3d6 e6eef6 9fb4cc 7f9ec4 e8643c 6b7688 4aa3cf", 44, -35, 0.0020f,
                "7d8798 6a4c38 3f7a5c d8473a 9a4a3a ffd98a", "peaks", 120, "snowpine", "drift", "crag", "pebbles", "stump", "log");
            Add("bluecreak-glacier", "Bluecreak Glacier", Snow, Canyon, W.None, 2, 8, 0f,
                "2f7fcf 7cc0e6 fffbe8 cfe6f2 8fc1dc 4f93c4 f08a2c 4c7da6 2fb4d6", 40, 30, 0.0024f,
                "6fa3c4 5c4a42 5a8f8a f2c14e b5533c bff4ff", "shards+peaks", 85, "iceshards", "iceblock", "drift", "rockarch", "pebbles");
            Add("pewter-mere", "Pewter Mere", Snow, Shore, W.None, 1, 7, 0f,
                "5b93c9 88b6dc ffeccb c9d8e2 a3a9b0 7d8fa8 d9503f 66707c 5f9db8", 32, 55, 0.0028f,
                "868e98 74553c 5d7f58 e0b04a 8f4a3c ffd07a", "treeline+fells", 48, "reeds", "drift", "birch", "boat", "iceblock", "pilings", "fence");
            Add("whiteout-saddle", "Whiteout Saddle", Snow, Slopes, W.Snow, 4, 8, 0.3f,
                "7f95ae 93a9c0 fff0dc dde4ec 8d9cb0 6d83a3 f0702a 566275 5a8aa8", 48, 10, 0.0075f,
                "707c8d 584638 48685e e8a23a 7a4438 ffc46a", "peaks+shards", 90, "drift", "crag", "signpost", "snowpine", "pennant", "lantern");
            Add("ribbonlight-tundra", "Ribbonlight Tundra", Snow, Dunes, W.Motes, 5, 8, 1.2f,
                "14264f 2d6f7f bfe8ff a9bfdc 7d8fc0 5a68a8 ff9a4a 3a4470 2a8f9c", 34, -60, 0.0042f,
                "5a6488 4d4152 3f7f78 b77be0 7d4a6a 7dffc4", "fells+treeline", 45, "drift", "standingstones", "pebbles", "snowpine", "crystal", "tuft");
            Add("woodsmoke-heights", "Woodsmoke Heights", Snow, Slopes, W.Snow, 2, 8, 0.5f,
                "4a90d8 7fb8e6 ffe7bd eaf0f4 b08a68 8fa3c0 c8402f 7a6a62 4f9cc0", 36, -20, 0.0022f,
                "8a857f 7a5236 4a7d4e e6b144 a14a34 ffcf70", "peaks+gables", 95, "chalet", "snowpine", "fence", "lantern", "barrels", "log", "drift");

            // ---- sand and salt ----
            Add("slowmelt-dunes", "Slowmelt Dunes", Sand, Dunes, W.Sand, 1, 8, 0f,
                "3f94dc 86c6ea fff0c4 e8c987 c4925c c98a4c 2f8f9a a87848 3aa9b8", 52, -25, 0.0022f,
                "c09a6c 7d5a3a 7f9a52 e2553f b8603c ffd878", "dunes", 70, "dunelet", "cactus", "ribs", "tuft", "pebbles", "slabstack");
            Add("rustwind-basin", "Rustwind Basin", Sand, Canyon, W.Sand, 1, 8, 0f,
                "3a8fd6 8ccbea ffe9bf d98a58 f0c090 a8492f 2c9c94 8c4632 3f9fb0", 46, 40, 0.0020f,
                "b0583a 6e4a34 7d9048 f2c14a 8f3f2c ffcf6a", "mesas", 80, "hoodoo", "rockarch", "cactus", "slabstack", "pebbles", "tuft");
            Add("half-buried-court", "Half-Buried Court", Sand, Ruins, W.Sand, 2, 8, 0f,
                "4a9ad8 9ad0e4 fff2cc e3cf9c b8a078 9a7c5e c2453a 8d7a60 3f9c9a", 50, -50, 0.0024f,
                "cdb88c 7a5c40 86944e d9a441 a5563c ffe08a", "steps+spires", 55, "column", "brokenwall", "obelisk", "urns", "ruinarch", "dunelet", "tuft");
            Add("kitewind-beach", "Kitewind Beach", Sand, Shore, W.None, 1, 6, 0f,
                "2f9be6 86d2f2 fff6d8 f0dcaa d6a878 58a8a0 ef5a48 9c8464 28b8cc", 56, 25, 0.0018f,
                "a89a84 80603e 5aa04a f2b83c e07a4a ffe39a", "canopy+isles", 40, "palm", "parasol", "beachhut", "scallop", "tuft", "boat", "pebbles");
            Add("blankpage-flats", "Blankpage Flats", Street, Dunes, W.None, 1, 7, 0f,
                "2e86d8 74bdea fffbe6 ece9e0 b9c6c8 8aa6b4 d8503a 8f979c 58c0cc", 60, 0, 0.0016f,
                "b8bdbc 77583e 8a9a5a e8a04c a85a44 fff0b0", "mesas+dunes", 38, "saltmound", "saltpan", "cart", "pebbles", "slabstack");

            // ---- coast ----
            Add("plankside-pier", "Plankside Pier", Street, Shore, W.None, 1, 6, 0.4f,
                "3a9ce4 8fd2f0 fff0cc b98a5c e8dcc0 7a5a44 e6483c 66584e 2ea6c4", 48, -30, 0.0020f,
                "a0988c 805a3a 5fa04c f4c04a 3f7fa8 ffe08a", "masts+gables", 42, "beachhut", "pilings", "ferriswheel", "boat", "parasol", "barrels", "pennant", "crates");
            Add("fanreef-shallows", "Fanreef Shallows", Street, Shore, W.Bubbles, 2, 8, 0.4f,
                "28a0dc 7edcea fff4d4 d8d0b0 f0a890 3f8fa4 e84c72 5f8a8c 22c4c8", 54, 45, 0.0024f,
                "8fa49c 7a6048 3fa07c f27a5a d86a5a a8fff0", "isles+arches", 45, "coralfan", "coraltubes", "scallop", "palm", "rockarch", "pebbles");
            Add("twice-daily-flats", "Twice-Daily Flats", Street, Shore, W.None, 1, 7, 0f,
                "5aa4d4 a4cfe0 ffe9c8 a8987c d8ccb0 6f7f84 e2703a 6c6458 4f9fae", 38, 70, 0.0028f,
                "8c8880 6c523c 7f9858 d8a850 8a5040 ffe0a0", "masts+isles", 36, "reeds", "boat", "pilings", "pebbles", "spiralshell", "log", "scallop");

            // ---- woods and fields ----
            Add("elbowroot-wood", "Elbowroot Wood", Street, Canopy, W.None, 1, 7, 0f,
                "3f98e0 94d0ec fff2c8 7da650 b8a070 8c6a48 e2542e 6a6450 3f9cb4", 50, -40, 0.0022f,
                "8d8c84 6e4e34 4f9238 f0d050 a85038 ffe08a", "canopy+treeline", 48, "broadleaf", "bush", "fern", "tuft", "log", "stump", "boulder", "flowers");
            Add("copperfall-wood", "Copperfall Wood", Street, Slopes, W.Petals, 1, 7, 0f,
                "4a9ad8 a2d0e6 ffe4b0 a89a4c d8b880 7a5444 b82e28 70584a 4694a8", 34, 35, 0.0026f,
                "8f867c 60442f d8842c e8b838 8a3c2c ffd070", "canopy+fells", 55, "broadleaf", "birch", "stump", "bush", "toadstool", "log", "tuft");
            Add("paleblush-orchard", "Paleblush Orchard", Street, Canopy, W.Petals, 1, 6, 0f,
                "58a8e6 aedcf0 fff0dc 94b85c e0ccb0 a07888 d83c5c 8a7a70 5ab0c0", 48, -15, 0.0020f,
                "a09a92 7a563e 6aa84c f4a8bc c06a58 fff0c0", "fells+canopy", 40, "orchardtree", "fence", "skeps", "flowers", "tuft", "cart", "hedge", "well");
            Add("overgreen-tangle", "Overgreen Tangle", Street, Canopy, W.Rain, 2, 8, 0f,
                "3a9cc8 8ed0c8 fff0b8 5c8c42 a8a068 4a5c4c f0a02c 4c5a44 2f9c90", 58, 20, 0.0040f,
                "78806c 5e452e 2f7f38 e8482f 8a6238 e8ff8a", "canopy+steps", 62, "vinetree", "fern", "palm", "bush", "brokenwall", "log", "flowers");
            Add("wadewater-fen", "Wadewater Fen", Street, Shore, W.Rain, 2, 8, 0.4f,
                "6a98a4 a4beae f6ecc0 7c8450 b0a478 54604c d8662c 565844 4a7c6c", 40, -65, 0.0060f,
                "7c7c6c 584636 5c7c40 c8b84c 74583c d8ff8c", "treeline+canopy", 34, "weeper", "pads", "stiltroot", "reeds", "log", "tuft", "lantern");
            Add("hollowcane-grove", "Hollowcane Grove", Street, Canyon, W.None, 1, 8, 0f,
                "4aa4dc a8dcdc fff6cc a0b070 dcd4b0 5f8474 d4483a 707868 48a8a8", 52, 60, 0.0030f,
                "949a90 7c6040 6fb03c b8cc58 4c6c70 fff0a0", "pillars+fells", 70, "cane", "boulder", "fern", "slabstack", "lantern", "pebbles", "tuft");
            Add("loosegrass-meadow", "Loosegrass Meadow", Street, Slopes, W.None, 1, 5, 0f,
                "2f92e8 8accf4 fff6d0 86c04c e0d0a0 a87c50 e8443a 7c7060 3aa4d0", 54, -10, 0.0016f,
                "9c9a92 7a5638 5aa83a f6d84a b85a3c ffe890", "fells", 42, "tuft", "flowers", "broadleaf", "boulder", "fence", "standingstones", "bush");
            Add("lowsun-savanna", "Lowsun Savanna", Street, Dunes, W.None, 1, 7, 0f,
                "4a9cd8 b8d8d8 ffdc98 cfae58 ecd8a8 a0683c c03c30 80643f 4aa0a0", 28, -70, 0.0022f,
                "a88c6c 6c4c30 7c9838 e8a838 8c4c34 ffd880", "canopy+mesas", 36, "flattop", "tuft", "boulder", "bush", "vertebrae", "pebbles", "deadtree");

            // ---- underground ----
            Add("softcap-cavern", "Softcap Cavern", Street, Cavern, W.Spores, 3, 8, 1.3f,
                "1c2c38 2c5058 ffd0a0 5c7468 a89878 3f5060 ff7844 34444c 2c8c88", 62, 20, 0.0070f,
                "5c6c6c 6c5c50 4c8c6c e86c4c 8c4c44 ffc85c", "caps+pillars", 60, "toadstool", "shelfcap", "dripstone", "fern", "hangrock", "pebbles");
            Add("prism-gullet", "Prism Gullet", Street, Cavern, W.Motes, 3, 8, 1.5f,
                "1e2446 3c4c84 d8dcff 7c7ca4 a8a0cc 444470 ffb03c 34345c 3c88c0", 58, -30, 0.0065f,
                "5c5c84 5c4c54 4c8c8c 8c6ce0 6c4c7c 7ce8ff", "shards+pillars", 70, "crystal", "dripstone", "boulder", "hangrock", "pebbles");
            Add("stillwater-vault", "Stillwater Vault", Street, Shore, W.Motes, 4, 8, 1.1f,
                "14303c 24606c b8f0e8 648890 8ca8a0 284058 f08848 38504c 1c98a0", 66, 45, 0.0068f,
                "587078 5c4c40 4c9478 e0d078 6c5044 8cffe0", "pillars+arches", 58, "dripstone", "pads", "boat", "hangrock", "jelly", "pilings", "lantern");
            Add("overdrawn-mine", "Overdrawn Mine", Street, Cavern, W.None, 3, 8, 1.0f,
                "2c2830 54483c ffcc88 907a62 b8946c 544440 e8b838 443c3c 3c7c84", 60, -55, 0.0062f,
                "746c64 7c5834 6c7c4c c8743c 7c4030 ffc454", "pillars+chimneys", 55, "mineprop", "minecart", "crates", "lantern", "pebbles", "barrels", "scaffold");
            Add("threadbare-hollow", "Threadbare Hollow", Street, Cavern, W.Motes, 4, 8, 0.8f,
                "30343c 5c6460 f0ecd0 74786c b4b0a0 4c545c c83c48 40444c 4c8488", 56, 65, 0.0078f,
                "6c6c68 544840 6c7c58 d8c8a0 5c4448 d8f07c", "arches+pillars", 52, "webframe", "silkbridge", "deadtree", "cocoon", "dripstone", "pebbles");
            Add("longbone-bed", "Longbone Bed", Street, Canyon, W.None, 2, 8, 0f,
                "4c9cd4 a8d0d8 fff0d0 b89c78 e8dcc0 845c4c cc4c34 6c6050 4c9ca4", 44, 15, 0.0026f,
                "a08870 6c503c 84904c e0b05c 94503c ffe49c", "ribcage+mesas", 58, "ribs", "vertebrae", "spiralshell", "slabstack", "pebbles", "scaffold", "tuft");

            // ---- fire and ash ----
            Add("kettle-cone", "Kettle Cone", Street, Canyon, W.Embers, 4, 8, 1.6f,
                "5c4450 a8645c ffc090 7c6864 a88878 4c3430 ffa02c 38343c d85c2c", 36, -40, 0.0048f,
                "5c5050 483830 6c7044 e05c34 6c3830 ff7c30", "cone+shards", 95, "vent", "crag", "hotpool", "deadtree", "pebbles", "boulder");
            Add("greyfall-plain", "Greyfall Plain", Street, Dunes, W.Ash, 3, 8, 0.6f,
                "8c94a0 b0b0b0 ffe4c4 94908c c4bcb0 605c60 e4602c 58545c 5c8490", 32, 50, 0.0065f,
                "787478 4c4444 7c805c c8a060 6c4c48 ff9c54", "cone+dunes", 65, "deadtree", "boulder", "stump", "pebbles", "brokenwall", "vent");
            Add("yolk-springs", "Yolk Springs", Street, Slopes, W.Spores, 2, 8, 0.4f,
                "4c9cc8 b0d0b8 fff4b0 d4c05c f0e8c0 9c7444 d04830 8c7848 40b0a4", 46, -5, 0.0036f,
                "c4b070 70543c 8c9c40 f0a030 a4583c fff07c", "cone+fells", 46, "terracepool", "hotpool", "vent", "pebbles", "tuft", "boulder");
            Add("undersmithy", "The Undersmithy", Street, Cavern, W.Embers, 6, 8, 1.7f,
                "2c1c20 6c302c ffb478 7c6660 a07860 402c38 ffb42c 302428 e8541c", 54, 30, 0.0062f,
                "544850 4c3830 5c6040 b8542c 5c3034 ff8c2c", "chimneys+pillars", 68, "furnace", "stack", "anvil", "chainpost", "pipes", "hotpool", "crates");

            // ---- strange ----
            Add("murmur-moor", "Murmur Moor", Street, Slopes, W.Motes, 3, 8, 0.8f,
                "5c6880 8c98a0 e4e8f0 747c60 a8a094 5c4c60 d87c34 484c50 4c7480", 28, -55, 0.0072f,
                "74787c 50443c 6c7454 9c7cb0 54485c c0ffb8", "fells+gables", 40, "deadtree", "standingstones", "tuft", "lantern", "brokenwall", "fence", "pebbles");
            Add("snagbriar-waste", "Snagbriar Waste", Street, Canyon, W.None, 4, 8, 0.4f,
                "8c8c7c b8ac84 ffe8b0 8c8058 bca888 5c4c3c c4402c 5c5444 6c8c74", 34, 70, 0.0050f,
                "80786c 6c4830 70783c d89c3c 70442f ffc060", "shards+canopy", 50, "briar", "deadtree", "boulder", "tuft", "stump", "ironfence");
            Add("rodstrike-plateau", "Rodstrike Plateau", Street, Slopes, W.Rain, 4, 8, 1.1f,
                "3c5068 74889c e4ecff 6c8470 a8a898 544c70 f4c42c 4c5460 3c7c9c", 42, -25, 0.0052f,
                "6c7480 54483c 5c7c54 d8d070 58505c d0f0ff", "mesas+masts", 62, "skyrod", "pine", "crag", "boulder", "tuft", "pebbles", "brokenwall");
            Add("unmoored-acres", "Unmoored Acres", Street, Islands, W.None, 3, 8, 0f,
                "2c8ce8 80c8f8 fff8dc 78b858 d8c8a0 8c7058 f0583c 84705c 38b0dc", 56, -35, 0.0014f,
                "989088 74543a 4ca048 f0c44c b45840 ffeca0", "isles", 55, "broadleaf", "tuft", "driftrock", "ruinarch", "flowers", "boulder", "bush");
            Add("cumulus-shoals", "Cumulus Shoals", Street, Islands, W.Motes, 4, 8, 0.4f,
                "3c90e4 78bcf0 fff0dc e4e4ec c4b0c8 98a8d0 f07048 9890a8 60c0e4", 48, 40, 0.0022f,
                "b4b0c0 8c6c58 7cb890 f4b87c c87c6c fff0b0", "clouds+isles", 58, "cloudpuff", "coralfan", "pennant", "column", "tuft", "driftrock");
            Add("moonrest-rows", "Moonrest Rows", Street, Ruins, W.Motes, 4, 8, 1.0f,
                "1c2844 445c80 c8d8ff 5c6c68 9098a8 444c6c e89040 383c50 3c6c8c", 38, 25, 0.0055f,
                "707888 48403c 4c6450 a8a0c8 4c4860 a8e0ff", "spires+treeline", 48, "gravestone", "ironfence", "crypt", "deadtree", "lantern", "tuft", "urns");
            Add("stopped-works", "The Stopped Works", Street, Ruins, W.None, 3, 8, 0.5f,
                "589cc8 b4c8c0 ffe8b8 98886c d4b478 6c5c54 2c948c 645848 4c94a0", 40, -60, 0.0032f,
                "94866c 6c4c34 74844c c88c3c 7c4c34 ffd468", "cogs+chimneys", 56, "cogwheel", "coghalf", "clockface", "pipes", "column", "crates", "tuft");
            Add("drowned-cloister", "Drowned Cloister", Street, Ruins, W.Bubbles, 3, 8, 0.8f,
                "2c7c94 5cb0ac e8ffe8 6c9080 b0bca0 345c6c f08c50 4c5c58 1ca0a8", 60, 10, 0.0056f,
                "88a094 5c5040 3c8c6c e0787c 5c6c70 98ffd8", "steps+arches", 50, "ruinarch", "column", "coraltubes", "urns", "steppedshrine", "pads", "jelly");
            Add("sherbet-saltworks", "Sherbet Saltworks", Street, Shore, W.None, 2, 8, 0f,
                "58b0e8 b0e4ec fff4e4 f0d0b8 b8e0cc e09c8c 3c78c0 a89098 80d8c8", 50, 55, 0.0020f,
                "d8c8c0 8c6c58 88c08c f4b0a0 60a8a0 fff0c0", "steps+masts", 34, "saltmound", "terracepool", "saltpan", "cart", "barrels", "pennant");
            Add("skyfall-bowl", "Skyfall Bowl", Street, Canyon, W.Motes, 4, 8, 1.2f,
                "384c74 807c98 ffe0c0 7c7078 b0a0a0 504860 8cd83c 484450 4c84a0", 30, -45, 0.0040f,
                "706870 504440 647054 c878a0 604858 b0ff6c", "arches+shards", 64, "starstone", "crag", "crystal", "boulder", "pebbles", "deadtree");

            // ---- cities ----
            Add("cornice-quarter", "Cornice Quarter", Street, City, W.None, 1, 8, 0.7f,
                "8c6a8e f2b38a ffd3a1 8d8290 d9b8a0 a5648a f2603c 6f6379 4f7f94", 38, -35, 0.0040f,
                "a08c94 74503e 7c8c54 e0a050 8c4c50 ffd884", "litblocks+towers", 75, "townblock", "chimneys", "watertank", "streetlamp", "washing", "crates");
            Add("chimney-terraces", "Chimney Terraces", Street, City, W.None, 1, 6, 0f,
                "3c94dc 94d0f0 fff0cc c08468 ecdcc0 786474 2c8c84 7c5c50 48a0bc", 52, 20, 0.0020f,
                "b09c88 7a5638 5c9c48 f0c448 b04c34 ffe08c", "gables+chimneys", 55, "chimneys", "rooftopgarden", "washing", "watertank", "townblock", "skeps", "skiff");
            Add("umbrella-market", "Umbrella Market", Street, City, W.Rain, 3, 8, 1.6f,
                "1c2440 384c70 ffc8a0 667088 9c8c9c 383054 f84c5c 30344c 2c7ca0", 46, 50, 0.0058f,
                "606880 5c4038 4c7c5c f09c3c 3c7c88 ffb850", "litblocks+gables", 62, "stall", "umbrellas", "lanternstring", "signboard", "crates", "townblock", "streetlamp");
            Add("counterweight-docks", "Counterweight Docks", Street, City, W.None, 2, 8, 0.3f,
                "4c9cd4 a4ccd8 ffecc8 8c989c d8c49c 546478 f07c28 5c646c 348ca4", 42, -15, 0.0028f,
                "90908c 705440 6c8c54 d8b440 3c6c94 ffe490", "masts+towers", 58, "container", "dockcrane", "pilings", "crates", "barrels", "chainpost");
            Add("tomorrow-heights", "Tomorrow Heights", Street, Megacity, W.Rain, 4, 8, 2.0f,
                "101c3c 284478 b8d0ff 58628c 8494c0 2c2c5c ff4c90 242c4c 2894c4", 50, -30, 0.0045f,
                "586490 4c4458 3c9c88 7c5cff 38407c 40f0ff", "litblocks", 130, "glasstower", "holosign", "traffic", "podgarden", "mast", "signboard");
            Add("glasshouse-mile", "Glasshouse Mile", Street, Megacity, W.None, 3, 8, 0.6f,
                "2c98e8 90d8f4 fffae4 c0c8c8 f0ece0 6c9cac f0643c 8898a0 58c4d8", 54, 35, 0.0018f,
                "a8b0b4 806850 58ac5c f0c850 4c8c94 c0fff0", "towers+isles", 110, "podgarden", "glasstower", "traffic", "rooftopgarden", "mast", "holosign");

            // ---- old-world settlements ----
            Add("stumpwall-hold", "Stumpwall Hold", Street, Slopes, W.None, 1, 8, 0.3f,
                "3c94e0 90ccec fff0c8 80a050 c0a87c 7c6048 c83428 746858 409cb8", 46, -50, 0.0020f,
                "94908a 6c4a30 4c8a3a e8b83c 9c7a40 ffcc6c", "fells+spires", 58, "palisade", "roundhouse", "lookout", "pennant", "barrels", "tuft", "log", "well");
            Add("heronstilt", "Heronstilt", Street, Shore, W.None, 1, 8, 0.5f,
                "5ca4d0 b4d4cc ffecc0 8c9c5c c8ac7c 64705c d85430 645c4c 4c9088", 36, 30, 0.0036f,
                "8c8c7c 74523a 6c9444 e0c04c b89850 ffd47c", "treeline+gables", 32, "stilthut", "reeds", "boat", "pilings", "pads", "stiltroot", "lantern", "barrels");
            Add("crookgable", "Crookgable", Street, City, W.None, 1, 7, 0.5f,
                "3a92de 8ccaf0 fff0cc b0a490 dcc8a0 845c54 d83c34 7c7470 44a0c0", 48, -20, 0.0018f,
                "a09a90 6c4a32 5a9a40 f0b840 a84c34 ffd878", "gables+spires", 60, "crookhouse", "stall", "cottage", "barrels", "well", "cart", "signpost", "crates", "lantern");
            Add("fourwinds-farm", "Fourwinds Farm", Street, Dunes, W.None, 1, 6, 0f,
                "3498e8 98d4f0 fff4c8 b8b04c e4d4a4 94643c d03c30 7c6848 40a4c8", 50, 45, 0.0018f,
                "a09888 74502f 6aa43c f0cc50 b0603c ffe48c", "mills+fells", 48, "windmill", "crops", "haystack", "fence", "cottage", "cart", "tuft", "skeps");
            Add("chiselmark-quarry", "Chiselmark Quarry", Street, Canyon, W.None, 1, 8, 0f,
                "4898dc a0cce4 fff2d4 b4a684 ece4d0 7c7c84 dc6c1c 8c8070 48a4b4", 44, 65, 0.0022f,
                "c0b49c 74543a 7c9c50 d8a848 945440 ffe49c", "mesas+steps", 66, "cutstone", "quarryhoist", "scaffold", "slabstack", "cart", "barrels", "pebbles", "tuft");
            Add("bellwater-commons", "Bellwater Commons", Street, City, W.None, 1, 1, 0.12f,
                "579bd8 a9d8ed fff0ca 86a85c c6b58b 747c82 b94e39 817c70 3f9db0", 54, -28, 0.0018f,
                "aaa49a 76553a 639448 e2b64d 875148 ffe49c", "gables+spires", 62,
                "palisade", "roundhouse", "cottage", "crookhouse", "stall", "well", "windmill", "lookout", "boat", "pilings", "cart", "barrels", "crates", "haystack", "fence", "crops", "signpost", "lantern", "pennant", "tuft", "broadleaf");
            Add("old-town-heights", "Old Town Heights", Street, City, W.None, 2, 2, 0.2f,
                "578fbc b7d3e2 ffe4b5 9a9b85 c6b596 766b62 c45a3c 77736b 4d9ba2", 48, -24, 0.0024f,
                "a49c90 70503a 60824b e0ad48 964d3d ffe09a", "gables+spires", 68,
                "crookhouse", "cottage", "stall", "well", "cart", "washing", "chimneys", "streetlamp", "palisade");
        }
    }
}
