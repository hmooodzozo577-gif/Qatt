using UnityEngine;

public static class Pigments
{
    public static readonly Color Faded = new Color32(0xCF, 0xC8, 0xBC, 0xFF);

    public static Color ToColor(PigmentColor c)
    {
        switch (c)
        {
            case PigmentColor.Red: return new Color32(0xC0, 0x39, 0x2B, 0xFF);
            case PigmentColor.Black: return new Color32(0x1F, 0x1F, 0x1F, 0xFF);
            case PigmentColor.Yellow: return new Color32(0xF1, 0xC4, 0x0F, 0xFF);
            case PigmentColor.Blue: return new Color32(0x2C, 0x3E, 0x9E, 0xFF);
            default: return new Color32(0x27, 0xAE, 0x60, 0xFF);
        }
    }
}
