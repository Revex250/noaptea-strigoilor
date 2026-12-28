using UnityEngine;

namespace EmpireOfIslands
{
    /// <summary>Townspeople in period dress, and the goods cart. Limb numbers (1 to 4) are animated by the Citizen shader; parts with Cloth = 0 take the colour of the person.</summary>
    public static class CitizenModels
    {
        const int Skin = 0xd9a987, Dark = 0x2a2624, Boot = 0x33261d, Linen = 0xd8cfba, Straw = 0xc4a262, Hair = 0x4a3222;
        static MeshBuilder b;
        static void Limb(int n, float pivot) { b.Limb = n; b.Pivot = pivot; }

        /// <param name="kind">0 gentleman, 1 lady, 2 workman, 3 countrywoman with a basket.</param>
        public static MeshBuilder Person(int kind)
        {
            b = new MeshBuilder(); bool lady = kind == 1 || kind == 3; const float hip = 0.15f, neck = 0.275f;
            if (!lady) foreach (float s in new[] { -1f, 1f }) { Limb(s < 0 ? 1 : 2, hip); b.Cyl(Mat.Cloth, kind == 0 ? 0x4a4640 : 0x6b5a44, s * 0.017f, 0.02f, 0, 0.013f, 0.018f, hip - 0.02f, 6); b.Box(Mat.Plain, Boot, s * 0.017f, 0, 0.007f, 0.022f, 0.022f, 0.044f); }
            Limb(0, 0); b.Cloth = 0;
            if (lady) { b.Cyl(Mat.Cloth, 0xffffff, 0, 0.005f, 0, kind == 1 ? 0.085f : 0.062f, 0.026f, 0.175f, 12); b.Cyl(Mat.Cloth, 0xffffff, 0, 0.175f, 0, 0.026f, 0.037f, 0.09f, 10, 0.75f); }
            else { b.Cyl(Mat.Cloth, 0xffffff, 0, hip - 0.02f, 0, 0.036f, 0.044f, 0.145f, 10, 0.72f); if (kind == 0) b.Cyl(Mat.Cloth, 0xf0f0f0, 0, 0.075f, -0.008f, 0.043f, 0.034f, 0.08f, 10, 0.75f, 0, 0, false); }
            foreach (float s in new[] { -1f, 1f }) { Limb(s < 0 ? 4 : 3, neck - 0.015f); b.Cyl(Mat.Cloth, 0xf4f4f4, s * 0.05f, 0.155f, 0.004f, 0.012f, 0.0155f, 0.105f, 6, 1, 0, s * 5); b.Cloth = 1; b.Ball(Mat.Plain, Skin, s * 0.055f, 0.15f, 0.006f, 0.012f, 0.014f, 0.012f, 6); b.Cloth = 0; }
            Limb(0, 0); b.Cloth = 1; b.Cyl(Mat.Plain, Skin, 0, neck - 0.012f, 0, 0.013f, 0.013f, 0.03f, 6); b.Ball(Mat.Plain, Skin, 0, 0.314f, 0, 0.026f, 0.032f, 0.028f, 9); b.Ball(Mat.Plain, Hair, 0, 0.32f, -0.006f, 0.028f, 0.031f, 0.028f, 8, 0, 0.55f);
            if (kind == 0) { b.Box(Mat.Cloth, Linen, 0, 0.235f, 0.03f, 0.022f, 0.045f, 0.008f); b.Cyl(Mat.Cloth, Dark, 0, 0.333f, 0, 0.045f, 0.043f, 0.007f, 12); b.Cyl(Mat.Cloth, Dark, 0, 0.338f, 0, 0.026f, 0.029f, 0.062f, 12); b.Cyl(Mat.Cloth, 0x7e332b, 0, 0.341f, 0, 0.0275f, 0.0275f, 0.01f, 12); }
            if (kind == 1) { b.Cyl(Mat.Cloth, Linen, 0, 0.322f, -0.006f, 0.05f, 0.03f, 0.018f, 12, 1, -14); b.Cyl(Mat.Cloth, Linen, 0, 0.336f, -0.012f, 0.03f, 0.02f, 0.03f, 10); b.Cyl(Mat.Cloth, Linen, 0, 0.225f, 0, 0.047f, 0.022f, 0.04f, 10, 0.8f); }
            if (kind == 2) { b.Cyl(Mat.Cloth, 0x5a5148, 0, 0.332f, 0.002f, 0.036f, 0.03f, 0.016f, 10); b.Box(Mat.Cloth, 0x5a5148, 0, 0.332f, 0.03f, 0.04f, 0.006f, 0.024f); b.Box(Mat.Cloth, 0x7d6a4c, 0, 0.13f, 0.03f, 0.05f, 0.11f, 0.008f); }
            if (kind == 3) { b.Cyl(Mat.Cloth, Linen, 0, 0.315f, -0.004f, 0.034f, 0.012f, 0.038f, 10); b.Box(Mat.Cloth, Linen, 0, 0.045f, 0.047f, 0.05f, 0.13f, 0.008f, -12); b.Cyl(Mat.Wood, Straw, 0.075f, 0.12f, 0.03f, 0.024f, 0.036f, 0.034f, 10); b.Ball(Mat.Plain, 0xa8503a, 0.07f, 0.156f, 0.03f, 0.013f, 0.012f, 0.013f, 6); b.Ball(Mat.Plain, 0x8a9a44, 0.085f, 0.156f, 0.026f, 0.013f, 0.012f, 0.013f, 6); }
            return b;
        }

        /// <summary>One horse and a two-wheeled cart. The horse walks towards +Z.</summary>
        public static MeshBuilder Cart(bool loaded)
        {
            b = new MeshBuilder(); int coat = 0x6d4a30; b.Ball(Mat.Cloth, coat, 0, 0.24f, 0.36f, 0.062f, 0.068f, 0.15f, 10); b.Cyl(Mat.Cloth, coat, 0, 0.25f, 0.5f, 0.045f, 0.03f, 0.15f, 8, 1.3f, 32); b.Ball(Mat.Cloth, coat, 0, 0.395f, 0.58f, 0.027f, 0.032f, 0.062f, 8); b.Box(Mat.Cloth, Dark, 0, 0.3f, 0.49f, 0.012f, 0.13f, 0.05f, 32); b.Cyl(Mat.Cloth, Dark, 0, 0.13f, 0.205f, 0.008f, 0.02f, 0.14f, 6, 1, -14);
            int n = 1; foreach (float z in new[] { 0.46f, 0.26f }) foreach (float s in new[] { -1f, 1f }) { Limb(n++, 0.2f); b.Cyl(Mat.Cloth, coat, s * 0.036f, 0.02f, z, 0.012f, 0.022f, 0.19f, 6); b.Box(Mat.Plain, Dark, s * 0.036f, 0, z, 0.03f, 0.022f, 0.034f); } Limb(0, 0);
            b.Box(Mat.Wood, 0x8a6a48, 0, 0.17f, -0.03f, 0.24f, 0.025f, 0.36f); foreach (float s in new[] { -1f, 1f }) { b.Box(Mat.Wood, 0x7a5a3c, s * 0.115f, 0.19f, -0.03f, 0.014f, 0.08f, 0.36f); b.Box(Mat.Wood, 0x7a5a3c, s * 0.075f, 0.18f, 0.28f, 0.014f, 0.016f, 0.34f); b.Cyl(Mat.Wood, 0x5a4230, s * 0.14f, 0.092f, -0.03f, 0.1f, 0.1f, 0.016f, 12, 1, 0, 90); }
            if (loaded) { b.Cyl(Mat.Wood, 0x8a5a36, -0.05f, 0.195f, -0.1f, 0.045f, 0.045f, 0.12f, 9); b.Cyl(Mat.Wood, 0x8a5a36, 0.055f, 0.195f, -0.08f, 0.045f, 0.045f, 0.12f, 9); b.Box(Mat.Wood, 0xb08a5c, 0, 0.195f, 0.06f, 0.13f, 0.1f, 0.12f, 0, 0, 12); }
            return b;
        }
    }
}
