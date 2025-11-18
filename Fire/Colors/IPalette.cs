using RetroTK.Gfx;

namespace Fire.Colors;

interface IPalette
{
	int Size { get; }
	RadialColor this[int index] { get; }
}
