using System.Collections.Generic;

namespace WSTO.Logic
{
    public enum BirdSpecies { Kingfisher, Parrot, Owl, Chick, Flamingo, Crow, Toucan }

    public enum CrestStyle { None, Spiky, Tuft, Ears, Single, Mohawk }

    /// <summary>Data-only description of a playable bird. Visuals are generated from this at runtime.</summary>
    public class BirdDefinition
    {
        public string id;
        public string displayName;
        public string titleKey;        // localization key for "The Crazy Secret Bird" etc.
        public string personalityKey;  // localization key for a one line personality description
        public BirdSpecies species;
        public string bodyHex, wingHex, bellyHex, beakHex, accentHex, eyeHex;
        public CrestStyle crest;
        public float bodyWidth = 1f, bodyHeight = 1f, headSize = 0.62f, beakLength = 0.35f, beakWidth = 0.16f;
        public float legLength = 0.28f, neckLength = 0f, tailLength = 0.35f, eyeSize = 0.17f;
        public float idleJitter = 0f;    // nervous birds shake
        public float eyelidRest = 0f;    // sleepy birds keep eyes half closed (0..1)
        public string defaultHat, defaultEyes, defaultNeck;
        public string signatureEmote;
        public int unlockLevel = 1;
        public float voicePitch = 1f;
    }

    public enum CosmeticSlot { Hat, Eyes, Neck }

    public class CosmeticItem
    {
        public string id;
        public string nameKey;
        public CosmeticSlot slot;
        public string colorHex;
        public int unlockLevel = 1;
        public int coinPrice;          // earned soft currency only; no real money
    }

    public class EmoteDefinition
    {
        public string id;
        public string nameKey;
        public int unlockLevel = 1;
        public bool isDance;
    }

    public static class Roster
    {
        public const string DefaultBirdId = "kiro";

        public static readonly List<BirdDefinition> Birds = new List<BirdDefinition>
        {
            new BirdDefinition {
                id = "kiro", displayName = "KIRO", titleKey = "bird.kiro.title", personalityKey = "bird.kiro.desc",
                species = BirdSpecies.Kingfisher, bodyHex = "#252C49", wingHex = "#7357C8", bellyHex = "#39B9AE",
                beakHex = "#D9AC55", accentHex = "#D9AC55", eyeHex = "#1B1F33", crest = CrestStyle.Spiky,
                bodyWidth = 0.95f, bodyHeight = 1.0f, headSize = 0.66f, beakLength = 0.42f, beakWidth = 0.15f,
                legLength = 0.26f, tailLength = 0.4f, eyeSize = 0.18f,
                defaultHat = "none", defaultEyes = "agent_shades", defaultNeck = "gold_bowtie",
                signatureEmote = "agent_roll", voicePitch = 1.05f },
            new BirdDefinition {
                id = "zaza", displayName = "ZAZA", titleKey = "bird.zaza.title", personalityKey = "bird.zaza.desc",
                species = BirdSpecies.Parrot, bodyHex = "#E8473F", wingHex = "#2FAE5B", bellyHex = "#F6C945",
                beakHex = "#2B2B2B", accentHex = "#3A7BE0", eyeHex = "#151515", crest = CrestStyle.Mohawk,
                bodyWidth = 1.0f, bodyHeight = 1.05f, headSize = 0.64f, beakLength = 0.3f, beakWidth = 0.22f,
                legLength = 0.24f, tailLength = 0.6f, eyeSize = 0.17f,
                defaultHat = "cap_back", defaultEyes = "none", defaultNeck = "none",
                signatureEmote = "tail_wiggle", voicePitch = 1.2f },
            new BirdDefinition {
                id = "noumi", displayName = "NOUMI", titleKey = "bird.noumi.title", personalityKey = "bird.noumi.desc",
                species = BirdSpecies.Owl, bodyHex = "#9C8FC9", wingHex = "#6F62A3", bellyHex = "#F3E6D0",
                beakHex = "#E3A84A", accentHex = "#BFD9F5", eyeHex = "#2A2340", crest = CrestStyle.Ears,
                bodyWidth = 1.2f, bodyHeight = 1.05f, headSize = 0.72f, beakLength = 0.14f, beakWidth = 0.14f,
                legLength = 0.18f, tailLength = 0.25f, eyeSize = 0.24f, eyelidRest = 0.55f,
                defaultHat = "nightcap", defaultEyes = "none", defaultNeck = "none",
                signatureEmote = "sleepwalk", voicePitch = 0.8f },
            new BirdDefinition {
                id = "pipo", displayName = "PIPO", titleKey = "bird.pipo.title", personalityKey = "bird.pipo.desc",
                species = BirdSpecies.Chick, bodyHex = "#FFD23F", wingHex = "#F4A62A", bellyHex = "#FFF1B5",
                beakHex = "#F27B2B", accentHex = "#FF7AA8", eyeHex = "#1A1A1A", crest = CrestStyle.Tuft,
                bodyWidth = 0.9f, bodyHeight = 0.9f, headSize = 0.7f, beakLength = 0.16f, beakWidth = 0.14f,
                legLength = 0.22f, tailLength = 0.18f, eyeSize = 0.2f, idleJitter = 1f,
                defaultHat = "helmet", defaultEyes = "none", defaultNeck = "none",
                signatureEmote = "panic_run", voicePitch = 1.45f },
            new BirdDefinition {
                id = "lola", displayName = "LOLA", titleKey = "bird.lola.title", personalityKey = "bird.lola.desc",
                species = BirdSpecies.Flamingo, bodyHex = "#FF7BAC", wingHex = "#F2508A", bellyHex = "#FFC2D8",
                beakHex = "#2D2D2D", accentHex = "#39B9AE", eyeHex = "#2A0F1F", crest = CrestStyle.Single,
                bodyWidth = 0.85f, bodyHeight = 0.95f, headSize = 0.5f, beakLength = 0.3f, beakWidth = 0.12f,
                legLength = 0.6f, neckLength = 0.45f, tailLength = 0.3f, eyeSize = 0.15f,
                defaultHat = "headband", defaultEyes = "star_shades", defaultNeck = "none",
                signatureEmote = "disco_spin", voicePitch = 1.15f },
            new BirdDefinition {
                id = "nox", displayName = "NOX", titleKey = "bird.nox.title", personalityKey = "bird.nox.desc",
                species = BirdSpecies.Crow, bodyHex = "#23232E", wingHex = "#3B2E5E", bellyHex = "#4A4A63",
                beakHex = "#8C8FA6", accentHex = "#B48CFF", eyeHex = "#B48CFF", crest = CrestStyle.Single,
                bodyWidth = 0.95f, bodyHeight = 1.0f, headSize = 0.6f, beakLength = 0.38f, beakWidth = 0.15f,
                legLength = 0.3f, tailLength = 0.5f, eyeSize = 0.15f,
                defaultHat = "hood", defaultEyes = "none", defaultNeck = "violet_scarf",
                signatureEmote = "vanish_pose", voicePitch = 0.9f },
            new BirdDefinition {
                id = "tamtam", displayName = "TAMTAM", titleKey = "bird.tamtam.title", personalityKey = "bird.tamtam.desc",
                species = BirdSpecies.Toucan, bodyHex = "#1E1E26", wingHex = "#2B2B38", bellyHex = "#FFF4D6",
                beakHex = "#FF8A1F", accentHex = "#7CD65C", eyeHex = "#2FA8E0", crest = CrestStyle.None,
                bodyWidth = 1.0f, bodyHeight = 1.0f, headSize = 0.6f, beakLength = 0.6f, beakWidth = 0.24f,
                legLength = 0.24f, tailLength = 0.45f, eyeSize = 0.15f,
                defaultHat = "party_hat", defaultEyes = "none", defaultNeck = "none",
                signatureEmote = "beak_drum", unlockLevel = 5, voicePitch = 0.95f },
        };

        public static readonly List<CosmeticItem> Cosmetics = new List<CosmeticItem>
        {
            new CosmeticItem { id = "none",        nameKey = "cos.none",        slot = CosmeticSlot.Hat },
            new CosmeticItem { id = "cap_back",    nameKey = "cos.cap_back",    slot = CosmeticSlot.Hat,  colorHex = "#3A7BE0" },
            new CosmeticItem { id = "nightcap",    nameKey = "cos.nightcap",    slot = CosmeticSlot.Hat,  colorHex = "#5C7BD9" },
            new CosmeticItem { id = "helmet",      nameKey = "cos.helmet",      slot = CosmeticSlot.Hat,  colorHex = "#F2F2F2" },
            new CosmeticItem { id = "headband",    nameKey = "cos.headband",    slot = CosmeticSlot.Hat,  colorHex = "#39B9AE" },
            new CosmeticItem { id = "hood",        nameKey = "cos.hood",        slot = CosmeticSlot.Hat,  colorHex = "#2A2238" },
            new CosmeticItem { id = "party_hat",   nameKey = "cos.party_hat",   slot = CosmeticSlot.Hat,  colorHex = "#7357C8", unlockLevel = 2 },
            new CosmeticItem { id = "top_hat",     nameKey = "cos.top_hat",     slot = CosmeticSlot.Hat,  colorHex = "#252C49", unlockLevel = 4, coinPrice = 120 },
            new CosmeticItem { id = "crown",       nameKey = "cos.crown",       slot = CosmeticSlot.Hat,  colorHex = "#D9AC55", unlockLevel = 10, coinPrice = 500 },
            new CosmeticItem { id = "none_eyes",   nameKey = "cos.none",        slot = CosmeticSlot.Eyes },
            new CosmeticItem { id = "agent_shades",nameKey = "cos.agent_shades",slot = CosmeticSlot.Eyes, colorHex = "#111111" },
            new CosmeticItem { id = "star_shades", nameKey = "cos.star_shades", slot = CosmeticSlot.Eyes, colorHex = "#FFD23F" },
            new CosmeticItem { id = "heart_shades",nameKey = "cos.heart_shades",slot = CosmeticSlot.Eyes, colorHex = "#FF4F7B", unlockLevel = 3, coinPrice = 80 },
            new CosmeticItem { id = "monocle",     nameKey = "cos.monocle",     slot = CosmeticSlot.Eyes, colorHex = "#D9AC55", unlockLevel = 6, coinPrice = 150 },
            new CosmeticItem { id = "none_neck",   nameKey = "cos.none",        slot = CosmeticSlot.Neck },
            new CosmeticItem { id = "gold_bowtie", nameKey = "cos.gold_bowtie", slot = CosmeticSlot.Neck, colorHex = "#D9AC55" },
            new CosmeticItem { id = "violet_scarf",nameKey = "cos.violet_scarf",slot = CosmeticSlot.Neck, colorHex = "#7357C8" },
            new CosmeticItem { id = "medal",       nameKey = "cos.medal",       slot = CosmeticSlot.Neck, colorHex = "#D9AC55", unlockLevel = 5, coinPrice = 100 },
            new CosmeticItem { id = "flower_lei",  nameKey = "cos.flower_lei",  slot = CosmeticSlot.Neck, colorHex = "#FF7BAC", unlockLevel = 2, coinPrice = 60 },
        };

        public static readonly List<EmoteDefinition> Emotes = new List<EmoteDefinition>
        {
            new EmoteDefinition { id = "wave",        nameKey = "emote.wave" },
            new EmoteDefinition { id = "laugh",       nameKey = "emote.laugh" },
            new EmoteDefinition { id = "cry",         nameKey = "emote.cry" },
            new EmoteDefinition { id = "angry",       nameKey = "emote.angry" },
            new EmoteDefinition { id = "surprised",   nameKey = "emote.surprised" },
            new EmoteDefinition { id = "dance_waddle",nameKey = "emote.dance_waddle", isDance = true },
            new EmoteDefinition { id = "dance_spin",  nameKey = "emote.dance_spin",   isDance = true },
            new EmoteDefinition { id = "dance_flap",  nameKey = "emote.dance_flap",   isDance = true, unlockLevel = 2 },
            new EmoteDefinition { id = "dance_hop",   nameKey = "emote.dance_hop",    isDance = true, unlockLevel = 4 },
            new EmoteDefinition { id = "victory",     nameKey = "emote.victory",      unlockLevel = 3 },
        };

        public static BirdDefinition GetBird(string id)
        {
            foreach (var b in Birds) if (b.id == id) return b;
            return Birds[0];
        }

        public static CosmeticItem GetCosmetic(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var c in Cosmetics) if (c.id == id) return c;
            return null;
        }

        public static EmoteDefinition GetEmote(string id)
        {
            foreach (var e in Emotes) if (e.id == id) return e;
            return null;
        }
    }
}
