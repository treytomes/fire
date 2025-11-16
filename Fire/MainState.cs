using RetroTK.Gfx;
using RetroTK.Services;
using RetroTK.States;
using OpenTK.Windowing.Common;
using RetroTK;
using OpenTK.Windowing.GraphicsLibraryFramework;
using OpenTK.Mathematics;

namespace Fire.States;

// Note: Class, not struct.  Otherwise the references won't update like they should.
class Particle
{
	#region Constructors

	public Particle(Vector2 position, Vector2 velocity, Vector2 acceleration, TimeSpan lifeSpan, float scale)
	{
		Position = position;
		Velocity = velocity;
		Acceleration = acceleration;
		LifeSpan = lifeSpan;
		Scale = scale;
	}

	#endregion

	#region Properties

	public Vector2 Position { get; private set; }
	public Vector2 Velocity { get; private set; }
	public Vector2 Acceleration { get; private set; }
	public TimeSpan LifeSpan { get; private set; }
	public float Scale { get; private set; }

	public bool IsAlive => LifeSpan.TotalSeconds > 0;

	#endregion

	#region Methods

	public void Update(GameTime gameTime)
	{
		Velocity += Acceleration * (float)gameTime.ElapsedTime.TotalSeconds;
		Position += Velocity * (float)gameTime.ElapsedTime.TotalSeconds;
		LifeSpan -= gameTime.ElapsedTime;
	}

	public void Render(FireBuffer buffer)
	{
		buffer.SetEmber((int)Position.X, (int)Position.Y, (int)(LifeSpan.TotalSeconds * Scale));
	}

	#endregion
}

// Note: We could serialize this and use it to spawn different fountain types.
struct ParticleFountainProps
{
	public TimeSpan SpawnRate { get; init; }
}

class ParticleFountain
{
	#region Fields

	private readonly ParticleFountainProps _props;
	private readonly List<Particle> _particles = new();
	private TimeSpan _spawnTimer = TimeSpan.Zero;

	#endregion

	#region Constructors

	public ParticleFountain(Vector2 position, ParticleFountainProps props)
	{
		_props = props;
		MoveTo(position);
	}

	#endregion

	#region Properties

	public Vector2 Position { get; private set; }
	public bool IsActive { get; set; } = false;
	public bool IsVisible { get; set; } = true;

	#endregion

	#region Methods

	// Note: Particles need to be spawned right away when the fountain is moved, otherwise several moves might happen before the next
	// spawning, which leads to weird jumpy visual effects.
	public void MoveTo(Vector2 position)
	{
		Position = position;
		_spawnTimer = TimeSpan.Zero;

		// Note: Spawn the initial particles, otherwise weird timing effects when drawing with the mouse.
		SpawnParticle();
	}

	public void Update(GameTime gameTime)
	{
		// Note: Only spawn particles while active, but you need to keep updating the existing particles to avoid weird immortal-particle effects.
		if (IsActive)
		{
			_spawnTimer += gameTime.ElapsedTime;
			if (_spawnTimer >= _props.SpawnRate)
			{
				SpawnParticle();
				_spawnTimer = TimeSpan.Zero;
			}
		}

		var deadParticles = new List<Particle>();
		for (var n = 0; n < _particles.Count; n++)
		{
			_particles[n].Update(gameTime);
			if (!_particles[n].IsAlive)
			{
				deadParticles.Add(_particles[n]);
			}
		}
		foreach (var particle in deadParticles)
		{
			_particles.Remove(particle);
		}
	}

	public void Render(FireBuffer buffer)
	{
		if (!IsVisible) return;

		foreach (var particle in _particles)
		{
			if (particle.IsAlive)
			{
				particle.Render(buffer);
			}
		}
	}

	private void SpawnParticle()
	{
		var position = Position;
		var velocity = new Vector2(0, 2f);
		var acceleration = new Vector2(0, 8f);
		var lifeSpan = TimeSpan.FromSeconds(5);
		var scale = 1;
		_particles.Add(new Particle(position, velocity, acceleration, lifeSpan, scale));
	}

	#endregion
}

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
	private int _penSize = 1;
	private readonly ParticleFountain _fountain = new(Vector2.Zero, new()
	{
		SpawnRate = TimeSpan.FromMilliseconds(100)
	});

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
		_fire = new(rc.Width, rc.Height);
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
		_fountain.Render(_fire);
		_fire.Render(RC);
		base.Render(gameTime);
	}

	/// <summary>
	/// Updates the state.
	/// </summary>
	/// <param name="gameTime">Timing values for the current frame.</param>
	public override void Update(GameTime gameTime)
	{
		_fountain.Update(gameTime);
		// SetEmber(_penSize);
		_fire.Update(gameTime);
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
				_fire.Factor0--;
				Console.WriteLine($"_fire.Factor0: {_fire.Factor0}");
				break;
			case Keys.Right:
				_fire.Factor0++;
				Console.WriteLine($"_fire.Factor0: {_fire.Factor0}");
				break;
			case Keys.Up:
				_fire.Factor1--;
				Console.WriteLine($"_fire.Factor1: {_fire.Factor1}");
				break;
			case Keys.Down:
				_fire.Factor1++;
				Console.WriteLine($"_fire.Factor1: {_fire.Factor1}");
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
			_fountain.MoveTo(_mousePosition);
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
			_fountain.IsActive = true;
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
			_fountain.IsActive = false;
			return true;
		}
		return false;
	}

	private bool SetEmber(int size)
	{
		if (_isMouseDown)
		{
			_fire.SetEmber((int)_mousePosition.X, (int)_mousePosition.Y, size);
			return true;
		}
		return false;
	}

	#endregion
}