using UnityEngine;

namespace RPSZombie.Rendering
{
    public enum HorrorVisualLayer
    {
        Hands,
        Rival,
        Interactable,
        Environment,
        Hidden
    }

    public static class HorrorVisualLayerNames
    {
        public const string Hands = "Visual_Hands";
        public const string Rival = "Visual_Rival";
        public const string Interactable = "Visual_Interactable";
        public const string Environment = "Visual_Environment";
        public const string Hidden = "Visual_Hidden";

        public static string GetLayerName(HorrorVisualLayer layer)
        {
            switch (layer)
            {
                case HorrorVisualLayer.Hands:
                    return Hands;
                case HorrorVisualLayer.Rival:
                    return Rival;
                case HorrorVisualLayer.Interactable:
                    return Interactable;
                case HorrorVisualLayer.Environment:
                    return Environment;
                case HorrorVisualLayer.Hidden:
                    return Hidden;
                default:
                    return Environment;
            }
        }
    }
}
