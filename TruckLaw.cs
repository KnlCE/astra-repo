namespace AstraRepo
{
    /// <summary>
    /// What <see cref="Truck"/> decides at its door that needs nothing of the game, kept apart so that a test
    /// plays it without Unity (tests/AstraRepo.Tests). With you on the truck's step and her on its ramp or the
    /// floor at its door (outside its room), every half step of yours had her walk back to the door's point of
    /// the level's paths and round to where she stood: 13 times in three minutes. Now she stays by you, and
    /// walks up to you straight from where she stands.
    /// </summary>
    static class TruckLaw
    {
        /// <summary>In the truck within this of you, she stands by you, metres.</summary>
        internal const float NearYou = 2.2f;
        /// <summary>Walking up to you, she stops this short of your feet, metres.</summary>
        internal const float StopShort = 1.4f;
        /// <summary>Outside the truck's room, she walks in to you straight from where she stands within this,
        /// metres; further, by the level's paths to its door.</summary>
        internal const float StraightIn = 6f;

        /// <summary>
        /// She is by you, <paramref name="apart"/> metres off: within <see cref="NearYou"/> (walking up, a little
        /// more than <see cref="StopShort"/>). Outside the truck's room only with nothing between your chests
        /// (<paramref name="clearToYou"/>), else just at its door (a little more than StopShort), not through
        /// its wall.
        /// </summary>
        internal static bool Beside(float apart, bool walking, bool herIn, bool clearToYou)
        {
            float near = walking ? StopShort + 0.3f : NearYou;
            return apart < near && (herIn || clearToYou || apart < StopShort + 0.4f);
        }

        /// <summary>
        /// Her way in to you starts where she stands: in the truck's room, or outside it within
        /// <see cref="StraightIn"/> with a straight way to you (<paramref name="straightToYou"/>). Else it goes
        /// by the door's point of the level's paths: from its step or the floor at its door that point lay behind
        /// her, and she walked back to it.
        /// </summary>
        internal static bool StraightFromHer(bool herIn, float apart, bool straightToYou) =>
            herIn || (straightToYou && apart <= StraightIn);
    }
}
