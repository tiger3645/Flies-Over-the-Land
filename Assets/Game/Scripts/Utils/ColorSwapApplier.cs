using UnityEngine;

namespace Game.Utils
{
    public class ColorSwapApplier : MonoBehaviour
    {
        const int PaletteWidth = 256;

        [SerializeField] SpriteRenderer targetRenderer;
        [SerializeField] ColorSwapPalette initialPalette;

        Texture2D paletteTexture;
        Color[] paletteData;
        Material instancedMaterial;

        void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponent<SpriteRenderer>();
            InitTexture();
            if (initialPalette != null) ApplyPalette(initialPalette);
        }

        void OnDestroy()
        {
            if (paletteTexture != null) Destroy(paletteTexture);
            if (instancedMaterial != null) Destroy(instancedMaterial);
        }

        void InitTexture()
        {
            paletteTexture = new Texture2D(PaletteWidth, 1, TextureFormat.RGBA32, false, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            paletteData = new Color[PaletteWidth];
            for (int i = 0; i < PaletteWidth; i++) paletteData[i] = new Color(0, 0, 0, 0);
            paletteTexture.SetPixels(paletteData);
            paletteTexture.Apply();

            instancedMaterial = new Material(targetRenderer.sharedMaterial);
            instancedMaterial.SetTexture("_SwapTex", paletteTexture);
            targetRenderer.material = instancedMaterial;
        }

        public void ApplyPalette(ColorSwapPalette palette)
        {
            if (palette == null || palette.sourceColors == null || palette.destinationColors == null) return;
            int count = Mathf.Min(palette.sourceColors.Length, palette.destinationColors.Length);
            for (int i = 0; i < count; i++)
            {
                int index = ColorToIndex(palette.sourceColors[i]);
                paletteData[index] = palette.destinationColors[i];
            }
            paletteTexture.SetPixels(paletteData);
            paletteTexture.Apply();
        }

        public void ResetAll()
        {
            for (int i = 0; i < PaletteWidth; i++) paletteData[i] = new Color(0, 0, 0, 0);
            paletteTexture.SetPixels(paletteData);
            paletteTexture.Apply();
        }

        public void TintAll(Color tint)
        {
            for (int i = 0; i < PaletteWidth; i++) paletteData[i] = tint;
            paletteTexture.SetPixels(paletteData);
            paletteTexture.Apply();
        }

        static int ColorToIndex(Color source) => Mathf.Clamp(Mathf.RoundToInt(source.r * 255f), 0, PaletteWidth - 1);
    }
}
