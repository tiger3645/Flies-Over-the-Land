using UnityEngine;

namespace Game.Utils
{
    [CreateAssetMenu(menuName = "FOTL/Color Swap Palette", fileName = "ColorSwapPalette")]
    public class ColorSwapPalette : ScriptableObject
    {
        public Color[] sourceColors;
        public Color[] destinationColors;
    }
}
