using UnityEngine;
using static Vessels.Editor.PrototypeAssetUtility;

namespace Vessels.Editor
{
    /// <summary>Placeholder materials for the prototype frigate. Room floors double as signage.</summary>
    internal sealed class FrigateMaterials
    {
        private const float Matte = 0.2f;
        private const float Satin = 0.4f;

        public Material Hull { get; private set; }
        public Material Deck { get; private set; }
        public Material Rail { get; private set; }
        public Material Bulkhead { get; private set; }
        public Material Superstructure { get; private set; }
        public Material Machinery { get; private set; }
        public Material Console { get; private set; }
        public Material Lever { get; private set; }
        public Material Dial { get; private set; }
        public Material Bridge { get; private set; }
        public Material RadioRoom { get; private set; }
        public Material Hall { get; private set; }
        public Material EngineRoom { get; private set; }
        public Material Magazine { get; private set; }

        public static FrigateMaterials CreateOrUpdate(string folder)
        {
            return new FrigateMaterials
            {
                Hull = LitMaterial(folder, "Hull", new Color(0.35f, 0.38f, 0.42f), Satin),
                Deck = LitMaterial(folder, "Deck", new Color(0.25f, 0.27f, 0.28f), Matte),
                Rail = LitMaterial(folder, "Rail", new Color(0.55f, 0.57f, 0.6f), Satin),
                Bulkhead = LitMaterial(folder, "Bulkhead", new Color(0.7f, 0.72f, 0.72f), Matte),
                Superstructure = LitMaterial(folder, "Superstructure", new Color(0.75f, 0.77f, 0.78f), Satin),
                Machinery = LitMaterial(folder, "Machinery", new Color(0.3f, 0.32f, 0.3f), Satin),
                Console = LitMaterial(folder, "Console", new Color(0.15f, 0.17f, 0.2f), Satin),
                Lever = LitMaterial(folder, "Lever", new Color(0.85f, 0.15f, 0.1f), Satin),
                Dial = LitMaterial(folder, "Dial", new Color(0.95f, 0.95f, 0.92f), Matte),
                Bridge = LitMaterial(folder, "FloorBridge", new Color(0.2f, 0.4f, 0.85f), Matte),
                RadioRoom = LitMaterial(folder, "FloorRadioRoom", new Color(0.2f, 0.7f, 0.35f), Matte),
                Hall = LitMaterial(folder, "FloorHall", new Color(0.45f, 0.45f, 0.45f), Matte),
                EngineRoom = LitMaterial(folder, "FloorEngineRoom", new Color(0.9f, 0.45f, 0.1f), Matte),
                Magazine = LitMaterial(folder, "FloorMagazine", new Color(0.9f, 0.75f, 0.1f), Matte),
            };
        }
    }
}
