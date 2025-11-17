using RetroTK;
using RetroTK.Gfx;
using RetroTK.Services;
using RetroTK.States;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;

using Keys = OpenTK.Windowing.GraphicsLibraryFramework.Keys;
using MouseButton = OpenTK.Windowing.GraphicsLibraryFramework.MouseButton;
using Fire.Particles;

namespace Fire;

class ConsumableTile
{
	#region Constants

	private const int DEFAULT_RENDER_DELAY_MS = 0;
	private const int DEFAULT_CONSUMPTION_DELAY_MS = 1000;
	private const int DEFAULT_CONSUMPTION_RATE_MS = 500;

	#endregion

	#region Fields

	private readonly RadialColor _fgColor;
	private readonly TimeSpan _consumptionRate;
	private TimeSpan _elapsedConsumption = TimeSpan.Zero;
	private TimeSpan _consumptionDelay;
	private TimeSpan _renderDelay;
	private int _consumptionOffset = 0;
	private readonly Vector2 _position;
	private readonly int _tileIndex;

	#endregion

	#region Constructors

	public ConsumableTile(int tileIndex, Vector2 position, RadialColor fgColor, TimeSpan? consumptionDelay = null, TimeSpan? consumptionRate = null, TimeSpan? renderDelay = null)
	{
		_fgColor = fgColor;
		_tileIndex = tileIndex;
		_position = position;
		_consumptionDelay = consumptionDelay ?? TimeSpan.FromMilliseconds(DEFAULT_CONSUMPTION_DELAY_MS);
		_consumptionRate = consumptionRate ?? TimeSpan.FromMilliseconds(DEFAULT_CONSUMPTION_RATE_MS);
		_renderDelay = renderDelay ?? TimeSpan.FromMilliseconds(DEFAULT_RENDER_DELAY_MS);
	}

	#endregion

	#region Methods

	public void Render(IRenderingContext rc, GlyphSet<Bitmap> tiles)
	{
		if (_renderDelay > TimeSpan.Zero) return;

		var x = (int)_position.X;
		var y = (int)_position.Y;
		var tile = tiles[_tileIndex];
		if (tile == null) return;

		for (var dy = tile.Height - 1; dy >= _consumptionOffset; dy--)
		{
			if (y + dy < 0)
			{
				continue;
			}
			if (y + dy >= rc.Height)
			{
				break;
			}
			for (var dx = 0; dx < tile.Width; dx++)
			{
				if (x + dx < 0)
				{
					continue;
				}
				if (x + dx >= rc.Width)
				{
					break;
				}
				var value = tile.GetPixel(dx, dy);
				if (value)
				{
					rc.SetPixel(x + dx, y + dy, _fgColor.Index);
				}
			}
		}
	}

	public void Update(GameTime gameTime, GlyphSet<Bitmap> tiles, ParticleFountain fountain)
	{
		if (tiles == null) return;

		_renderDelay = _renderDelay - gameTime.ElapsedTime;
		if (_renderDelay > TimeSpan.Zero) return;

		_consumptionDelay = _consumptionDelay - gameTime.ElapsedTime;
		if (_consumptionDelay > TimeSpan.Zero)
		{
			// Don't begin consuming the tile until the delay has elapsed.
			return;
		}

		if (_consumptionOffset == tiles.TileHeight)
		{
			// Tile consumption is complete.
			return;
		}

		_elapsedConsumption += gameTime.ElapsedTime;
		if (_elapsedConsumption > _consumptionRate)
		{
			_elapsedConsumption = TimeSpan.Zero;
			_consumptionOffset++;

			if (_consumptionOffset < tiles.TileHeight)
			{
				ConsumeTileRow(tiles, fountain);
			}
			else
			{
				fountain.IsActive = false;
			}
		}
	}

	private void ConsumeTileRow(GlyphSet<Bitmap> tiles, ParticleFountain fountain)
	{
		var x = (int)_position.X;
		var y = (int)_position.Y;
		var tile = tiles?[_tileIndex];
		if (tile == null) return;

		var dy = _consumptionOffset;
		for (var dx = 0; dx < tile.Width; dx++)
		{
			var value = tile.GetPixel(dx, dy);
			if (value)
			{
				fountain.IsActive = true;
				fountain.MoveTo(new Vector2(x + dx, y + dy));
			}
		}
	}

	#endregion
}

class ConsumableTileSet
{
	#region Fields

	private readonly List<ConsumableTile> _tiles = new();
	private readonly ParticleFountain _fountain;

	#endregion

	#region Constructors

	public ConsumableTileSet(ParticleFountainFactory fountainFactory)
	{
		_fountain = fountainFactory.CreateTileBurningFountain();
	}

	#endregion

	#region Methods

	public void Render(IRenderingContext rc, GlyphSet<Bitmap> tiles, FireBuffer fire)
	{
		_fountain.Render(fire);
		foreach (var tile in _tiles)
		{
			tile.Render(rc, tiles);
		}
	}

	public void Update(GameTime gameTime, GlyphSet<Bitmap> tiles)
	{
		_fountain.Update(gameTime);
		foreach (var tile in _tiles)
		{
			tile.Update(gameTime, tiles, _fountain);
		}
	}

	public void WriteString(string text, Vector2 position, RadialColor fgColor, TimeSpan renderDelay)
	{
		var x = (int)position.X;
		var y = (int)position.Y;

		var totalDelay = renderDelay;
		for (var i = 0; i < text.Length; i++)
		{
			_tiles.Add(new ConsumableTile(text[i], new Vector2(x + i * 8, y), fgColor, renderDelay: totalDelay));
			totalDelay += renderDelay;
		}
	}

	#endregion
}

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
	#region Fields

	private readonly FireBuffer _fire;

	private bool _isMouseDown = false;
	private Vector2 _mousePosition = Vector2.Zero;

	// Note: Just noticed that this doesn't do anything anymore.  We'll come back to it.
	private int _penSize = 1;

	private readonly ParticleFountain _drawingFountain;
	// private readonly ParticleFountain _tileConsumptionFountain;

	private GlyphSet<Bitmap>? _tiles = null;
	private Font? _font = null;
	private ConsumableTileSet _consumables = new(new ParticleFountainFactory());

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
		_fire = new(rc.Width, rc.Height, TimeSpan.FromMilliseconds(10));

		var fountainFactory = new ParticleFountainFactory();
		_drawingFountain = fountainFactory.CreateDrawingFountain();
		_consumables.WriteString("Hello, world! :-D", new Vector2(100, 100), RadialColor.White, TimeSpan.FromMilliseconds(100));
	}

	#endregion

	#region Methods

	/// <summary>
	/// Loads resources and initializes the state.
	/// </summary>
	public override void Load()
	{
		base.Load();

		var image = Resources.Load<Image>("oem437_8.png");
		var bmp = new Bitmap(image);
		_tiles = new GlyphSet<Bitmap>(bmp, 8, 8);
		_font = new Font(_tiles);
	}

	/// <summary>
	/// Unloads resources and cleans up the state.
	/// </summary>
	public override void Unload()
	{
		_font = null;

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
		_drawingFountain.Render(_fire);
		_fire.Render(RC);

		if (_tiles != null)
		{
			_consumables.Render(RC, _tiles, _fire);
		}


		base.Render(gameTime);
	}

	/// <summary>
	/// Updates the state.
	/// </summary>
	/// <param name="gameTime">Timing values for the current frame.</param>
	public override void Update(GameTime gameTime)
	{
		_drawingFountain.Update(gameTime);
		_fire.Update(gameTime);
		if (_tiles != null)
		{
			_consumables.Update(gameTime, _tiles);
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
		// Note: You can get some neat affects by modifying the breadth/depth followed by the smoothing scale.
		// The smoother scale has less of an effect as the other numbers increase.
		// The banding effect is interesting.

		switch (e.Key)
		{
			case Keys.A:
				_fire.SmoothingScale -= 0.001f;
				Console.WriteLine($"_fire.SmoothingScale: {_fire.SmoothingScale}");
				break;
			case Keys.D:
				_fire.SmoothingScale += 0.001f;
				Console.WriteLine($"_fire.SmoothingScale: {_fire.SmoothingScale}");
				break;

			case Keys.Left:
				_fire.Breadth--;
				Console.WriteLine($"_fire.Breadth: {_fire.Breadth}");
				break;
			case Keys.Right:
				_fire.Breadth++;
				Console.WriteLine($"_fire.Breadth: {_fire.Breadth}");
				break;
			case Keys.Up:
				_fire.Depth--;
				Console.WriteLine($"_fire.Depth: {_fire.Depth}");
				break;
			case Keys.Down:
				_fire.Depth++;
				Console.WriteLine($"_fire.Depth: {_fire.Depth}");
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
		if (_isMouseDown)
		{
			_drawingFountain.MoveTo(_mousePosition);
		}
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
			_drawingFountain.MoveTo(_mousePosition);
			_drawingFountain.IsActive = true;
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
			_drawingFountain.IsActive = false;
			return true;
		}
		return false;
	}

	#endregion
}