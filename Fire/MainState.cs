using RetroTK.Gfx;
using RetroTK.Services;
using RetroTK.States;
using OpenTK.Windowing.Common;
using RetroTK;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Fire.States;


/// <summary>
/// Arrow keys can change the fire parameters.  Mouse wheel changes the pen size.  Left click to draw.
/// 
/// I had to slow the flame simulation way down in order for the drawing to be visible.
/// It might look nicer to setup some kind of particle effect.
/// </summary>
/// <remarks>
/// Fire demo from the algorithm described here: https://lodev.org/cgtutor/fire.html
/// </remarks>
class MainState : GameState
{
	#region Constants

	private const int PALETTE_SIZE = 256;

	private const int MS_PER_FLAME_UPDATE = 100;

	#endregion

	#region Fields

	private readonly byte[,] _fire;
	private readonly RadialColor[] _palette = new RadialColor[PALETTE_SIZE];
	private readonly Random _random = new();

	private bool _isMouseDown = false;
	private OpenTK.Mathematics.Vector2 _mousePosition = OpenTK.Mathematics.Vector2.Zero;

	private float _factor0 = 32f;
	private float _factor1 = 129f;
	private int _penSize = 1;
	private TimeSpan _flameUpdateTimer = TimeSpan.Zero;

	#endregion

	#region Constructors

	/// <summary>
	/// Initializes a new instance of the <see cref="TileMapTestState"/> class.
	/// </summary>
	/// <param name="resources">Resource manager for loading assets.</param>
	/// <param name="rc">Rendering context for drawing.</param>
	public MainState(IResourceManager resources, IRenderingContext rc)
		: base(resources, rc)
	{
		_fire = new byte[rc.Height, rc.Width];
		Array.Clear(_fire);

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

	#region Methods

	/// <summary>
	/// Loads resources and initializes the state.
	/// </summary>
	public override void Load()
	{
		base.Load();
	}

	/// <summary>
	/// Unloads resources and cleans up the state.
	/// </summary>
	public override void Unload()
	{
		base.Unload();
	}

	/// <summary>
	/// Called when this state becomes the active state.
	/// </summary>
	public override void AcquireFocus()
	{
		base.AcquireFocus();
	}

	/// <summary>
	/// Called when this state is no longer the active state.
	/// </summary>
	public override void LostFocus()
	{
		base.LostFocus();
	}

	/// <summary>
	/// Renders the state.
	/// </summary>
	/// <param name="gameTime">Timing values for the current frame.</param>
	public override void Render(GameTime gameTime)
	{
		RC.Clear();

		// Set the drawing buffer to the fire buffer, using the palette colors.
		for (var y = 0; y < RC.Height; y++)
		{
			for (var x = 0; x < RC.Width; x++)
			{
				var color = _palette[_fire[y, x]];
				RC.SetPixel(new OpenTK.Mathematics.Vector2(x, y), color);
			}
		}

		base.Render(gameTime);
	}

	/// <summary>
	/// Updates the state.
	/// </summary>
	/// <param name="gameTime">Timing values for the current frame.</param>
	public override void Update(GameTime gameTime)
	{
		// Randomize the bottom row of the fire buffer.
		for (var x = 0; x < RC.Width; x++)
		{
			_fire[RC.Height - 1, x] = (byte)(Math.Abs(32768 + _random.Next()) % 256);
		}

		SetEmber(_penSize);

		_flameUpdateTimer += gameTime.ElapsedTime;
		if (_flameUpdateTimer.TotalMilliseconds < MS_PER_FLAME_UPDATE)
		{
			return;
		}
		_flameUpdateTimer = TimeSpan.Zero;

		// Do the fire calculations for every pixel, from top to bottom.
		for (var y = 0; y < RC.Height - 1; y++)
		{
			for (var x = 0; x < RC.Width; x++)
			{
				var southWest = _fire[(y + 1) % RC.Height, (x - 1 + RC.Width) % RC.Width];
				var south = _fire[(y + 1) % RC.Height, x % RC.Width];
				var southEast = _fire[(y + 1) % RC.Height, (x + 1) % RC.Width];
				var southSouth = _fire[(y + 2) % RC.Height, x % RC.Width];
				_fire[y, x] = (byte)((southWest + south + southEast + southSouth) * _factor0 / _factor1);
			}
		}

		base.Update(gameTime);
	}

	/// <summary>
	/// Handles key down events.
	/// </summary>
	/// <param name="e">Key event arguments.</param>
	/// <returns>True if the event was handled; otherwise, false.</returns>
	public override bool KeyDown(KeyboardKeyEventArgs e)
	{
		return base.KeyDown(e);
	}

	/// <summary>
	/// Handles key up events.
	/// </summary>
	/// <param name="e">Key event arguments.</param>
	/// <returns>True if the event was handled; otherwise, false.</returns>
	public override bool KeyUp(KeyboardKeyEventArgs e)
	{
		switch (e.Key)
		{
			case Keys.Left:
				_factor0--;
				Console.WriteLine($"_factor0: {_factor0}");
				break;
			case Keys.Right:
				_factor0++;
				Console.WriteLine($"_factor0: {_factor0}");
				break;
			case Keys.Up:
				_factor1--;
				Console.WriteLine($"_factor1: {_factor1}");
				break;
			case Keys.Down:
				_factor1++;
				Console.WriteLine($"_factor1: {_factor1}");
				break;
		}
		return base.KeyUp(e);
	}

	public override bool MouseWheel(MouseWheelEventArgs e)
	{
		_penSize += (int)e.OffsetY;
		if (_penSize < 1)
		{
			_penSize = 1;
		}
		return base.MouseWheel(e);
	}

	/// <summary>
	/// Handles mouse move events.
	/// </summary>
	/// <param name="e">Mouse move event arguments.</param>
	/// <returns>True if the event was handled; otherwise, false.</returns>
	public override bool MouseMove(MouseMoveEventArgs e)
	{
		_mousePosition = e.Position;
		return base.MouseMove(e);
	}

	/// <summary>
	/// Handles mouse down events.
	/// </summary>
	/// <param name="e">Mouse button event arguments.</param>
	/// <returns>True if the event was handled; otherwise, false.</returns>
	public override bool MouseDown(MouseButtonEventArgs e)
	{
		if (e.Button == MouseButton.Left)
		{
			_isMouseDown = true;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Handles mouse up events.
	/// </summary>
	/// <param name="e">Mouse button event arguments.</param>
	/// <returns>True if the event was handled; otherwise, false.</returns>
	public override bool MouseUp(MouseButtonEventArgs e)
	{
		if (e.Button == MouseButton.Left)
		{
			_isMouseDown = false;
			return true;
		}
		return false;
	}

	private bool SetEmber(int size)
	{
		if (_isMouseDown)
		{
			var sizeSq = size * size;
			for (var dy = -size; dy <= size; dy++)
			{
				for (var dx = -size; dx <= size; dx++)
				{
					var x = _mousePosition.X + dx;
					var y = _mousePosition.Y + dy;
					if (0 <= x && x < RC.Width && 0 <= y && y < RC.Height)
					{
						if (dx * dx + dy * dy < sizeSq)
						{
							var color = (byte)(Math.Abs(32768 + _random.Next()) % 256);
							_fire[(int)y, (int)x] = color;
						}
					}
				}
			}
			return true;
		}
		return false;
	}

	#endregion
}