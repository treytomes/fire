using RetroTK.Gfx;

namespace Fire.Colors;

class FirePalette : Palette
{
	public FirePalette(int size = DEFAULT_PALETTE_SIZE)
		: base(x => RadialColor.FromHSL((byte)(x / 3), 255, (byte)Math.Min(255, x * 2)), size)
	{
	}
}