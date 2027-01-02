namespace Split.Sim
{
    /// <summary>
    /// One room of the dungeon. Only its left half is drawn here, one letter a metre; the right half is its mirror image, so nobody gets
    /// the better door.
    ///   Ground: . floor   # wall   (space) a hole   ~ rubble, half speed   ^ a ledge   / steps up to it   P pillar   S statue   F brazier
    ///   Things: 1 2 3 where a party stands   c coins   v goblet   g gem   h heap of gold   C chest   M chest, or is it   b barrel
    ///           G goblin   K skeleton   A archer
    ///   Mid: what stands right in the middle, and in which row. Also X large chest, Q cube, D dragon, R crown.
    /// </summary>
    public sealed class Room
    {
        public string Name, Say;
        public int Rounds, Chest, Big;
        /// <summary>Stone in the light, stone in the dark, the edges of it, and the light: as 0xRRGGBB.</summary>
        public int Stone, Dark, Edge, Light;
        public string[] Ground, Things;
        public (char What, double Row)[] Mid;

        public static readonly Room[] All =
        {
            new Room
            {
                Name = "The Cellar", Say = "Someone else’s cellar. Someone else’s goblins.", Rounds = 3, Chest = 30, Big = 0,
                Stone = 0xa08468, Dark = 0x2f211c, Edge = 0xd9bf9c, Light = 0xffb765,
                Ground = new[]
                {
                    "...........",
                    "....^^^....",
                    "..../^^....",
                    "....^^^....",
                    "...........",
                    ".......P...",
                    "F..........",
                    "F..........",
                    ".......P...",
                    "...........",
                    "....~~.....",
                    "...~~~~....",
                    "....~~.....",
                    "...........",
                },
                Things = new[]
                {
                    "..c........",
                    ".....c.....",
                    "......C....",
                    "...........",
                    ".1......b..",
                    "...........",
                    "..2.....G..",
                    ".....c.....",
                    "...........",
                    ".1......b..",
                    "...........",
                    "......v....",
                    "...........",
                    "..c......c.",
                },
                Mid = new[] { ('C', 7.0), ('G', 2.0), ('v', 5.0) },
            },
            new Room
            {
                Name = "The Gap", Say = "Mind it.", Rounds = 3, Chest = 45, Big = 80,
                Stone = 0x7d8894, Dark = 0x1c2430, Edge = 0xc3d0da, Light = 0x9fc4ff,
                Ground = new[]
                {
                    ".......    ",
                    "...........",
                    ".......    ",
                    ".^^^...    ",
                    ".^^/...    ",
                    "F......  ..",
                    "...........",
                    "...........",
                    "F......  ..",
                    ".......    ",
                    ".~~....    ",
                    ".~~~...    ",
                    "...........",
                    ".......    ",
                },
                Things = new[]
                {
                    "...c.......",
                    "...........",
                    "...........",
                    ".g.........",
                    "...........",
                    "..1........",
                    ".......K...",
                    ".2.........",
                    "...........",
                    "..3........",
                    "...........",
                    ".v...b.....",
                    "...........",
                    "....c......",
                },
                Mid = new[] { ('X', 7.0), ('A', 1.5), ('A', 12.5), ('c', 5.4) },
            },
            new Room
            {
                Name = "Six Chests", Say = "One pair of them bites. What’s on the left is on the right.", Rounds = 3, Chest = 50, Big = 90,
                Stone = 0x86907a, Dark = 0x1f2a22, Edge = 0xc6d2b2, Light = 0xb7ffcf,
                Ground = new[]
                {
                    "...........",
                    "...........",
                    "...P...S...",
                    "...........",
                    "....~~.....",
                    "...~~......",
                    "F..........",
                    "F..........",
                    "...~~......",
                    "....~~.....",
                    "...........",
                    "...P...S...",
                    "...........",
                    "...........",
                },
                Things = new[]
                {
                    ".....M.....",
                    "...........",
                    "..........c",
                    "...........",
                    ".1.........",
                    "...........",
                    "..2.....M..",
                    "...........",
                    "...........",
                    ".3.........",
                    "...........",
                    "..........g",
                    "...........",
                    ".....M.....",
                },
                Mid = new[] { ('Q', 7.0) },
            },
            new Room
            {
                Name = "The Bed", Say = "It’s asleep. Every time somebody takes something, it’s a little less asleep.", Rounds = 4, Chest = 60, Big = 0,
                Stone = 0x96705c, Dark = 0x2a1210, Edge = 0xdba98a, Light = 0xff9a55,
                Ground = new[]
                {
                    "...........",
                    "...........",
                    "..^^.......",
                    "..^^/......",
                    "...........",
                    "......P....",
                    "F..........",
                    "F..........",
                    "......P....",
                    "...........",
                    "..~~.......",
                    "..~~~......",
                    "...........",
                    "...........",
                },
                Things = new[]
                {
                    ".......c...",
                    "........h..",
                    "...........",
                    "..C........",
                    "...........",
                    ".1......h..",
                    "..2........",
                    "....v......",
                    "...........",
                    ".3......h..",
                    "...........",
                    "..g........",
                    ".......h...",
                    "...........",
                },
                Mid = new[] { ('D', 6.6), ('R', 10.4), ('g', 1.5) },
            },
        };
    }
}
