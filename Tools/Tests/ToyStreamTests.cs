using NUnit.Framework;
using Toys;
using Toys.Sim;
using UnityEngine;
using RangeAttribute = NUnit.Framework.RangeAttribute;

/// <summary>Floor War over the line: what the joiner draws from is what happened at the host's, wherever they fight.</summary>
public class ToyStreamTests
{
    static float Far(Vector2 a, Vector2 b) => (a - b).magnitude;
    static float Round(float a, float b) => Mathf.Abs(Mathf.Repeat(a - b + Rails.Length * 0.5f, Rails.Length) - Rails.Length * 0.5f);

    [Test]
    public void AWholeBattleComesAcross([Range(0, Map.Count - 1)] int place)
    {
        ToyState sent = new ToyState(), got = new ToyState();
        float[] data = null;
        int broken = 0, wet = 0, dogs = 0;
        for (int seed = 1; seed <= 40 && broken == 0; seed++) Follow(seed, place, sent, got, ref data, ref broken, ref wet, ref dogs);
        Assert.Greater(broken, 0, "nothing broke"); // otherwise this hasn't tried much
        Assert.Greater(dogs, 0, "the dog slept on");
        if (Map.Of(place).Sprinkler) Assert.Greater(wet, 0, "it stayed dry");
    }

    /// <summary>One battle, and how often there was something special to send.</summary>
    static void Follow(int seed, int place, ToyState sent, ToyState got, ref float[] data, ref int broken, ref int wet, ref int dogs)
    {
        var war = new War(seed, Map.Of(place));
        General red = new General(war, 0, 0.7f, 5), blue = new General(war, 1, 0.7f, 6);
        for (int n = 0; n < 60 * 150 && war.Winner < 0; n++)
        {
            red.Think(1f / 60f); blue.Think(1f / 60f);
            war.Step();
            if (n % 7 != 0) continue;
            sent.Take(war, 1f);
            data = sent.Write(data);
            Assert.IsTrue(got.Read(data));
            Assert.AreSame(war.Map, got.Map);
            Assert.AreEqual(war.Broken, got.Broken); Assert.AreEqual(war.Winner, got.Winner); Assert.AreEqual(war.MomentCount, got.MomentCount);
            Assert.AreEqual(war.TrainAt, got.TrainAt); Assert.AreEqual(war.TrainWait, got.TrainWait); Assert.AreEqual(war.Water, got.Water); Assert.AreEqual(war.WaterWakes, got.WaterWakes);
            Assert.Less(Far(war.DogAt, got.DogAt), 0.002f, "the dog");
            for (int i = 0; i < war.Men.Length; i++)
            {
                Assert.AreEqual(war.Men[i].Act, got.Men[i].Act); Assert.AreEqual(war.Men[i].Aboard, got.Men[i].Aboard);
                if (war.Men[i].Act != Act.Gone) Assert.Less(Far(war.Men[i].At, got.Men[i].At), 0.002f, "soldier " + i);
            }
            for (int i = 0; i < war.Moments.Length; i++) { Assert.AreEqual(war.Moments[i].Kind, got.Moments[i].Kind); Assert.AreEqual(war.Moments[i].Who, got.Moments[i].Who); Assert.AreEqual(war.Moments[i].What, got.Moments[i].What); }
            if (war.Broken != 0) broken++;
            if (war.Water >= 0f) wet++;
            if (war.Dog != Dog.Sleeps) dogs++;
        }
    }

    [Test]
    public void TheTrainRunsOnSmoothlyForTheJoiner()
    {
        var war = new War(3, Map.Of(1));
        var stream = new ToyStream();
        ToyState sent = new ToyState(), seen = new ToyState();
        float last = -1f, most = 0f, all = 0f;
        for (int n = 0; n < 60 * 60; n++)
        {
            war.Step();
            if (n % 3 == 0) { sent.Take(war, 1f); stream.Add(sent.Write(null)); }
            Assert.IsTrue(stream.Sample(seen, 1f / 60f));
            if (last >= 0f) { float step = Mathf.Repeat(seen.TrainAt - last + 0.5f, Rails.Length) - 0.5f; most = Mathf.Max(most, Mathf.Abs(step)); all += step; Assert.Greater(step, -0.001f, "it went backwards"); }
            last = seen.TrainAt;
            Assert.Less(Round(war.TrainAt, seen.TrainAt), 0.10f, "it's somewhere else");
        }
        Assert.Less(most, 0.03f, "it jumped");
        Assert.Greater(all, Rails.Length, "it never got round");
    }

    [Test]
    public void ANewRoundElsewhereIsAnewStart()
    {
        var stream = new ToyStream();
        ToyState sent = new ToyState(), seen = new ToyState();
        for (int place = 0; place < Map.Count; place++)
        {
            var war = new War(40 + place, Map.Of(place));
            for (int n = 0; n < 200; n++) war.Step();
            sent.Take(war, 1f); stream.Add(sent.Write(null));
            Assert.IsTrue(stream.Sample(seen, 1f / 60f));
            Assert.AreEqual(place, seen.Place);
            Assert.Less(Far(Map.Of(place).Basket, seen.DogAt), 0.002f);
        }
    }
}
