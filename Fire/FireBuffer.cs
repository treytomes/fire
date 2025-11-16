using OpenTK.Mathematics;
using RetroTK;
using RetroTK.Gfx;

namespace Fire;

class FireBuffer
{
	#region Constants

	private const int PALETTE_SIZE = 256;

	private const int MS_PER_FLAME_UPDATE = 100;

	#endregion

	#region Fields

	private readonly int _width;
	private readonly int _height;
	private readonly Random _random = new();
	private readonly byte[,] _data;
	private readonly RadialColor[] _palette = new RadialColor[PALETTE_SIZE];
	private TimeSpan _flameUpdateTimer = TimeSpan.Zero;

	#endregion

	#region Constructors

	public FireBuffer(int width, int height)
	{
		_width = width;
		_height = height;
		_data = new byte[height, width];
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

	public float Factor0 { get; set; } = 32f;
	public float Factor1 { get; set; } = 129f;

	#endregion

	#region Methods

	public void Render(IRenderingContext rc)
	{
		// Set the drawing buffer to the fire buffer, using the palette colors.
		for (var y = 0; y < rc.Height; y++)
		{
			for (var x = 0; x < rc.Width; x++)
			{
				var color = _palette[_data[y, x]];
				rc.SetPixel(new Vector2(x, y), color);
			}
		}
	}

	public void Update(GameTime gameTime)
	{
		// Randomize the bottom row of the fire buffer.
		for (var x = 0; x < _width; x++)
		{
			_data[_height - 1, x] = (byte)(Math.Abs(32768 + _random.Next()) % 256);
		}

		// Note: Now that we're drawing with the particle fountain, we can simulate this at full speed.
		// _flameUpdateTimer += gameTime.ElapsedTime;
		// if (_flameUpdateTimer.TotalMilliseconds < MS_PER_FLAME_UPDATE)
		// {
		// 	return;
		// }
		// _flameUpdateTimer = TimeSpan.Zero;

		// Do the fire calculations for every pixel, from top to bottom.
		for (var y = 0; y < _height - 1; y++)
		{
			for (var x = 0; x < _width; x++)
			{
				var southWest = _data[(y + 1) % _height, (x - 1 + _width) % _width];
				var south = _data[(y + 1) % _height, x % _width];
				var southEast = _data[(y + 1) % _height, (x + 1) % _width];
				var southSouth = _data[(y + 2) % _height, x % _width];
				_data[y, x] = (byte)((southWest + south + southEast + southSouth) * Factor0 / Factor1);
			}
		}
	}

	public void SetEmber(int sx, int sy, int size)
	{
		var sizeSq = size * size;
		for (var dy = -size; dy <= size; dy++)
		{
			for (var dx = -size; dx <= size; dx++)
			{
				var x = sx + dx;
				var y = sy + dy;
				if (0 <= x && x < _width && 0 <= y && y < _height)
				{
					if (dx * dx + dy * dy < sizeSq)
					{
						var color = (byte)(Math.Abs(32768 + _random.Next()) % 256);
						_data[y, x] = color;
					}
				}
			}
		}
	}

	#endregion
}
