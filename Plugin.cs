using Astra.Bridge;
using Astra.Sdk;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace AstraRepo
{
    /// <summary>
    /// Astra for R.E.P.O.: she comes along on the extraction.
    /// <list type="bullet">
    /// <item>she accompanies YOUR player and is drawn into the camera you look through;</item>
    /// <item>she is sized to your player's standing height and follows you through the level;</item>
    /// <item>raw facts for her animation set every frame: crouching, crawling, sliding, tumbling,
    /// sprinting, and her own pushing_cart and carrying. What they look like is the set's business;</item>
    /// <item>with Astra Link (when Astra started the game with it, and only what you switched on), her AI
    /// may ask her to wait, come or look, and reads the haul, the loot you found or she saw, the carts and
    /// the extraction points (<see cref="RepoLink"/>);</item>
    /// <item>when you ask, in a game you play alone, she pushes the cart after you, to you or into the
    /// extraction zone, and carries loot gently into the cart, the zone or to you (<see cref="Work"/>).</item>
    /// </list>
    /// Every game type is reached by NAME through <see cref="Astra.Sdk.GameType"/>: this plugin compiles
    /// against the Astra SDK, BepInEx, Harmony and Unity only, never the game's own assemblies.
    /// </summary>
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency(AstraSdk.Guid, AstraSdk.Dependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        /// <summary>Her height as a share of your player's standing height.</summary>
        const float HeightShare = 0.95f;

        static readonly GameType CameraUtilsType = GameType.Find("CameraUtils");
        static readonly Member<UnityEngine.Camera> MainCamera = CameraUtilsType.Member<UnityEngine.Camera>("MainCamera");

        internal static ManualLogSource Log;

        Work work;
        RepoLink repoLink;

        void Awake()
        {
            Log = Logger;
            var astra = AstraSdk.Register(MyPluginInfo.PLUGIN_GUID, "R.E.P.O.");
            foreach (var fact in new[] { "crouching", "crawling", "sliding", "tumbling", "sprinting", "pushing_cart", "carrying" })
                astra.DeclareParam(fact, ParamType.Bool);
            astra.Defaults.MatchPlayerHeight = HeightShare;
            astra.Defaults.TeleportDistance = 20f;
            // What she bumps into: everything a ray meets, but the level's NavmeshOnly boxes, which only
            // shape the navigation mesh and stop nobody (she was held up by 'NavMesh Box (1)' on her way to
            // you, live check 2026-12-12).
            int navOnly = LayerMask.NameToLayer("NavmeshOnly");
            if (navOnly >= 0) astra.Defaults.GroundMask = Physics.DefaultRaycastLayers & ~(1 << navOnly);
            // How dim she gets in the dark: R.E.P.O.'s levels are near black (no sun, ambient 0.01-0.02), and
            // the engine's default floor, 0.20 of her albedo, left her bright where the scene around her was
            // black (live check 2026-12-13). 0.05 is the lowest floor the engine accepts.
            astra.UseLook(floor: 0.05f);
            astra.UseCamera(() => MainCamera.Get(CameraUtilsType.Static<object>("Instance")));
            astra.UsePlayer(_ => RepoPlayer.Locate());
            var orders = new Orders();
            work = new Work();
            astra.UseBrain(new RepoBrain(orders, work, HeightShare));
            // The way across the level: the foundation's follower walks round walls and through doors on
            // the game's NavMesh (she pressed into every door frame, live check 2026-12-11).
            astra.UsePathHint(PathHints.NavMesh);
            astra.OnFrame(f =>
            {
                var pc = RepoPlayer.Local;
                if (pc == null) return;
                var avatar = RepoPlayer.Avatar(pc);
                f.Params.Set("crouching", RepoPlayer.Crouching.Get(pc))
                    .Set("crawling", RepoPlayer.Crawling.Get(pc))
                    .Set("sliding", RepoPlayer.IsSliding.Get(avatar))
                    .Set("tumbling", RepoPlayer.IsTumbling.Get(avatar))
                    .Set("sprinting", RepoPlayer.IsSprinting.Get(avatar));
            });
            repoLink = new RepoLink(astra, orders, work, Logger);
            // While she pushes a cart it is handled, as when a player holds it (Carts.Patch).
            Carts.Patch(new Harmony(MyPluginInfo.PLUGIN_GUID), Logger);
            Logger.LogInfo("Astra is coming along on the extraction");
        }

        bool probed;

        void Update()
        {
            ReportFog();
            // Every lookup once, after the game has loaded its types: a name this build lacks is reported.
            if (probed || !RepoWorld.InLevel) return;
            probed = true;
            RepoWorld.Probe();
            Valuables.Probe();
            Carts.Probe();
            foreach (var m in GameType.Missing) Logger.LogWarning($"missing in this R.E.P.O.: {m}");
            foreach (var m in Repo.MissingMethods) Logger.LogWarning($"missing in this R.E.P.O.: {m}");
        }

        string fogWhere = "menu";
        bool fogOn;
        FogMode fogMode;
        Color fogColour;
        float fogStart, fogEnd, fogDensity;

        /// <summary>
        /// The scene's fog, one line when the player arrives in a level, the shop or the truck, and again
        /// whenever it changes there: the foundation hands <c>RenderSettings</c>' fog colour to her light as
        /// it is, and a light colour turns her grey in the fog. Its own "her light here" line gives the mode,
        /// not the colour.
        /// </summary>
        void ReportFog()
        {
            string where = RepoWorld.Where;
            bool arrived = where != fogWhere;
            fogWhere = where;
            if (where == "menu") return;
            bool on = RenderSettings.fog;
            FogMode mode = RenderSettings.fogMode;
            Color colour = RenderSettings.fogColor;
            float start = RenderSettings.fogStartDistance, end = RenderSettings.fogEndDistance, density = RenderSettings.fogDensity;
            if (!arrived && on == fogOn && mode == fogMode && colour == fogColour && start == fogStart && end == fogEnd && density == fogDensity)
                return;
            fogOn = on; fogMode = mode; fogColour = colour; fogStart = start; fogEnd = end; fogDensity = density;
            if (!on) { Logger.LogInfo($"fog in the {where}: none"); return; }
            Color lin = colour.linear;
            string extent = mode == FogMode.Linear ? $"{start:0.#}..{end:0.#} m" : $"density {density:0.####}";
            Logger.LogInfo($"fog in the {where}: {mode} {extent}, colour {colour.r:0.000} {colour.g:0.000} {colour.b:0.000} " +
                           $"(linear {lin.r:0.0000} {lin.g:0.0000} {lin.b:0.0000}, luminance {0.2126f * lin.r + 0.7152f * lin.g + 0.0722f * lin.b:0.0000})");
        }

        void FixedUpdate() => work?.Fixed(UnityEngine.Time.fixedDeltaTime);

        void LateUpdate() => GrabBeam.Draw(work);

        void OnApplicationQuit() => repoLink?.Quit();
    }
}
