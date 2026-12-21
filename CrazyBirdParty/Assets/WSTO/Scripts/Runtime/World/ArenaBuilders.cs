using System.Collections.Generic;
using UnityEngine;
using WSTO.Logic;

namespace WSTO
{
    /// <summary>World-space text label (legacy TextMesh, works in URP and built-in).</summary>
    public static class Label3D
    {
        public static TextMesh Make(Transform parent, Vector3 pos, string text, Color color, float size = 0.25f, bool billboard = true)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = UIKit.Font;
            tm.fontSize = 64;
            tm.characterSize = size * 0.1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            if (billboard) go.AddComponent<Billboard>();
            return tm;
        }
    }

    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = ThirdPersonCamera.Instance;
            if (cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position, Vector3.up);
        }
    }

    /// <summary>Zone the local player can stand in to interact (portals, jukebox, wardrobe...).</summary>
    public class InteractZone : MonoBehaviour
    {
        public static readonly List<InteractZone> Active = new List<InteractZone>();
        public string promptKey;
        public System.Action<BirdAgent> OnEnter;     // fires immediately when a bird enters
        public System.Action<BirdAgent> OnInteract;  // fires when the player presses the action button inside
        public bool playerOnly = true;
        public readonly HashSet<BirdAgent> inside = new HashSet<BirdAgent>();

        void OnEnable() { Active.Add(this); }
        void OnDisable() { Active.Remove(this); inside.Clear(); }

        void OnTriggerEnter(Collider other)
        {
            var b = other.GetComponentInParent<BirdAgent>();
            if (b == null) return;
            inside.Add(b);
            if (!playerOnly || b.IsLocalPlayer) OnEnter?.Invoke(b);
        }

        void OnTriggerExit(Collider other)
        {
            var b = other.GetComponentInParent<BirdAgent>();
            if (b != null) inside.Remove(b);
        }

        public static InteractZone ForPlayer(BirdAgent player)
        {
            foreach (var z in Active) if (z.inside.Contains(player) && z.OnInteract != null) return z;
            return null;
        }

        public static InteractZone Make(Transform parent, Vector3 pos, Vector3 size, string promptKey)
        {
            var go = new GameObject("Interact_" + promptKey);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = size;
            var z = go.AddComponent<InteractZone>(); z.promptKey = promptKey;
            return z;
        }
    }

    /// <summary>Animated disco floor: tiles swap colours on the beat.</summary>
    public class DanceFloor : MonoBehaviour
    {
        public float bpm = 112f;
        readonly List<MeshRenderer> tiles = new List<MeshRenderer>();
        Material[] mats;
        float timer; int beat;
        public Vector3 Center => transform.position;
        public float HalfSize = 6f;

        public void Add(MeshRenderer r) => tiles.Add(r);

        void Start()
        {
            mats = new[] { Mat.Lit(Palette.Violet, 0.6f, 0.35f), Mat.Lit(Palette.Turquoise, 0.6f, 0.35f), Mat.Lit(Palette.Gold, 0.6f, 0.35f), Mat.Lit(Palette.Pink, 0.6f, 0.35f), Mat.Lit(Palette.Midnight, 0.6f) };
        }

        void Update()
        {
            timer += Time.deltaTime;
            if (timer < 60f / bpm) return;
            timer = 0; beat++;
            for (int i = 0; i < tiles.Count; i++) tiles[i].sharedMaterial = mats[(i * 7 + beat * 3 + (i / 8) * beat) % mats.Length];
        }

        public bool Contains(Vector3 p) => Mathf.Abs(p.x - Center.x) < HalfSize && Mathf.Abs(p.z - Center.z) < HalfSize && p.y > Center.y - 1f && p.y < Center.y + 3f;
    }

    public class PartyRoomLayout
    {
        public Vector3 spawn;
        public readonly List<Vector3> botSpawns = new List<Vector3>();
        public readonly List<Vector3> wanderPoints = new List<Vector3>();
        public DanceFloor danceFloor;
        public readonly Dictionary<GameModeId, InteractZone> portals = new Dictionary<GameModeId, InteractZone>();
        public InteractZone jukebox, wardrobe, confettiButton;
        public Rigidbody beachBall;
        public float killY = -4f;
    }

    public class HideSeekLayout
    {
        public readonly List<HideSpot> spots = new List<HideSpot>();
        public readonly List<Vector3> spawns = new List<Vector3>();
        public readonly List<Vector3> patrol = new List<Vector3>();
        public Vector3 seekerSpawn;
        public float radius = 24f;
        public float killY = -4f;
    }

    public class PrankArenaLayout
    {
        public readonly List<Vector3> blueSpawns = new List<Vector3>();
        public readonly List<Vector3> goldSpawns = new List<Vector3>();
        public readonly List<Vector3> boxSpots = new List<Vector3>();
        public SurfaceTraits floor;
        public Vector2 halfSize = new Vector2(21f, 15f);
        public float killY = -4f;
    }

    /// <summary>A bush/crate/hay pile where hiders can disappear.</summary>
    public class HideSpot : MonoBehaviour
    {
        public readonly HashSet<BirdAgent> inside = new HashSet<BirdAgent>();
        public Vector3 Center => transform.position;
        float shakeUntil;
        Vector3 baseScale;

        void Start() { baseScale = transform.localScale; }

        public void Rustle()
        {
            shakeUntil = Time.time + 0.4f;
            AudioManager.Play3D(Sfx.Whoosh, transform.position, 0.4f, 1.6f);
        }

        void Update()
        {
            if (Time.time < shakeUntil) transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * 50f) * 0.04f);
            else if (baseScale != Vector3.zero) transform.localScale = baseScale;
        }
    }

    public static class ArenaBuilders
    {
        static readonly Color Grass = Palette.Hex("#7CD65C");
        static readonly Color Hedge = Palette.Hex("#3E9B48");

        // ------------------------------------------------------------------ Party Room
        public static PartyRoomLayout BuildPartyRoom(Transform root)
        {
            var L = new PartyRoomLayout();
            var stat = new GameObject("Static").transform; stat.SetParent(root, false);
            var dyn = new GameObject("Dynamic").transform; dyn.SetParent(root, false);
            EnvironmentKit.BuildBase(root, Palette.Hex("#7A6CF0"), Palette.Hex("#FFD7EC"));
            EnvironmentKit.DistantIslands(stat, Vector3.zero, 160f, 8, 11);
            EnvironmentKit.Clouds(stat, Vector3.zero, 150f, 8, 12);

            EnvironmentKit.Disc(stat, "Plaza", new Vector3(0, -0.5f, 0), 24f, 1f, Palette.Hex("#F6E3B4"), Palette.Violet);
            Shapes.Cyl("Lawn", stat, new Vector3(0, 0.01f, 0), new Vector3(46f, 0.01f, 46f), Grass, false);
            L.spawn = new Vector3(0, 0.2f, 14f);

            // dance floor
            var floorRoot = new GameObject("DanceFloor");
            floorRoot.transform.SetParent(dyn, false);
            floorRoot.transform.position = new Vector3(0, 0.05f, 0);
            L.danceFloor = floorRoot.AddComponent<DanceFloor>();
            for (int x = 0; x < 8; x++)
                for (int z = 0; z < 8; z++)
                {
                    var t = Shapes.Box("Tile", floorRoot.transform, new Vector3(-5.25f + x * 1.5f, 0, -5.25f + z * 1.5f), new Vector3(1.45f, 0.1f, 1.45f), Palette.Violet, false);
                    L.danceFloor.Add(t.GetComponent<MeshRenderer>());
                }
            var floorCol = floorRoot.AddComponent<BoxCollider>(); floorCol.size = new Vector3(12, 0.1f, 12);

            // DJ booth / jukebox
            Shapes.Box("Booth", stat, new Vector3(0, 0.75f, -11f), new Vector3(6f, 1.5f, 2f), Palette.Midnight, true);
            Shapes.Box("Deck", stat, new Vector3(0, 1.55f, -11f), new Vector3(5f, 0.15f, 1.6f), Palette.Violet, false);
            for (int s = -1; s <= 1; s += 2)
            {
                var spk = Shapes.Box("Speaker", dyn, new Vector3(s * 5f, 1.5f, -11f), new Vector3(1.8f, 3f, 1.6f), Palette.Ink, true);
                var cone = Shapes.Cyl("Woofer", spk.transform, new Vector3(0, -0.15f, 0.52f), new Vector3(0.6f, 0.05f, 0.4f), Palette.Turquoise, false, Quaternion.Euler(90, 0, 0));
                cone.AddComponent<Pulser>();
            }
            L.jukebox = InteractZone.Make(dyn, new Vector3(0, 1f, -9f), new Vector3(6f, 2f, 2.5f), "interact.jukebox");
            Label3D.Make(stat, new Vector3(0, 3.6f, -11f), "♪ DJ ♪", Palette.Gold, 0.5f);

            // trampolines
            foreach (var p in new[] { new Vector3(-13f, 0, 3f), new Vector3(13f, 0, 3f) })
            {
                var tramp = Shapes.Cyl("Trampoline", stat, p + Vector3.up * 0.3f, new Vector3(4.2f, 0.3f, 4.2f), Palette.Turquoise, true);
                Shapes.Part("Ring", tramp.transform, Shapes.Torus, Mat.Lit(Palette.Gold, 0.6f), new Vector3(0, 1f, 0), new Vector3(1.05f, 3f, 1.05f));
                var tr = tramp.AddComponent<SurfaceTraits>(); tr.bounce = 15f;
                L.wanderPoints.Add(p);
            }

            // beach ball
            var ball = Shapes.Ball("BeachBall", dyn, new Vector3(4f, 3f, 8f), Vector3.one * 2.2f, Palette.Coral, true);
            for (int i = 0; i < 3; i++) Shapes.Box("Stripe", ball.transform, Vector3.zero, new Vector3(1.01f, 0.18f, 1.01f), i == 0 ? Color.white : (i == 1 ? Palette.Turquoise : Palette.Gold), false, Quaternion.Euler(i * 60f, 0, 90));
            var brb = ball.AddComponent<Rigidbody>(); brb.mass = 0.35f; brb.drag = 0.3f; brb.angularDrag = 0.3f;
            ball.GetComponent<Collider>().sharedMaterial = new PhysicMaterial("Bouncy") { bounciness = 0.8f, bounceCombine = PhysicMaterialCombine.Maximum, dynamicFriction = 0.3f };
            L.beachBall = brb;

            // portals to the game modes
            Portal(dyn, stat, L, GameModeId.CrazyRace, new Vector3(-17f, 0, -6f), 60f, Palette.Gold);
            Portal(dyn, stat, L, GameModeId.HideAndSeek, new Vector3(17f, 0, -6f), -60f, Palette.Leaf);
            Portal(dyn, stat, L, GameModeId.PrankWar, new Vector3(0f, 0, -19.5f), 0f, Palette.Coral);

            // wardrobe mirror
            Shapes.Box("WardrobeFrame", stat, new Vector3(-18f, 1.6f, 9f), new Vector3(0.5f, 3.2f, 2.4f), Palette.Gold, true, Quaternion.Euler(0, -30, 0));
            Shapes.Box("Mirror", stat, new Vector3(-17.7f, 1.6f, 9.1f), new Vector3(0.1f, 2.8f, 2f), Palette.Hex("#CFEFFF"), false, Quaternion.Euler(0, -30, 0)).GetComponent<Renderer>().sharedMaterial = Mat.Lit(Palette.Hex("#CFEFFF"), 0.95f);
            L.wardrobe = InteractZone.Make(dyn, new Vector3(-16.5f, 1f, 9.5f), new Vector3(3f, 2f, 3f), "interact.wardrobe");
            Label3D.Make(stat, new Vector3(-18f, 3.8f, 9f), "WARDROBE", Palette.Gold, 0.35f);

            // confetti button
            Shapes.Cyl("ButtonBase", stat, new Vector3(16.5f, 0.4f, 10f), new Vector3(1.4f, 0.4f, 1.4f), Palette.Midnight, true);
            var btn = Shapes.Cyl("Button", dyn, new Vector3(16.5f, 0.9f, 10f), new Vector3(1f, 0.12f, 1f), Palette.Coral, false);
            btn.AddComponent<Pulser>();
            L.confettiButton = InteractZone.Make(dyn, new Vector3(16.5f, 1f, 10f), new Vector3(2.6f, 2f, 2.6f), "interact.confetti");

            // slide tower
            for (int i = 0; i < 5; i++)
            {
                float top = 0.76f * (i + 1);
                Shapes.Box("TowerStep", stat, new Vector3(9f, top * 0.5f, -16f + i * 1.2f), new Vector3(3f, top, 1.2f), i % 2 == 0 ? Palette.Cloud : Palette.Pink, true);
            }
            Shapes.Box("TowerTop", stat, new Vector3(9f, 3.6f, -9.2f), new Vector3(3f, 0.4f, 3f), Palette.Gold, true);
            float sl = Mathf.Atan2(3.8f, 8f) * Mathf.Rad2Deg;
            var slide = Shapes.Box("Slide", stat, new Vector3(9f, 1.8f, -3.6f), new Vector3(2.6f, 0.3f, 8.9f), Palette.Turquoise, true, Quaternion.Euler(sl, 0, 0));
            var st = slide.AddComponent<SurfaceTraits>(); st.friction = 0.2f; st.push = new Vector3(0, 0, 3f);

            // decor
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36f * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * 21.5f, 0, Mathf.Sin(a) * 21.5f);
                if (Mathf.Abs(p.z + 19.5f) < 4f || Mathf.Abs(p.x) > 15f && p.z < 0 && p.z > -10) continue;
                if (i % 2 == 0) EnvironmentKit.PalmTree(stat, p, 0.9f); else EnvironmentKit.Balloon(dyn, p + Vector3.up * 4f, i % 4 == 1 ? Palette.Pink : Palette.Turquoise);
            }
            for (int i = 0; i < 24; i++)
            {
                float a = i * 15f * Mathf.Deg2Rad;
                Shapes.Ball("Light", stat, new Vector3(Mathf.Cos(a) * 23.6f, 0.3f, Mathf.Sin(a) * 23.6f), Vector3.one * 0.5f, i % 3 == 0 ? Palette.Gold : (i % 3 == 1 ? Palette.Turquoise : Palette.Pink)).GetComponent<Renderer>().sharedMaterial = Mat.Lit(i % 3 == 0 ? Palette.Gold : (i % 3 == 1 ? Palette.Turquoise : Palette.Pink), 0.5f, 0.8f);
            }
            for (int i = 0; i < 4; i++) Shapes.Box("Bench", stat, new Vector3(-8f + i * 5.3f, 0.35f, 18.5f), new Vector3(3.2f, 0.7f, 1f), Palette.Hex("#B07B4A"), true);

            for (int i = 0; i < 7; i++) L.botSpawns.Add(new Vector3(-6f + i * 2f, 0.2f, 10f + (i % 2) * 2f));
            L.wanderPoints.Add(new Vector3(0, 0, 0)); L.wanderPoints.Add(new Vector3(-3, 0, 2)); L.wanderPoints.Add(new Vector3(3, 0, -2));
            L.wanderPoints.Add(new Vector3(-10, 0, 12)); L.wanderPoints.Add(new Vector3(10, 0, 14)); L.wanderPoints.Add(new Vector3(0, 0, 16));
            L.wanderPoints.Add(new Vector3(-14, 0, -12)); L.wanderPoints.Add(new Vector3(6, 0, -6)); L.wanderPoints.Add(new Vector3(-6, 0, -7));

            StaticBatchingUtility.Combine(stat.gameObject);
            return L;
        }

        static void Portal(Transform dyn, Transform stat, PartyRoomLayout L, GameModeId mode, Vector3 pos, float yaw, Color c)
        {
            var root = new GameObject("Portal_" + mode).transform;
            root.SetParent(stat, false);
            root.localPosition = pos;
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            Shapes.Cyl("Base", root, new Vector3(0, 0.2f, 0), new Vector3(5f, 0.2f, 2.4f), Palette.Midnight, true);
            Shapes.Part("Ring", root, Shapes.Torus, Mat.Lit(c, 0.7f, 0.4f), new Vector3(0, 2.6f, 0), new Vector3(4.4f, 4.4f, 4.4f), Quaternion.Euler(90, 0, 0));
            var swirl = Shapes.Part("Swirl", dyn, Shapes.PrimitiveMesh(PrimitiveType.Sphere), Mat.Transparent(c.WithAlpha(0.45f)), root.position + Vector3.up * 2.6f, new Vector3(3.8f, 3.8f, 0.3f), root.rotation, false);
            var bob = swirl.AddComponent<Bobber>(); bob.amplitude = 0.05f; bob.spin = 0f;
            swirl.AddComponent<Pulser>();
            string key = mode == GameModeId.CrazyRace ? "mode.race" : mode == GameModeId.HideAndSeek ? "mode.hide" : "mode.prank";
            Label3D.Make(root, new Vector3(0, 5.6f, 0), Loc.T(key).ToUpperInvariant(), c, 0.55f);
            var zone = InteractZone.Make(dyn, root.position + Vector3.up * 1.5f, new Vector3(2.4f, 3f, 2.4f), key);
            zone.transform.rotation = root.rotation;
            L.portals[mode] = zone;
        }

        // ------------------------------------------------------------------ Hide & Seek garden
        public static HideSeekLayout BuildHideSeek(Transform root)
        {
            var L = new HideSeekLayout();
            var stat = new GameObject("Static").transform; stat.SetParent(root, false);
            var dyn = new GameObject("Dynamic").transform; dyn.SetParent(root, false);
            EnvironmentKit.BuildBase(root, Palette.Hex("#5C7BD9"), Palette.Hex("#FFE3B8"));
            EnvironmentKit.DistantIslands(stat, Vector3.zero, 150f, 7, 21);
            EnvironmentKit.Clouds(stat, Vector3.zero, 140f, 7, 22);
            EnvironmentKit.Disc(stat, "Garden", new Vector3(0, -0.5f, 0), 27f, 1f, Grass, Palette.Hex("#C98F5A"));

            // outer hedge ring with gaps
            for (int i = 0; i < 28; i++)
            {
                if (i % 7 == 3) continue;
                float a = i * (360f / 28f);
                var p = Quaternion.Euler(0, a, 0) * Vector3.forward * 25.5f;
                Shapes.Box("OuterHedge", stat, p + Vector3.up * 1.1f, new Vector3(6f, 2.2f, 1.2f), Hedge, true, Quaternion.Euler(0, a, 0));
            }
            // inner hedge walls making nooks
            var walls = new (Vector3 p, float len, float yaw)[]
            {
                (new Vector3(-10, 0, 8), 9f, 0f), (new Vector3(10, 0, 8), 9f, 0f), (new Vector3(-10, 0, -8), 9f, 0f), (new Vector3(10, 0, -8), 9f, 0f),
                (new Vector3(-15, 0, 0), 8f, 90f), (new Vector3(15, 0, 0), 8f, 90f), (new Vector3(0, 0, 15), 7f, 90f), (new Vector3(0, 0, -15), 7f, 90f),
            };
            foreach (var w in walls) Shapes.Box("Hedge", stat, w.p + Vector3.up * 1f, new Vector3(w.len, 2f, 1.2f), Palette.Lighten(Hedge, 0.08f), true, Quaternion.Euler(0, w.yaw, 0));

            // fountain in the middle
            Shapes.Cyl("FountainBase", stat, new Vector3(0, 0.4f, 0), new Vector3(6f, 0.4f, 6f), Palette.Cloud, true);
            Shapes.Cyl("FountainWater", stat, new Vector3(0, 0.75f, 0), new Vector3(5.2f, 0.05f, 5.2f), Palette.Sea, false);
            Shapes.Cyl("FountainTop", stat, new Vector3(0, 1.6f, 0), new Vector3(1f, 1.2f, 1f), Palette.Cloud, true);

            // hide spots
            var rng = new System.Random(5);
            var spotPos = new[]
            {
                new Vector3(-6, 0, 10), new Vector3(6, 0, 10), new Vector3(-6, 0, -10), new Vector3(6, 0, -10),
                new Vector3(-18, 0, 5), new Vector3(18, 0, 5), new Vector3(-18, 0, -5), new Vector3(18, 0, -5),
                new Vector3(-4, 0, 19), new Vector3(4, 0, -19), new Vector3(-20, 0, 13), new Vector3(20, 0, -13),
                new Vector3(12, 0, 17), new Vector3(-12, 0, -17), new Vector3(-3, 0, -4.5f), new Vector3(3, 0, 4.5f),
            };
            for (int i = 0; i < spotPos.Length; i++)
            {
                var kind = i % 3;
                var spot = MakeHideSpot(dyn, spotPos[i], kind, rng);
                L.spots.Add(spot);
            }
            // decorations
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 15f) * Mathf.Deg2Rad;
                EnvironmentKit.PalmTree(stat, new Vector3(Mathf.Cos(a) * 21f, 0, Mathf.Sin(a) * 21f), 0.9f);
            }
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                Shapes.Ball("Flower", stat, new Vector3(Mathf.Cos(a) * 7.5f, 0.2f, Mathf.Sin(a) * 7.5f), Vector3.one * 0.5f, i % 2 == 0 ? Palette.Pink : Palette.Gold);
            }

            L.seekerSpawn = new Vector3(0, 0.2f, 4f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                L.spawns.Add(new Vector3(Mathf.Cos(a) * 5f, 0.2f, Mathf.Sin(a) * 5f));
                L.patrol.Add(new Vector3(Mathf.Cos(a) * 12f, 0, Mathf.Sin(a) * 12f));
            }
            StaticBatchingUtility.Combine(stat.gameObject);
            return L;
        }

        static HideSpot MakeHideSpot(Transform parent, Vector3 pos, int kind, System.Random rng)
        {
            var go = new GameObject(kind == 0 ? "Bush" : kind == 1 ? "HayPile" : "BoxStack");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var vis = new GameObject("Visual").transform; vis.SetParent(go.transform, false);
            switch (kind)
            {
                case 0:
                    for (int k = 0; k < 4; k++)
                        Shapes.Ball("Leaves", vis, new Vector3(((float)rng.NextDouble() - 0.5f) * 1.2f, 0.75f + (float)rng.NextDouble() * 0.3f, ((float)rng.NextDouble() - 0.5f) * 1.2f), Vector3.one * (1.7f + (float)rng.NextDouble() * 0.4f), k % 2 == 0 ? Hedge : Palette.Leaf);
                    break;
                case 1:
                    Shapes.Ball("Hay", vis, new Vector3(0, 0.6f, 0), new Vector3(2.8f, 1.8f, 2.6f), Palette.Hex("#E9C46A"));
                    Shapes.Ball("Hay2", vis, new Vector3(0.4f, 1.1f, 0.2f), new Vector3(1.6f, 1.2f, 1.6f), Palette.Hex("#F4D58D"));
                    break;
                default:
                    Shapes.Box("Crate", vis, new Vector3(-0.6f, 0.7f, 0), new Vector3(1.4f, 1.4f, 1.4f), Palette.Hex("#C98F5A"), false);
                    Shapes.Box("Crate", vis, new Vector3(0.7f, 0.6f, 0.4f), new Vector3(1.2f, 1.2f, 1.2f), Palette.Hex("#B07B4A"), false, Quaternion.Euler(0, 20, 0));
                    Shapes.Box("Crate", vis, new Vector3(0.1f, 1.7f, 0.1f), new Vector3(1.1f, 0.9f, 1.1f), Palette.Hex("#D9A066"), false, Quaternion.Euler(0, -15, 0));
                    Shapes.Box("Tarp", vis, new Vector3(0, 0.9f, -0.75f), new Vector3(2.6f, 1.8f, 0.1f), Palette.Violet, false);
                    break;
            }
            var bc = go.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(2.2f, 2f, 2.2f); bc.center = new Vector3(0, 1f, 0);
            var spot = vis.gameObject.AddComponent<HideSpot>();
            // the trigger lives on the root; forward events to the HideSpot on the visual so it can wobble
            var relay = go.AddComponent<HideSpotRelay>(); relay.spot = spot;
            return spot;
        }

        // ------------------------------------------------------------------ Prank arena
        public static PrankArenaLayout BuildPrankArena(Transform root)
        {
            var L = new PrankArenaLayout();
            var stat = new GameObject("Static").transform; stat.SetParent(root, false);
            var dyn = new GameObject("Dynamic").transform; dyn.SetParent(root, false);
            EnvironmentKit.BuildBase(root, Palette.Hex("#3F66D9"), Palette.Hex("#FFE8C2"));
            EnvironmentKit.DistantIslands(stat, Vector3.zero, 150f, 7, 31);
            EnvironmentKit.Clouds(stat, Vector3.zero, 140f, 7, 32);

            var floor = Shapes.Box("ArenaFloor", stat, new Vector3(0, -0.5f, 0), new Vector3(44f, 1f, 32f), Palette.Hex("#F6E3B4"), true);
            L.floor = floor.AddComponent<SurfaceTraits>();
            Shapes.Box("BlueBase", stat, new Vector3(-17f, 0.02f, 0), new Vector3(8f, 0.05f, 12f), Palette.TeamBlue, false);
            Shapes.Box("GoldBase", stat, new Vector3(17f, 0.02f, 0), new Vector3(8f, 0.05f, 12f), Palette.TeamGold, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Shapes.Box("WallZ", stat, new Vector3(0, 0.5f, s * 16.3f), new Vector3(44f, 1f, 0.6f), Palette.Violet, true);
                Shapes.Box("WallX", stat, new Vector3(s * 22.3f, 0.5f, 0), new Vector3(0.6f, 1f, 33f), Palette.Violet, true);
            }
            // central stage with ramps
            Shapes.Box("Stage", stat, new Vector3(0, 0.75f, 0), new Vector3(8f, 1.5f, 8f), Palette.Midnight, true);
            Shapes.Box("StageTop", stat, new Vector3(0, 1.52f, 0), new Vector3(7.6f, 0.05f, 7.6f), Palette.Gold, false);
            float ang = Mathf.Atan2(1.5f, 4f) * Mathf.Rad2Deg;
            Shapes.Box("RampN", stat, new Vector3(0, 0.7f, 6f), new Vector3(3f, 0.3f, 4.4f), Palette.Turquoise, true, Quaternion.Euler(ang, 0, 0));
            Shapes.Box("RampS", stat, new Vector3(0, 0.7f, -6f), new Vector3(3f, 0.3f, 4.4f), Palette.Turquoise, true, Quaternion.Euler(ang, 180, 0));
            foreach (var p in new[] { new Vector3(-9, 0, 9), new Vector3(9, 0, 9), new Vector3(-9, 0, -9), new Vector3(9, 0, -9) })
                Shapes.Cyl("Pillar", stat, p + Vector3.up * 1.5f, new Vector3(1.6f, 1.5f, 1.6f), Palette.Pink, true);
            for (int i = 0; i < 4; i++) EnvironmentKit.PalmTree(stat, new Vector3(i < 2 ? -24f : 24f, -0.2f, i % 2 == 0 ? -12f : 12f), 0.9f);
            for (int i = 0; i < 6; i++) EnvironmentKit.Balloon(dyn, new Vector3(-15 + i * 6, 7f, 17f), i % 2 == 0 ? Palette.TeamBlue : Palette.TeamGold);

            for (int i = 0; i < 4; i++)
            {
                L.blueSpawns.Add(new Vector3(-18f, 0.2f, -4.5f + i * 3f));
                L.goldSpawns.Add(new Vector3(18f, 0.2f, -4.5f + i * 3f));
            }
            L.boxSpots.AddRange(new[] { new Vector3(-9, 0.6f, 0), new Vector3(9, 0.6f, 0), new Vector3(0, 2.2f, 0), new Vector3(-4, 0.6f, 12), new Vector3(4, 0.6f, -12), new Vector3(-14, 0.6f, -12), new Vector3(14, 0.6f, 12) });
            StaticBatchingUtility.Combine(stat.gameObject);
            return L;
        }

        // ------------------------------------------------------------------ Menu stage
        public static Vector3 BuildMenuStage(Transform root)
        {
            var stat = new GameObject("Static").transform; stat.SetParent(root, false);
            var dyn = new GameObject("Dynamic").transform; dyn.SetParent(root, false);
            EnvironmentKit.BuildBase(root, Palette.Hex("#6C5BE0"), Palette.Hex("#FFC9E0"));
            EnvironmentKit.DistantIslands(stat, Vector3.zero, 120f, 8, 41);
            EnvironmentKit.Clouds(stat, Vector3.zero, 120f, 8, 42);
            EnvironmentKit.Disc(stat, "Beach", new Vector3(0, -0.5f, 0), 12f, 1f, Palette.Sand, Palette.Hex("#E0B979"));
            Shapes.Cyl("Podium", stat, new Vector3(0, 0.3f, 0), new Vector3(3.2f, 0.3f, 3.2f), Palette.Violet, true);
            Shapes.Cyl("PodiumTop", stat, new Vector3(0, 0.62f, 0), new Vector3(3.0f, 0.02f, 3.0f), Palette.Gold, false);
            EnvironmentKit.PalmTree(stat, new Vector3(-5f, 0, -3f), 1.1f);
            EnvironmentKit.PalmTree(stat, new Vector3(5.5f, 0, -2f), 0.9f);
            EnvironmentKit.PalmTree(stat, new Vector3(-7f, 0, 4f), 0.8f);
            EnvironmentKit.Balloon(dyn, new Vector3(-3f, 4f, -4f), Palette.Turquoise);
            EnvironmentKit.Balloon(dyn, new Vector3(3.5f, 4.5f, -4f), Palette.Gold);
            EnvironmentKit.Balloon(dyn, new Vector3(1f, 5.5f, -6f), Palette.Pink);
            Shapes.Ball("BeachBall", stat, new Vector3(4f, 0.7f, 2.5f), Vector3.one * 1.4f, Palette.Coral);
            StaticBatchingUtility.Combine(stat.gameObject);
            return new Vector3(0, 0.62f, 0);
        }
    }

    public class HideSpotRelay : MonoBehaviour
    {
        public HideSpot spot;
        void OnTriggerEnter(Collider o) { var b = o.GetComponentInParent<BirdAgent>(); if (b && spot) { spot.inside.Add(b); spot.Rustle(); } }
        void OnTriggerExit(Collider o) { var b = o.GetComponentInParent<BirdAgent>(); if (b && spot) { spot.inside.Remove(b); b.Hidden = false; spot.Rustle(); } }
    }

    /// <summary>Pulses scale to the beat (speakers, buttons, portals).</summary>
    public class Pulser : MonoBehaviour
    {
        public float bpm = 112f, amount = 0.08f;
        Vector3 baseScale;
        void Start() { baseScale = transform.localScale; }
        void Update()
        {
            float beat = (Time.time * bpm / 60f) % 1f;
            transform.localScale = baseScale * (1f + Mathf.Exp(-beat * 6f) * amount);
        }
    }
}
