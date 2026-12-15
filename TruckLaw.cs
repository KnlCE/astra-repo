using System;

namespace AstraRepo
{
    /// <summary>
    /// What <see cref="Truck"/> decides at its door, on the floor plan (x, z), kept apart from the game so that
    /// a test plays it without Unity (tests/AstraRepo.Tests); the game's own look along a line comes in as a
    /// <see cref="Line"/>. With you on the truck's step and her on its ramp or the floor at its door (outside
    /// its room), every half step of yours had her walk back to the door's point of the level's paths and
    /// round to where she stood: 13 times in three minutes. Now she stays by you while she sees you, and walks
    /// up to you straight from where she stands when nothing is between you.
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

        /// <summary>A line on the floor plan from (<paramref name="ax"/>, <paramref name="az"/>) to
        /// (<paramref name="bx"/>, <paramref name="bz"/>): whether she gets along it, or sees along it.</summary>
        internal delegate bool Line(float ax, float az, float bx, float bz);

        /// <summary>
        /// She is by you, <paramref name="apart"/> metres off: within <see cref="NearYou"/> (walking up, a little
        /// more than <see cref="StopShort"/>), in the truck's room, or outside it when she sees you
        /// (<paramref name="seesYou"/>: nothing between you at her knee or at her chest). Not through its wall:
        /// a step inside it, you had her stand by you outside it.
        /// </summary>
        internal static bool Beside(float apart, bool walking, bool herIn, bool seesYou)
        {
            float near = walking ? StopShort + 0.3f : NearYou;
            return apart < near && (herIn || seesYou);
        }

        /// <summary>Where she stops walking up to (<paramref name="tx"/>, <paramref name="tz"/>) from
        /// (<paramref name="fx"/>, <paramref name="fz"/>): <see cref="StopShort"/> short of it, or where she is
        /// when nearer than that.</summary>
        internal static void ShortOf(float fx, float fz, float tx, float tz, out float sx, out float sz)
        {
            float dx = tx - fx, dz = tz - fz;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            float k = d <= StopShort ? 0 : (d - StopShort) / d;
            sx = fx + dx * k;
            sz = fz + dz * k;
        }

        /// <summary>
        /// Her way in to you (at <paramref name="yx"/>, <paramref name="yz"/>) starts where she stands (at
        /// <paramref name="hx"/>, <paramref name="hz"/>): in the truck's room; or outside it within
        /// <see cref="StraightIn"/> when she <paramref name="walks"/> to where she stops short of you and
        /// <paramref name="sees"/> you all the way, the last metres she does not walk too. Else it goes by the
        /// door's point of the level's paths. Why: from its step or the floor at its door that point lay behind
        /// her, and she walked back to it; and a line looked at only as far as where she stops left her outside
        /// its wall, you a step inside it.
        /// </summary>
        internal static bool StraightFromHer(bool herIn, float hx, float hz, float yx, float yz, Line walks, Line sees)
        {
            if (herIn) return true;
            float dx = yx - hx, dz = yz - hz;
            if (!(Math.Sqrt(dx * dx + dz * dz) <= StraightIn)) return false;
            ShortOf(hx, hz, yx, yz, out float sx, out float sz);
            return sees(hx, hz, yx, yz) && walks(hx, hz, sx, sz);
        }
    }
}
