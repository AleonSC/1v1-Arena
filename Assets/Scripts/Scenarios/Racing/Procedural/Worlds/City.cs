using Racing.Sim;

namespace Racing.Procedural
{
    /// <summary>NEON CITY: towers and streets at dusk. CityMesh.cs builds them.</summary>
    sealed class City : World
    {
        public City(Track track) : base(track) { }
        public override bool Streets => true;
        protected override void Fill() => Pieces.AddRange(CityMesh.Build(track));
    }
}
