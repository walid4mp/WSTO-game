using UnityEngine;
using WSTO.Logic;

namespace WSTO
{
    /// <summary>References to the procedurally built parts of a bird, used by the animator.</summary>
    public class BirdRig
    {
        public BirdDefinition def;
        public Transform root, visual, body, head, neck;
        public Transform wingL, wingR, tail, legL, legR, footL, footR;
        public Transform eyeL, eyeR, pupilL, pupilR, lidL, lidR, browL, browR;
        public Transform beakUpper, beakLower, cheekL, cheekR;
        public Transform hatAnchor, eyesAnchor, neckAnchor;
        public float bodyY, headY, height, radius, eyeSize;
        public Vector3 headBase, bodyBase, wingLBase, wingRBase, tailBase, legLBase, legRBase, pupilLBase, pupilRBase;
        public Renderer[] renderers;
    }

    /// <summary>Builds an original stylized bird from a <see cref="BirdDefinition"/> using primitives.</summary>
    public static class BirdBuilder
    {
        public static BirdRig Build(Transform root, BirdDefinition d, string hat, string eyes, string neck)
        {
            var rig = new BirdRig { def = d, root = root };
            Color body = Palette.Hex(d.bodyHex), wing = Palette.Hex(d.wingHex), belly = Palette.Hex(d.bellyHex);
            Color beak = Palette.Hex(d.beakHex), accent = Palette.Hex(d.accentHex), eyeCol = Palette.Hex(d.eyeHex);
            Color legCol = d.species == BirdSpecies.Flamingo ? Palette.Hex("#F2508A") : (d.species == BirdSpecies.Crow ? Palette.Hex("#3A3A48") : Palette.Hex("#F29A38"));

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root, false);
            rig.visual = visual;

            float bw = d.bodyWidth, bh = d.bodyHeight, hs = d.headSize, legLen = d.legLength;
            float bodyY = legLen + bh * 0.42f;
            rig.bodyY = bodyY;

            // Body
            var bodyT = new GameObject("Body").transform;
            bodyT.SetParent(visual, false);
            bodyT.localPosition = new Vector3(0, bodyY, 0);
            rig.body = bodyT; rig.bodyBase = bodyT.localPosition;
            Shapes.Ball("Torso", bodyT, Vector3.zero, new Vector3(0.9f * bw, 0.86f * bh, 0.95f * bw), body);
            Shapes.Ball("Belly", bodyT, new Vector3(0, -0.06f * bh, 0.2f * bw), new Vector3(0.66f * bw, 0.66f * bh, 0.6f * bw), belly);

            // Neck (long for flamingo)
            float neckLen = d.neckLength;
            var neckT = new GameObject("Neck").transform;
            neckT.SetParent(bodyT, false);
            neckT.localPosition = new Vector3(0, bh * 0.3f, 0.12f * bw);
            rig.neck = neckT;
            if (neckLen > 0.01f)
                Shapes.Cyl("NeckTube", neckT, new Vector3(0, neckLen * 0.5f, 0.02f), new Vector3(0.16f, neckLen * 0.5f, 0.16f), body, false, Quaternion.Euler(8, 0, 0));

            // Head
            var headT = new GameObject("Head").transform;
            headT.SetParent(neckT, false);
            headT.localPosition = new Vector3(0, neckLen + hs * 0.32f, 0.05f + neckLen * 0.08f);
            rig.head = headT; rig.headBase = headT.localPosition;
            float hr = hs * 0.5f;
            Shapes.Ball("Skull", headT, Vector3.zero, Vector3.one * hs, body);
            if (d.species == BirdSpecies.Owl || d.species == BirdSpecies.Chick)
                Shapes.Ball("Face", headT, new Vector3(0, -0.02f, hr * 0.42f), new Vector3(hs * 0.82f, hs * 0.7f, hs * 0.4f), belly);
            if (d.species == BirdSpecies.Kingfisher)
                Shapes.Ball("Mask", headT, new Vector3(0, hr * 0.12f, hr * 0.3f), new Vector3(hs * 1.02f, hs * 0.22f, hs * 0.8f), Palette.Hex(d.wingHex));
            if (d.species == BirdSpecies.Toucan)
                Shapes.Ball("Throat", headT, new Vector3(0, -hr * 0.3f, hr * 0.5f), new Vector3(hs * 0.6f, hs * 0.45f, hs * 0.3f), belly);

            // Eyes
            float es = d.eyeSize;
            rig.eyeSize = es;
            for (int side = -1; side <= 1; side += 2)
            {
                var eyeT = new GameObject(side < 0 ? "EyeL" : "EyeR").transform;
                eyeT.SetParent(headT, false);
                eyeT.localPosition = new Vector3(side * hr * 0.46f, hr * 0.22f, hr * 0.78f);
                eyeT.localRotation = Quaternion.Euler(0, side * 18f, 0);
                Shapes.Ball("White", eyeT, Vector3.zero, Vector3.one * es, Color.white);
                var pupil = Shapes.Ball("Pupil", eyeT, new Vector3(0, 0, es * 0.36f), new Vector3(es * 0.52f, es * 0.6f, es * 0.3f), eyeCol).transform;
                Shapes.Ball("Shine", pupil, new Vector3(0.22f, 0.25f, 0.45f), Vector3.one * 0.35f, Color.white);
                var lid = Shapes.Ball("Lid", eyeT, Vector3.zero, Vector3.one * es * 1.08f, body).transform;
                var brow = Shapes.Box("Brow", eyeT, new Vector3(0, es * 0.72f, es * 0.2f), new Vector3(es * 1.0f, es * 0.18f, es * 0.2f), Palette.Darken(body, 0.45f), false).transform;
                if (side < 0) { rig.eyeL = eyeT; rig.pupilL = pupil; rig.lidL = lid; rig.browL = brow; rig.pupilLBase = pupil.localPosition; }
                else { rig.eyeR = eyeT; rig.pupilR = pupil; rig.lidR = lid; rig.browR = brow; rig.pupilRBase = pupil.localPosition; }
                var cheek = Shapes.Ball("Cheek", headT, new Vector3(side * hr * 0.62f, -hr * 0.18f, hr * 0.62f), Vector3.zero, Palette.Pink).transform;
                if (side < 0) rig.cheekL = cheek; else rig.cheekR = cheek;
            }

            // Beak: two cones pointing forward (+z)
            var beakPivot = new GameObject("Beak").transform;
            beakPivot.SetParent(headT, false);
            beakPivot.localPosition = new Vector3(0, -hr * 0.12f, hr * 0.82f);
            float bl = d.beakLength, bwid = d.beakWidth;
            float droop = d.species == BirdSpecies.Flamingo ? 35f : (d.species == BirdSpecies.Parrot ? 22f : (d.species == BirdSpecies.Owl ? 30f : 4f));
            var upper = new GameObject("Upper").transform; upper.SetParent(beakPivot, false);
            Shapes.ConePart("UpperCone", upper, Vector3.zero, new Vector3(bwid, bl, bwid * 0.7f), beak, Quaternion.Euler(90 + droop, 0, 0));
            if (d.species == BirdSpecies.Toucan)
                Shapes.ConePart("BeakStripe", upper, new Vector3(0, 0.01f, 0.01f), new Vector3(bwid * 1.02f, bl * 0.35f, bwid * 0.72f), accent, Quaternion.Euler(90 + droop, 0, 0));
            var lower = new GameObject("Lower").transform; lower.SetParent(beakPivot, false);
            lower.localPosition = new Vector3(0, -bwid * 0.18f, 0);
            Shapes.ConePart("LowerCone", lower, Vector3.zero, new Vector3(bwid * 0.85f, bl * 0.8f, bwid * 0.45f), Palette.Darken(beak, 0.12f), Quaternion.Euler(90 + droop + 8f, 0, 0));
            rig.beakUpper = upper; rig.beakLower = lower;

            // Crest
            BuildCrest(headT, d, hr, accent, body);

            // Wings
            for (int side = -1; side <= 1; side += 2)
            {
                var w = new GameObject(side < 0 ? "WingL" : "WingR").transform;
                w.SetParent(bodyT, false);
                w.localPosition = new Vector3(side * bw * 0.42f, bh * 0.12f, -0.02f);
                Shapes.Ball("Feathers", w, new Vector3(side * 0.05f, -bh * 0.18f, -0.02f), new Vector3(0.14f, bh * 0.55f, bw * 0.5f), wing);
                Shapes.Ball("Tip", w, new Vector3(side * 0.07f, -bh * 0.38f, -0.1f), new Vector3(0.1f, bh * 0.25f, bw * 0.3f), Palette.Darken(wing, 0.2f));
                if (side < 0) { rig.wingL = w; rig.wingLBase = w.localPosition; } else { rig.wingR = w; rig.wingRBase = w.localPosition; }
            }

            // Tail
            var tail = new GameObject("Tail").transform;
            tail.SetParent(bodyT, false);
            tail.localPosition = new Vector3(0, -bh * 0.08f, -bw * 0.42f);
            rig.tail = tail; rig.tailBase = tail.localPosition;
            float tl = d.tailLength;
            for (int i = -1; i <= 1; i++)
                Shapes.Ball("Feather" + i, tail, new Vector3(i * 0.08f, tl * 0.15f, -tl * 0.4f), new Vector3(0.12f, 0.06f, tl), i == 0 ? wing : Palette.Darken(wing, 0.15f))
                    .transform.localRotation = Quaternion.Euler(-25f, i * 18f, 0);

            // Legs
            for (int side = -1; side <= 1; side += 2)
            {
                var leg = new GameObject(side < 0 ? "LegL" : "LegR").transform;
                leg.SetParent(visual, false);
                leg.localPosition = new Vector3(side * bw * 0.18f, legLen + 0.02f, 0);
                Shapes.Cyl("Shin", leg, new Vector3(0, -legLen * 0.5f, 0), new Vector3(0.06f, legLen * 0.5f, 0.06f), legCol, false);
                var foot = new GameObject("Foot").transform;
                foot.SetParent(leg, false);
                foot.localPosition = new Vector3(0, -legLen, 0.06f);
                for (int toe = -1; toe <= 1; toe++)
                    Shapes.Ball("Toe", foot, new Vector3(toe * 0.06f, 0.015f, 0.05f), new Vector3(0.06f, 0.04f, 0.18f), legCol).transform.localRotation = Quaternion.Euler(0, toe * 25f, 0);
                if (side < 0) { rig.legL = leg; rig.footL = foot; rig.legLBase = leg.localPosition; }
                else { rig.legR = leg; rig.footR = foot; rig.legRBase = leg.localPosition; }
            }

            // Accessory anchors
            rig.hatAnchor = Anchor("HatAnchor", headT, new Vector3(0, hr * 0.82f, -0.02f));
            rig.eyesAnchor = Anchor("EyesAnchor", headT, new Vector3(0, hr * 0.22f, hr * 0.78f + es * 0.45f));
            rig.neckAnchor = Anchor("NeckAnchor", bodyT, new Vector3(0, bh * 0.3f, 0.12f * bw));

            // Kiro's secret-agent earpiece is part of his identity, not a cosmetic.
            if (d.id == "kiro")
            {
                var ear = Shapes.Ball("Earpiece", headT, new Vector3(hr * 0.92f, 0, 0), Vector3.one * 0.07f, Palette.Gold).transform;
                Shapes.Cyl("Coil", ear, new Vector3(0, -1.2f, -0.3f), new Vector3(0.25f, 1.2f, 0.25f), Palette.Ink, false, Quaternion.Euler(15, 0, 0));
            }

            Accessories.Apply(rig, Pick(hat, d.defaultHat), Pick(eyes, d.defaultEyes), Pick(neck, d.defaultNeck));

            rig.headY = bodyY + bh * 0.3f + neckLen + hs * 0.32f;
            rig.height = rig.headY + hs * 0.5f;
            rig.radius = Mathf.Max(0.36f, bw * 0.45f);
            rig.renderers = visual.GetComponentsInChildren<Renderer>(true);
            return rig;
        }

        static string Pick(string chosen, string def) => string.IsNullOrEmpty(chosen) ? def : chosen;

        static Transform Anchor(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static void BuildCrest(Transform head, BirdDefinition d, float hr, Color accent, Color body)
        {
            switch (d.crest)
            {
                case CrestStyle.Spiky:
                    for (int i = 0; i < 3; i++)
                        Shapes.ConePart("Crest" + i, head, new Vector3(0, hr * 0.8f, -hr * 0.2f - i * 0.08f), new Vector3(0.1f, 0.28f - i * 0.05f, 0.06f), i == 0 ? Palette.Turquoise : Palette.Violet, Quaternion.Euler(-35 - i * 15, 0, 0));
                    break;
                case CrestStyle.Mohawk:
                    for (int i = 0; i < 4; i++)
                        Shapes.ConePart("Crest" + i, head, new Vector3(0, hr * 0.85f, hr * 0.3f - i * 0.12f), new Vector3(0.12f, 0.3f, 0.05f), i % 2 == 0 ? accent : Palette.Hex("#F6C945"), Quaternion.Euler(-10 - i * 12, 0, 0));
                    break;
                case CrestStyle.Tuft:
                    for (int i = -1; i <= 1; i++)
                        Shapes.ConePart("Tuft" + i, head, new Vector3(i * 0.03f, hr * 0.9f, 0), new Vector3(0.05f, 0.18f, 0.05f), body, Quaternion.Euler(0, 0, i * 25f));
                    break;
                case CrestStyle.Ears:
                    for (int s = -1; s <= 1; s += 2)
                        Shapes.ConePart("Ear", head, new Vector3(s * hr * 0.6f, hr * 0.7f, 0), new Vector3(0.14f, 0.26f, 0.08f), Palette.Darken(body, 0.15f), Quaternion.Euler(0, 0, -s * 20f));
                    break;
                case CrestStyle.Single:
                    Shapes.ConePart("Plume", head, new Vector3(0, hr * 0.85f, -hr * 0.1f), new Vector3(0.08f, 0.32f, 0.05f), accent, Quaternion.Euler(-30, 0, 0));
                    break;
            }
        }
    }

    /// <summary>Procedural cosmetic meshes attached to rig anchors.</summary>
    public static class Accessories
    {
        public static void Apply(BirdRig rig, string hat, string eyes, string neck)
        {
            Clear(rig.hatAnchor); Clear(rig.eyesAnchor); Clear(rig.neckAnchor);
            BuildHat(rig, hat);
            BuildEyes(rig, eyes);
            BuildNeck(rig, neck);
        }

        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Object.Destroy(t.GetChild(i).gameObject);
        }

        static Color ColorOf(string id, string fallback)
        {
            var c = Roster.GetCosmetic(id);
            return Palette.Hex(c != null && !string.IsNullOrEmpty(c.colorHex) ? c.colorHex : fallback);
        }

        static void BuildHat(BirdRig rig, string id)
        {
            var a = rig.hatAnchor; float s = rig.def.headSize / 0.62f;
            Color c = ColorOf(id, "#7357C8");
            switch (id)
            {
                case "cap_back":
                    Shapes.Part("Cap", a, Shapes.Hemisphere, Mat.Lit(c), new Vector3(0, -0.12f * s, 0), new Vector3(0.62f, 0.5f, 0.62f) * s);
                    Shapes.Box("Brim", a, new Vector3(0, -0.1f * s, -0.36f * s), new Vector3(0.38f, 0.03f, 0.26f) * s, Palette.Lighten(c, 0.3f), false);
                    break;
                case "nightcap":
                    Shapes.ConePart("Cap", a, new Vector3(0, -0.12f * s, 0), new Vector3(0.6f, 0.55f, 0.6f) * s, c, Quaternion.Euler(-20, 0, 25));
                    Shapes.Ball("Pom", a, new Vector3(0.22f * s, 0.32f * s, -0.18f * s), Vector3.one * 0.13f * s, Color.white);
                    break;
                case "helmet":
                    Shapes.Part("Shell", a, Shapes.Hemisphere, Mat.Lit(c, 0.6f), new Vector3(0, -0.16f * s, 0), new Vector3(0.68f, 0.56f, 0.7f) * s);
                    Shapes.Box("Stripe", a, new Vector3(0, 0.1f * s, 0), new Vector3(0.08f, 0.06f, 0.6f) * s, Palette.Coral, false);
                    break;
                case "headband":
                    Shapes.Part("Band", a, Shapes.Torus, Mat.Lit(c, 0.5f), new Vector3(0, -0.12f * s, 0.02f), new Vector3(1.24f, 0.8f, 1.24f) * s * 0.52f, Quaternion.Euler(-12, 0, 0));
                    break;
                case "hood":
                    Shapes.Part("Hood", a, Shapes.Hemisphere, Mat.Lit(c), new Vector3(0, -0.28f * s, -0.06f * s), new Vector3(0.78f, 0.8f, 0.78f) * s, Quaternion.Euler(-25, 0, 0));
                    break;
                case "party_hat":
                    Shapes.ConePart("Hat", a, new Vector3(0, -0.06f * s, 0), new Vector3(0.32f, 0.45f, 0.32f) * s, c, Quaternion.Euler(0, 0, 10));
                    Shapes.Ball("Pom", a, new Vector3(-0.07f * s, 0.38f * s, 0), Vector3.one * 0.1f * s, Palette.Gold);
                    break;
                case "top_hat":
                    Shapes.Cyl("Crown", a, new Vector3(0, 0.12f * s, 0), new Vector3(0.32f, 0.2f, 0.32f) * s, c, false);
                    Shapes.Cyl("Brim", a, new Vector3(0, -0.06f * s, 0), new Vector3(0.52f, 0.015f, 0.52f) * s, c, false);
                    Shapes.Cyl("Band", a, new Vector3(0, 0.0f, 0), new Vector3(0.33f, 0.04f, 0.33f) * s, Palette.Gold, false);
                    break;
                case "crown":
                    Shapes.Part("Ring", a, Shapes.Torus, Mat.Lit(c, 0.8f, 0.15f), new Vector3(0, -0.02f * s, 0), new Vector3(0.5f, 1.2f, 0.5f) * s);
                    for (int i = 0; i < 5; i++)
                    {
                        float ang = i * Mathf.PI * 2 / 5;
                        Shapes.ConePart("Spike", a, new Vector3(Mathf.Cos(ang) * 0.24f * s, 0.0f, Mathf.Sin(ang) * 0.24f * s), new Vector3(0.1f, 0.18f, 0.1f) * s, c);
                    }
                    break;
            }
        }

        static void BuildEyes(BirdRig rig, string id)
        {
            var a = rig.eyesAnchor; float s = rig.def.headSize / 0.62f;
            float sep = rig.def.headSize * 0.5f * 0.46f;
            Color c = ColorOf(id, "#111111");
            switch (id)
            {
                case "agent_shades":
                    for (int side = -1; side <= 1; side += 2)
                        Shapes.Ball("Lens", a, new Vector3(side * sep, 0, 0), new Vector3(0.21f, 0.14f, 0.06f) * s, c, false).GetComponent<Renderer>().sharedMaterial = Mat.Lit(c, 0.9f);
                    Shapes.Box("Bridge", a, Vector3.zero, new Vector3(sep, 0.025f, 0.03f) * s, Palette.Gold, false);
                    break;
                case "star_shades":
                    for (int side = -1; side <= 1; side += 2)
                        Shapes.Part("Star", a, Shapes.Star, Mat.Lit(c, 0.7f, 0.2f), new Vector3(side * sep, 0, 0), new Vector3(0.26f, 0.26f, 0.2f) * s);
                    break;
                case "heart_shades":
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Shapes.Ball("L", a, new Vector3(side * sep - 0.03f * s, 0.02f * s, 0), new Vector3(0.12f, 0.12f, 0.05f) * s, c);
                        Shapes.Ball("R", a, new Vector3(side * sep + 0.03f * s, 0.02f * s, 0), new Vector3(0.12f, 0.12f, 0.05f) * s, c);
                        Shapes.ConePart("Tip", a, new Vector3(side * sep, -0.01f * s, 0), new Vector3(0.16f, 0.11f, 0.05f) * s, c, Quaternion.Euler(0, 0, 180));
                    }
                    break;
                case "monocle":
                    Shapes.Part("Ring", a, Shapes.Torus, Mat.Lit(c, 0.8f), new Vector3(sep, 0, 0), new Vector3(0.24f, 0.24f, 0.24f) * s, Quaternion.Euler(90, 0, 0));
                    break;
            }
        }

        static void BuildNeck(BirdRig rig, string id)
        {
            var a = rig.neckAnchor; float s = rig.def.bodyWidth;
            Color c = ColorOf(id, "#D9AC55");
            switch (id)
            {
                case "gold_bowtie":
                    Shapes.ConePart("WingL", a, new Vector3(-0.02f, 0, 0.3f * s), new Vector3(0.12f, 0.12f, 0.06f), c, Quaternion.Euler(0, 0, 90));
                    Shapes.ConePart("WingR", a, new Vector3(0.02f, 0, 0.3f * s), new Vector3(0.12f, 0.12f, 0.06f), c, Quaternion.Euler(0, 0, -90));
                    Shapes.Ball("Knot", a, new Vector3(0, 0, 0.31f * s), Vector3.one * 0.06f, Palette.Darken(c, 0.2f));
                    break;
                case "violet_scarf":
                    Shapes.Part("Wrap", a, Shapes.Torus, Mat.Lit(c), Vector3.zero, new Vector3(0.62f, 1.6f, 0.62f) * s);
                    Shapes.Box("Tail", a, new Vector3(0.12f * s, -0.14f, 0.25f * s), new Vector3(0.1f, 0.26f, 0.03f), c, false, Quaternion.Euler(10, 0, 12));
                    break;
                case "medal":
                    Shapes.Part("String", a, Shapes.Torus, Mat.Lit(Palette.Coral), new Vector3(0, -0.02f, 0.02f), new Vector3(0.55f, 0.6f, 0.55f) * s, Quaternion.Euler(30, 0, 0));
                    Shapes.Cyl("Disc", a, new Vector3(0, -0.2f, 0.33f * s), new Vector3(0.14f, 0.015f, 0.14f), c, false, Quaternion.Euler(80, 0, 0));
                    break;
                case "flower_lei":
                    Shapes.Part("Lei", a, Shapes.Torus, Mat.Lit(Palette.Leaf), Vector3.zero, new Vector3(0.62f, 1.2f, 0.62f) * s);
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = i * Mathf.PI * 2 / 8;
                        Shapes.Ball("Flower", a, new Vector3(Mathf.Cos(ang) * 0.31f * s, 0, Mathf.Sin(ang) * 0.31f * s), Vector3.one * 0.09f, i % 2 == 0 ? c : Palette.Gold);
                    }
                    break;
            }
        }
    }
}
