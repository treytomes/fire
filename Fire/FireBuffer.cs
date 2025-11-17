using OpenTK.Mathematics;
using RetroTK;
using RetroTK.Gfx;

namespace Fire;

class FireBuffer
{
	#region Constants

	private const int PALETTE_SIZE = 256;

	#endregion

	#region Fields

	private readonly Random _random = new();

	// Note: Turns out there's no really good reason to use bytes here.  Floats work just as well.
	private readonly float[,] _data;

	private readonly RadialColor[] _palette = new RadialColor[PALETTE_SIZE];
	private readonly EventTrigger _flameUpdateTrigger;

	#endregion

	#region Constructors

	/// <param name="simulationSpeed">Measured in milliseconds between flame updates.</param>
	public FireBuffer(int width, int height, TimeSpan simulationSpeed)
	{
		_flameUpdateTrigger = new(simulationSpeed);
		Width = width;
		Height = height;
		_data = new float[height, width];
		Array.Clear(_data);

		// Generate the palette.
		for (var x = 0; x < PALETTE_SIZE; x++)
		{
			// Hue goes from 0 to 85: red to yellow.
			// Saturation is always the maximum: 255.
			// Lightness is 0..255 for x=0..128, and 255 for x=128..255.
			_palette[x] = RadialColor.FromHSL((byte)(x / 3), 255, (byte)Math.Min(255, x * 2));
		}
	}

	#endregion

	#region Properties

	public float this[int y, int x]
	{
		get
		{
			return _data[y, x];
		}
		set
		{
			_data[y, x] = value;
		}
	}

	public int Width { get; }
	public int Height { get; }

	// Note: Floating-point fire was getting to big.  Tweaking these numbers got it back under control.
	public float Factor0 { get; set; } = 31f;
	public float Factor1 { get; set; } = 130f;

	#endregion

	#region Methods

	public void Render(IRenderingContext rc)
	{
		// Set the drawing buffer to the fire buffer, using the palette colors.
		for (var y = 0; y < rc.Height; y++)
		{
			for (var x = 0; x < rc.Width; x++)
			{
				var paletteIndex = (int)(_data[y, x] * (_palette.Length - 1));
				var color = _palette[paletteIndex];
				rc.SetPixel(new Vector2(x, y), color);
			}
		}
	}

	public void Update(GameTime gameTime)
	{
		// Randomize the bottom row of the fire buffer.
		for (var x = 0; x < Width; x++)
		{
			_data[Height - 1, x] = _random.NextSingle();
		}

		// Note: Now that we're drawing with the particle fountain, we can simulate this at full speed.
		_flameUpdateTrigger.Update(gameTime);
		if (!_flameUpdateTrigger.IsTriggered)
		{
			return;
		}
		_flameUpdateTrigger.Reset();

		// Do the fire calculations for every pixel, from top to bottom.
		for (var y = 0; y < Height - 1; y++)
		{
			for (var x = 0; x < Width; x++)
			{
				var southWest = _data[(y + 1) % Height, (x - 1 + Width) % Width];
				var south = _data[(y + 1) % Height, x % Width];
				var southEast = _data[(y + 1) % Height, (x + 1) % Width];
				var southSouth = _data[(y + 2) % Height, x % Width];
				_data[y, x] = (southWest + south + southEast + southSouth) * Factor0 / Factor1;
			}
		}
	}

	#endregion
}
