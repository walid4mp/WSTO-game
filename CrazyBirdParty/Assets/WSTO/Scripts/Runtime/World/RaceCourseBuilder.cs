using System.Collections.Generic;
using UnityEngine;

namespace WSTO
{
    public enum WaypointKind { Run, Platform, Bounce }

    public class Waypoint
    {
        public Vector3 pos;
        public WaypointKind kind;
        public Transform platform;   // for moving platforms
        public float waitZ;          // edge of the current surface before a moving platform
        public float lateral = 3f;   // how much bots may spread sideways
        public int retryIndex = -1;  // where to restart if the bot falls below this waypoint
    }

    public class RaceCheckpoint
    {
        public Vector3 respawn;
        public int waypointIndex;
        public TriggerZone zone;
    }

    public class RaceTrack
    {
        public readonly List<Waypoint> waypoints = new List<Waypoint>();
        public readonly List<RaceCheckpoint> checkpoints = new List<RaceCheckpoint>();
        public readonly List<Vector3> spawns = new List<Vector3>();
        public TriggerZone finish;
        public Vector3 finishPoint;
        public Vector3 podium;
        public float killY = -3f;
        public float Length => finishPoint.z;
    }

    /// <summary>
    /// Builds the Crazy Island obstacle course: sweeper plaza, moving platforms, bouncy mushrooms,
    /// falling tiles, pendulum alley with foam cannons, and the banana slide to the finish.
    /// </summary>
    public static class RaceCourseBuilder
    {
        static readonly Color Grass = Palette.Hex("#7CD65C");
        static readonly Color Dirt = Palette.Hex("#C98F5A");
        static readonly Color Candy = Palette.Hex("#FF7BAC");
        static readonly Color Lilac = Palette.Hex("#B9A6F2");

        public static RaceTrack Build(Transform root)
        {
            var track = new RaceTrack();
            var stat = new GameObject("Static").transform; stat.SetParent(root, false);
            var dyn = new GameObject("Dynamic").transform; dyn.SetParent(root, false);

            EnvironmentKit.BuildBase(root);
            EnvironmentKit.DistantIslands(stat, new Vector3(0, 0, 120), 210f, 9, 3);
            EnvironmentKit.Clouds(stat, new Vector3(0, 0, 120), 180f, 10, 5);

            // ---- Start
            EnvironmentKit.Platform(stat, "Start", new Vector3(0, -0.5f, 0), new Vector3(18, 1, 16), Grass, Dirt);
            EnvironmentKit.Arch(stat, new Vector3(0, 0, 7), 10f, Palette.Violet, Palette.Gold);
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 4; c++)
                    track.spawns.Add(new Vector3(-5.25f + c * 3.5f, 0.1f, -3f - r * 3f));
            track.checkpoints.Add(new RaceCheckpoint { respawn = new Vector3(0, 0.2f, -2f), waypointIndex = 0 });
            for (int i = 0; i < 3; i++) EnvironmentKit.PalmTree(stat, new Vector3(-8f, 0, -6 + i * 5), 0.9f);
            for (int i = 0; i < 3; i++) EnvironmentKit.PalmTree(stat, new Vector3(8f, 0, -6 + i * 5), 0.9f);
            EnvironmentKit.Balloon(dyn, new Vector3(-6, 6, 6), Palette.Violet);
            EnvironmentKit.Balloon(dyn, new Vector3(6, 6.5f, 6), Palette.Turquoise);

            AddWp(track, new Vector3(0, 0, 10), 2f);

            // ---- Section 1: Sweeper plaza
            EnvironmentKit.Platform(stat, "Bridge1", new Vector3(0, -0.5f, 10.5f), new Vector3(6, 1, 5), Lilac, Palette.Violet);
            EnvironmentKit.Disc(stat, "Plaza", new Vector3(0, -0.5f, 26), 13f, 1f, Grass, Palette.Turquoise);
            Shapes.Cyl("Pillar", stat, new Vector3(0, 1.5f, 26), new Vector3(2.4f, 1.5f, 2.4f), Palette.Gold, true);
            Sweeper(dyn, new Vector3(0, 0.65f, 26), 12.5f, 72f, 0f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f;
                var p = new Vector3(0, 0, 26) + Quaternion.Euler(0, a, 0) * Vector3.forward * 9f;
                BumperPost(dyn, p);
            }
            AddWp(track, new Vector3(-6, 0, 20), 2f);
            AddWp(track, new Vector3(-6, 0, 32), 2f);
            AddWp(track, new Vector3(0, 0, 41), 2f);
            EnvironmentKit.Platform(stat, "Bridge2", new Vector3(0, -0.5f, 42), new Vector3(6, 1, 7), Lilac, Palette.Violet);

            // ---- Section 2: Moving platforms over the sea
            EnvironmentKit.Platform(stat, "LaunchPad", new Vector3(0, -0.5f, 47.5f), new Vector3(10, 1, 4), Grass, Dirt);
            AddCheckpoint(track, root, new Vector3(0, 0.2f, 46.5f), new Vector3(10, 4, 2));
            float edge = 49.5f;
            float[] zs = { 53f, 59.5f, 66f, 72.5f };
            for (int i = 0; i < zs.Length; i++)
            {
                var plat = EnvironmentKit.Platform(dyn, "Mover" + i, new Vector3(0, -0.5f, zs[i]), new Vector3(4.5f, 1, 4.5f), i % 2 == 0 ? Candy : Palette.Turquoise, Palette.Violet);
                var mp = plat.AddComponent<MovingPlatform>();
                mp.pointA = new Vector3(-5f, -0.5f, zs[i]); mp.pointB = new Vector3(5f, -0.5f, zs[i]);
                mp.period = 3.6f + i * 0.5f; mp.phase = i * 0.27f;
                track.waypoints.Add(new Waypoint { pos = new Vector3(0, 0, zs[i]), kind = WaypointKind.Platform, platform = plat.transform, waitZ = edge, lateral = 0f });
                edge = zs[i] + 2.25f;
            }
            EnvironmentKit.Platform(stat, "Landing2", new Vector3(0, -0.5f, 81f), new Vector3(12, 1, 8), Grass, Dirt);
            track.waypoints.Add(new Waypoint { pos = new Vector3(0, 0, 79f), kind = WaypointKind.Platform, platform = null, waitZ = edge, lateral = 0f });
            AddCheckpoint(track, root, new Vector3(0, 0.2f, 80f), new Vector3(12, 4, 2));

            // ---- Section 3: Bouncy mushrooms up to the cliff (stairs on the right as a slow safe path)
            EnvironmentKit.Platform(stat, "MushroomFloor", new Vector3(0, -0.5f, 102f), new Vector3(18, 1, 34), Grass, Dirt);
            EnvironmentKit.Platform(stat, "Cliff", new Vector3(0, 6f, 118f), new Vector3(18, 4, 18), Grass, Dirt);
            int retry = track.waypoints.Count;
            AddWp(track, new Vector3(0, 0, 88f), 1f);
            Mushroom(stat, new Vector3(0, 0.6f, 93f), 2.0f, 12.5f, Palette.Coral);
            Mushroom(stat, new Vector3(0, 3.0f, 99f), 1.8f, 13.5f, Palette.Violet);
            Mushroom(stat, new Vector3(0, 5.6f, 104.5f), 1.8f, 13.5f, Palette.Turquoise);
            track.waypoints.Add(new Waypoint { pos = new Vector3(0, 0.6f, 93f), kind = WaypointKind.Bounce, lateral = 0f, retryIndex = retry });
            track.waypoints.Add(new Waypoint { pos = new Vector3(0, 3.0f, 99f), kind = WaypointKind.Bounce, lateral = 0f, retryIndex = retry });
            track.waypoints.Add(new Waypoint { pos = new Vector3(0, 5.6f, 104.5f), kind = WaypointKind.Bounce, lateral = 0f, retryIndex = retry });
            track.waypoints.Add(new Waypoint { pos = new Vector3(0, 8f, 112f), kind = WaypointKind.Run, lateral = 2f, retryIndex = retry });
            for (int i = 0; i < 9; i++) // safety stairs
                {
                float top = 0.9f * (i + 1);
                Shapes.Box("Step" + i, stat, new Vector3(7f, top * 0.5f, 90f + i * 2.2f), new Vector3(3.5f, top, 2.2f), i % 2 == 0 ? Palette.Cloud : Lilac, true);
            }
            AddCheckpoint(track, root, new Vector3(0, 8.2f, 114f), new Vector3(18, 4, 2));

            // ---- Section 4: Falling tiles
            for (int row = 0; row < 6; row++)
                for (int col = 0; col < 4; col++)
                {
                    var tile = new GameObject("Tile" + row + "_" + col);
                    tile.transform.SetParent(dyn, false);
                    tile.transform.position = new Vector3(-6 + col * 4, 7.6f, 129.5f + row * 4f);
                    var vis = Shapes.Box("Top", tile.transform, Vector3.zero, new Vector3(3.6f, 0.8f, 3.6f), (row + col) % 2 == 0 ? Palette.Gold : Palette.Cloud, true);
                    vis.transform.localPosition = Vector3.zero;
                    tile.AddComponent<FallingTile>();
                }
            AddWp(track, new Vector3(0, 8, 133f), 4f);
            AddWp(track, new Vector3(0, 8, 145f), 4f);
            EnvironmentKit.Platform(stat, "TilesEnd", new Vector3(0, 7.5f, 156.5f), new Vector3(16, 1, 9), Grass, Dirt);
            AddCheckpoint(track, root, new Vector3(0, 8.2f, 156f), new Vector3(16, 4, 2));
            AddWp(track, new Vector3(0, 8, 158f), 2f);

            // ---- Section 5: Pendulum alley with foam cannons
            EnvironmentKit.Platform(stat, "Alley", new Vector3(0, 7.5f, 180.5f), new Vector3(7, 1, 39), Lilac, Palette.Violet);
            float[] pz = { 167f, 175f, 183f, 191f };
            for (int i = 0; i < pz.Length; i++) PendulumHammer(dyn, stat, new Vector3(0, 16.5f, pz[i]), 7f, i * 0.25f, i % 2 == 0 ? Palette.Coral : Palette.Turquoise);
            CannonTower(stat, dyn, new Vector3(-12, 7f, 171f), Quaternion.Euler(0, 90, 0), 0f);
            CannonTower(stat, dyn, new Vector3(12, 7f, 187f), Quaternion.Euler(0, -90, 0), 0.5f);
            AddWp(track, new Vector3(0, 8, 171f), 1.5f);
            AddWp(track, new Vector3(0, 8, 187f), 1.5f);
            AddCheckpoint(track, root, new Vector3(0, 8.2f, 196f), new Vector3(7, 4, 2));
            AddWp(track, new Vector3(0, 8, 199f), 1.5f);

            // ---- Section 6: Banana slide
            float slope = Mathf.Atan2(8f, 32f) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(slope, 0, 0);
            Vector3 mid = new Vector3(0, 4f, 216f);
            var ramp = Shapes.Box("Slide", stat, mid - rot * Vector3.up * 0.5f, new Vector3(9f, 1f, 33.2f), Palette.Turquoise, true, rot);
            var slip = ramp.AddComponent<SurfaceTraits>(); slip.friction = 0.25f; slip.push = new Vector3(0, 0, 2f);
            for (int s = 0; s < 2; s++) Shapes.Box("Rail", stat, mid - rot * Vector3.up * 0.5f + new Vector3(s == 0 ? -4.8f : 4.8f, 0.6f, 0), new Vector3(0.5f, 1.6f, 33.2f), Palette.Gold, true, rot);
            for (int i = 0; i < 6; i++)
            {
                float z = 205f + i * 4.5f;
                float y = 8f - (z - 200f) * 0.25f;
                Banana(dyn, new Vector3((i % 3 - 1) * 2.6f, y + 0.1f, z));
            }
            var spinA = Spinner(dyn, new Vector3(0, 5.2f, 211f), 6.5f, 90f, Palette.Coral);
            var spinB = Spinner(dyn, new Vector3(0, 2.4f, 222f), 6.5f, -110f, Palette.Violet);
            AddWp(track, new Vector3(0, 4, 216f), 2.5f);
            AddWp(track, new Vector3(0, 0, 234f), 2.5f);

            // ---- Finish
            EnvironmentKit.Platform(stat, "FinishArea", new Vector3(0, -0.5f, 247f), new Vector3(22, 1, 32), Grass, Dirt);
            EnvironmentKit.Arch(stat, new Vector3(0, 0, 241f), 14f, Palette.Gold, Palette.Violet);
            track.finish = TriggerZone.Make("FinishLine", root, new Vector3(0, 2f, 241f), new Vector3(22, 6, 1.5f));
            track.finishPoint = new Vector3(0, 0, 241f);
            track.podium = new Vector3(0, 0, 252f);
            AddWp(track, new Vector3(0, 0, 246f), 3f);
            Shapes.Cyl("Podium", stat, new Vector3(0, 0.4f, 252f), new Vector3(4f, 0.4f, 4f), Palette.Gold, true);
            var standL = new GameObject("StandL").transform; standL.SetParent(stat, false); standL.localPosition = new Vector3(-13, 0, 238); standL.localRotation = Quaternion.Euler(0, 90, 0);
            var standR = new GameObject("StandR").transform; standR.SetParent(stat, false); standR.localPosition = new Vector3(13, 0, 238); standR.localRotation = Quaternion.Euler(0, -90, 0);
            foreach (var st in new[] { standL, standR })
            {
                for (int row = 0; row < 3; row++)
                {
                    Shapes.Box("Bench", st, new Vector3(0, row * 0.8f + 0.2f, -row * 1.3f), new Vector3(20, 0.4f + row * 0.8f, 1.3f), row % 2 == 0 ? Palette.Violet : Palette.Midnight, true).transform.localPosition = new Vector3(0, (0.4f + row * 0.8f) / 2f, -row * 1.3f);
                    EnvironmentKit.Crowd(st, new Vector3(-9f, 0.4f + row * 0.8f, -row * 1.3f), new Vector3(1.6f, 0, 0), 12, row * 13 + (st == standL ? 1 : 2));
                }
            }
            for (int i = 0; i < 6; i++) EnvironmentKit.Balloon(dyn, new Vector3(-10 + i * 4, 9f + (i % 2), 243f), i % 2 == 0 ? Palette.Gold : Palette.Pink);
            EnvironmentKit.Flag(stat, new Vector3(-10, 0, 255), Palette.Turquoise);
            EnvironmentKit.Flag(stat, new Vector3(10, 0, 255), Palette.Violet);

            StaticBatchingUtility.Combine(stat.gameObject);
            return track;
        }

        static void AddWp(RaceTrack t, Vector3 p, float lateral) => t.waypoints.Add(new Waypoint { pos = p, kind = WaypointKind.Run, lateral = lateral });

        static void AddCheckpoint(RaceTrack t, Transform root, Vector3 respawn, Vector3 size)
        {
            var zone = TriggerZone.Make("Checkpoint" + t.checkpoints.Count, root, respawn + Vector3.up * 1.5f, size, t.checkpoints.Count);
            t.checkpoints.Add(new RaceCheckpoint { respawn = respawn, waypointIndex = t.waypoints.Count, zone = zone });
            // visual: glowing gate posts
            float half = size.x * 0.5f;
            Shapes.Cyl("CPPostL", root, respawn + new Vector3(-half, 1.5f, 0), new Vector3(0.35f, 1.5f, 0.35f), Palette.Turquoise, false);
            Shapes.Cyl("CPPostR", root, respawn + new Vector3(half, 1.5f, 0), new Vector3(0.35f, 1.5f, 0.35f), Palette.Turquoise, false);
            Shapes.Ball("CPOrbL", root, respawn + new Vector3(-half, 3.3f, 0), Vector3.one * 0.6f, Palette.Gold).GetComponent<Renderer>().sharedMaterial = Mat.Lit(Palette.Gold, 0.8f, 0.6f);
            Shapes.Ball("CPOrbR", root, respawn + new Vector3(half, 3.3f, 0), Vector3.one * 0.6f, Palette.Gold).GetComponent<Renderer>().sharedMaterial = Mat.Lit(Palette.Gold, 0.8f, 0.6f);
        }

        static void Sweeper(Transform parent, Vector3 center, float halfLength, float speed, float phase)
        {
            var root = new GameObject("Sweeper");
            root.transform.SetParent(parent, false);
            root.transform.position = center;
            root.transform.rotation = Quaternion.Euler(0, phase, 0);
            var arm = Shapes.Box("Arm", root.transform, Vector3.zero, new Vector3(halfLength * 2f, 0.7f, 0.7f), Palette.Coral, true);
            Shapes.Ball("PadL", root.transform, new Vector3(-halfLength, 0, 0), Vector3.one * 1.1f, Palette.Gold, true);
            Shapes.Ball("PadR", root.transform, new Vector3(halfLength, 0, 0), Vector3.one * 1.1f, Palette.Gold, true);
            for (int i = -3; i <= 3; i++) if (i != 0) Shapes.Box("Stripe", arm.transform, new Vector3(i / 7f, 0, 0), new Vector3(0.04f, 1.02f, 1.02f), Color.white, false);
            var r = root.AddComponent<Rotator>(); r.axis = Vector3.up; r.degreesPerSecond = speed;
            var b = root.AddComponent<Bumper>(); b.force = 9f; b.upForce = 6f; b.tumble = 0.9f;
        }

        static void BumperPost(Transform parent, Vector3 pos)
        {
            var post = Shapes.Cyl("BumperPost", parent, pos + Vector3.up * 0.8f, new Vector3(1.4f, 0.8f, 1.4f), Palette.Pink, true);
            Shapes.Cyl("Ring", post.transform, new Vector3(0, 0.6f, 0), new Vector3(1.1f, 0.2f, 1.1f), Color.white, false);
            Kinematic.Make(post);
            var b = post.AddComponent<Bumper>(); b.force = 10f; b.upForce = 5f; b.tumble = 0.5f; b.useSurfaceVelocity = false;
            var bob = post.AddComponent<Bobber>(); bob.amplitude = 0f; bob.spin = 40f;
        }

        static void Mushroom(Transform parent, Vector3 capTop, float radius, float bounce, Color c)
        {
            float stemH = Mathf.Max(0.3f, capTop.y - 0.3f);
            if (capTop.y > 0.7f) Shapes.Cyl("Stem", parent, new Vector3(capTop.x, stemH * 0.5f, capTop.z), new Vector3(0.9f, stemH * 0.5f, 0.9f), Palette.Cloud, true);
            var cap = Shapes.Cyl("Cap", parent, capTop + Vector3.down * 0.3f, new Vector3(radius * 2f, 0.3f, radius * 2f), c, true);
            Shapes.Part("Lip", cap.transform, Shapes.Torus, Mat.Lit(Palette.Lighten(c, 0.3f), 0.5f), Vector3.zero, new Vector3(1.05f, 2.5f, 1.05f));
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                Shapes.Ball("Spot", cap.transform, new Vector3(Mathf.Cos(a) * 0.3f, 0.9f, Mathf.Sin(a) * 0.3f), new Vector3(0.12f, 0.3f, 0.12f), Color.white);
            }
            var tr = cap.AddComponent<SurfaceTraits>(); tr.bounce = bounce;
        }

        static void PendulumHammer(Transform dyn, Transform stat, Vector3 pivot, float length, float phase, Color c)
        {
            Shapes.Box("Gantry", stat, pivot + Vector3.up * 0.4f, new Vector3(9f, 0.6f, 0.8f), Palette.Midnight, false);
            Shapes.Cyl("LegL", stat, new Vector3(-4.5f, (pivot.y + 7.5f) * 0.5f, pivot.z), new Vector3(0.5f, (pivot.y - 7.5f) * 0.5f + 0.4f, 0.5f), Palette.Midnight, false);
            Shapes.Cyl("LegR", stat, new Vector3(4.5f, (pivot.y + 7.5f) * 0.5f, pivot.z), new Vector3(0.5f, (pivot.y - 7.5f) * 0.5f + 0.4f, 0.5f), Palette.Midnight, false);
            var root = new GameObject("Pendulum");
            root.transform.SetParent(dyn, false);
            root.transform.position = pivot;
            Shapes.Cyl("Rope", root.transform, new Vector3(0, -length * 0.5f, 0), new Vector3(0.15f, length * 0.5f, 0.15f), Palette.Cloud, false);
            var head = Shapes.Cyl("Hammer", root.transform, new Vector3(0, -length, 0), new Vector3(1.6f, 1.2f, 1.6f), c, true, Quaternion.Euler(90, 0, 0));
            Shapes.Cyl("CapA", head.transform, new Vector3(0, 1.02f, 0), new Vector3(1.04f, 0.05f, 1.04f), Color.white, false);
            Shapes.Cyl("CapB", head.transform, new Vector3(0, -1.02f, 0), new Vector3(1.04f, 0.05f, 1.04f), Color.white, false);
            var p = root.AddComponent<Pendulum>(); p.amplitude = 65f; p.period = 2.8f; p.phase = phase; p.axis = Vector3.forward;
            var b = root.AddComponent<Bumper>(); b.force = 12f; b.upForce = 7f; b.tumble = 1.1f;
        }

        static void CannonTower(Transform stat, Transform dyn, Vector3 pos, Quaternion facing, float phase)
        {
            Shapes.Cyl("Tower", stat, pos + Vector3.down * 4f, new Vector3(2.5f, 5f, 2.5f), Palette.Violet, true);
            var barrel = Shapes.Cyl("Barrel", dyn, pos + Vector3.up * 1.6f, new Vector3(1.2f, 1.1f, 1.2f), Palette.Midnight, false, facing * Quaternion.Euler(90, 0, 0));
            var muzzle = new GameObject("Muzzle");
            muzzle.transform.SetParent(dyn, false);
            muzzle.transform.position = pos + Vector3.up * 1.6f;
            muzzle.transform.rotation = facing;
            var cn = muzzle.AddComponent<Cannon>(); cn.interval = 2.4f; cn.speed = 14f; cn.phase = phase;
        }

        static void Banana(Transform parent, Vector3 pos)
        {
            var b = Shapes.Ball("Banana", parent, pos, new Vector3(0.9f, 0.18f, 0.35f), Palette.Hex("#FFE14D"));
            b.transform.rotation = Quaternion.Euler(0, Random.Range(0, 180f), 0);
            var col = b.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(1.4f, 4f, 2.2f);
            b.AddComponent<BananaPeel>().consumable = false;
        }

        static GameObject Spinner(Transform parent, Vector3 pos, float halfLength, float speed, Color c)
        {
            var root = new GameObject("Spinner");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            Shapes.Cyl("Hub", root.transform, Vector3.zero, new Vector3(1f, 0.9f, 1f), Palette.Gold, true);
            Shapes.Box("Bar", root.transform, new Vector3(0, 0.6f, 0), new Vector3(halfLength * 2f, 0.6f, 0.6f), c, true);
            var r = root.AddComponent<Rotator>(); r.axis = Vector3.up; r.degreesPerSecond = speed;
            var b = root.AddComponent<Bumper>(); b.force = 8f; b.upForce = 5f; b.tumble = 0.7f;
            return root;
        }
    }

    /// <summary>Slip on it. Classic. Used in races (permanent) and Prank War (consumed).</summary>
    public class BananaPeel : MonoBehaviour
    {
        public bool consumable = true;
        public BirdAgent owner;
        public event System.Action<BananaPeel, BirdAgent> Slipped;
        float armedAt;

        void OnEnable() { armedAt = Time.time + 0.5f; }

        void OnTriggerEnter(Collider other)
        {
            if (Time.time < armedAt) return;
            var bird = other.GetComponentInParent<BirdAgent>();
            if (bird == null || bird == owner || bird.Motor.Tumbling) return;
            Vector3 fwd = bird.Motor.PlanarVelocity.sqrMagnitude > 1f ? bird.Motor.PlanarVelocity.normalized : bird.transform.forward;
            bird.Knock(fwd * 6f + Vector3.up * 7f, 1.2f);
            AudioManager.Play3D(Sfx.Whoosh, transform.position, 1f, 1.3f);
            Slipped?.Invoke(this, bird);
            if (consumable) Destroy(gameObject);
        }
    }
}
