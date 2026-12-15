using System;
using System.Collections.Generic;
using Xunit;

namespace AstraRepo.Tests
{
    /// <summary>
    /// The truck at its door, played on the floor plan (metres; x and z as the level has them). The cases are
    /// from a log: you on the truck's step, she on its ramp or the floor at its door, outside its room, and
    /// every half step of yours she walked back to the door's point of the level's paths and round to where
    /// she stood (her way 3 to 7 m, where it left her 0.1 to 0.8 m from where she was).
    /// </summary>
    public class TruckLawTests
    {
        readonly struct P
        {
            public readonly float X, Z;
            public P(float x, float z) { X = x; Z = z; }
            public static P operator +(P a, P b) => new P(a.X + b.X, a.Z + b.Z);
            public static P operator -(P a, P b) => new P(a.X - b.X, a.Z - b.Z);
            public static P operator *(P a, float k) => new P(a.X * k, a.Z * k);
            public float Length => MathF.Sqrt(X * X + Z * Z);
            public override string ToString() => $"({X:0.00}, {Z:0.00})";
        }

        /// <summary>The door's point of the level's paths (the game's own at the truck), and the nearest point of
        /// the level's mesh she was taken in from later.</summary>
        static readonly P PathPoint = new P(0.00f, 21.77f), MeshPoint = new P(-1.90f, 12.56f);

        static float Angle(P a, P b)
        {
            float la = a.Length, lb = b.Length;
            if (la < 1e-4f || lb < 1e-4f) return 0;
            float c = (a.X * b.X + a.Z * b.Z) / (la * lb);
            return MathF.Acos(Math.Clamp(c, -1f, 1f)) * 180f / MathF.PI;
        }

        /// <summary>Where she stops walking up to <paramref name="to"/> from <paramref name="from"/> (as the truck).</summary>
        static P ShortOf(P from, P to)
        {
            float d = (to - from).Length;
            return d <= TruckLaw.StopShort ? from : from + (to - from) * ((d - TruckLaw.StopShort) / d);
        }

        /// <summary>Her way in from outside the truck's room, as the truck builds it: straight from where she
        /// stands, else by the door's point to <see cref="TruckLaw.StopShort"/> of you.</summary>
        static List<P> WayIn(P her, P you, P door, bool straight)
        {
            float apart = (you - her).Length;
            if (TruckLaw.StraightFromHer(false, apart, straight)) return new List<P> { her, ShortOf(her, you) };
            return new List<P> { her, door, ShortOf(door, you) };
        }

        static float Length(List<P> way)
        {
            float l = 0;
            for (int i = 1; i < way.Count; i++) l += (way[i] - way[i - 1]).Length;
            return l;
        }

        static void Say(string line) => TestContext.Current.TestOutputHelper?.WriteLine(line);

        /// <summary>Her place and your eyes' at each walk in of the log, and the door's point it went by.</summary>
        public static TheoryData<float, float, float, float, bool> FromTheLog => new TheoryData<float, float, float, float, bool>
        {
            { -0.15f, 20.31f, -0.42f, 18.59f, true },
            { -0.21f, 19.98f, -0.38f, 18.21f, true },
            { -0.14f, 19.94f, -0.25f, 18.26f, true },
            { -0.16f, 19.58f, -0.29f, 17.65f, true },
            { -0.20f, 19.55f, -0.30f, 17.87f, true },
            { -0.19f, 19.16f, -0.30f, 17.33f, true },
            { -0.11f, 19.37f, -0.33f, 17.61f, true },
            { -0.22f, 19.62f, -0.29f, 17.86f, true },
            { -0.17f, 19.38f, -0.31f, 17.66f, true },
            { -0.20f, 19.02f, -0.51f, 17.37f, true },
            { -0.24f, 18.32f, -0.45f, 16.65f, true },
            { -0.34f, 17.97f, -0.34f, 16.21f, true },
            { -0.24f, 17.71f, -0.19f, 15.94f, true },
            { -0.93f, 14.17f, 0.00f, 16.16f, false },
            { -0.67f, 14.88f, 0.19f, 16.42f, false },
        };

        [Theory]
        [MemberData(nameof(FromTheLog))]
        public void At_its_door_she_no_longer_walks_back_round_the_doors_point(float hx, float hz, float yx, float yz, bool byPathPoint)
        {
            var her = new P(hx, hz);
            var you = new P(yx, yz);
            var door = byPathPoint ? PathPoint : MeshPoint;
            var toYou = you - her;
            float apart = toYou.Length;

            // The old way (by the door's point): back first, round, and to where she stood.
            var old = WayIn(her, you, door, straight: false);
            float oldTurn = Angle(old[1] - old[0], toYou);
            float oldLeft = (old[old.Count - 1] - her).Length;
            Assert.True(oldTurn > 120f, $"the old way went {oldTurn:0}° off the way to you");
            Assert.True(oldLeft < 1f, $"the old way left her {oldLeft:0.0} m from where she stood");
            Assert.True(Length(old) > 2f * oldLeft + 1.5f, $"the old way was {Length(old):0.0} m");

            // Now: by you (nothing between your chests at its door), or a straight step up to you.
            bool beside = TruckLaw.Beside(apart, walking: false, herIn: false, clearToYou: true);
            float walked = 0, turn = 0;
            if (!beside)
            {
                var now = WayIn(her, you, door, straight: true);
                walked = Length(now);
                turn = Angle(now[1] - now[0], toYou);
                Assert.True(turn < 10f, $"her way now goes {turn:0}° off the way to you");
                Assert.True(walked <= apart - TruckLaw.StopShort + 0.01f, $"her way now is {walked:0.0} m, {apart:0.0} m from you");
            }
            Say($"{apart:0.00} m from you: the old way {Length(old):0.0} m, {oldTurn:0}° back, left her {oldLeft:0.0} m from her place; now {(beside ? "she stays" : $"{walked:0.0} m straight, {turn:0}°")}");
        }

        /// <summary>
        /// You edge into the truck on its step: half a step in, a quarter back, ten times (2.5 m in all, as in
        /// the log). She stood where her walk in ended, short of you on the line from the door's point.
        /// </summary>
        static (int walks, int back, float walked, float worstTurn) PlayStep(bool now)
        {
            var axis = new P(0, -1); // into the truck
            var you = new P(-0.33f, 18.6f);
            var her = ShortOf(PathPoint, you);
            int walks = 0, back = 0;
            float walked = 0, worstTurn = 0;
            for (int i = 0; i < 20; i++)
            {
                you += axis * (i % 2 == 0 ? 0.5f : -0.25f);
                float apart = (you - her).Length;
                if (TruckLaw.Beside(apart, walking: false, herIn: false, clearToYou: now)) continue;
                var way = WayIn(her, you, PathPoint, straight: now);
                float turn = Angle(way[1] - way[0], you - her);
                walks++;
                if (turn > 90f) back++;
                walked += Length(way);
                worstTurn = Math.Max(worstTurn, turn);
                her = way[way.Count - 1];
            }
            Assert.True(TruckLaw.Beside((you - her).Length, false, false, now), "she ended by you");
            return (walks, back, walked, worstTurn);
        }

        [Fact]
        public void You_edging_in_on_its_step_never_has_her_walk_back_round_and_only_straight_after_you()
        {
            var old = PlayStep(now: false);
            var now = PlayStep(now: true);
            Say($"old: {old.walks} walks, {old.back} back first, {old.walked:0.0} m, worst {old.worstTurn:0}°");
            Say($"now: {now.walks} walks, {now.back} back first, {now.walked:0.0} m, worst {now.worstTurn:0}°");
            Assert.True(old.back >= 4, $"the old rule walked her back {old.back} times");
            Assert.Equal(0, now.back);
            Assert.True(now.worstTurn < 10f, $"now her way went {now.worstTurn:0}° off the way to you");
            Assert.True(now.walked <= 2.5f + 0.01f, $"now she walked {now.walked:0.0} m after your 2.5 m");
            Assert.True(now.walks < old.walks, $"now {now.walks} walks, before {old.walks}");
        }

        [Fact]
        public void Through_its_wall_or_far_off_she_keeps_the_doors_rule_and_the_levels_paths()
        {
            // 2 m from you outside its room: by you only with nothing between your chests.
            Assert.True(TruckLaw.Beside(2.0f, walking: false, herIn: false, clearToYou: true));
            Assert.False(TruckLaw.Beside(2.0f, walking: false, herIn: false, clearToYou: false));
            Assert.True(TruckLaw.Beside(1.7f, walking: false, herIn: false, clearToYou: false));
            Assert.True(TruckLaw.Beside(2.0f, walking: false, herIn: true, clearToYou: false));
            // Walking up to you she goes on to StopShort and a little, wherever she is.
            Assert.False(TruckLaw.Beside(2.0f, walking: true, herIn: true, clearToYou: true));
            // Outside its room: straight only with a straight way, and not from afar.
            Assert.False(TruckLaw.StraightFromHer(false, 3f, straightToYou: false));
            Assert.False(TruckLaw.StraightFromHer(false, TruckLaw.StraightIn + 1f, straightToYou: true));
            Assert.True(TruckLaw.StraightFromHer(false, 3f, straightToYou: true));
            Assert.True(TruckLaw.StraightFromHer(true, 10f, straightToYou: false));
        }
    }
}
