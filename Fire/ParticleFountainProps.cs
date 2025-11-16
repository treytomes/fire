namespace Fire;

// Note: We could serialize this and use it to spawn different fountain types.
struct ParticleFountainProps
{
	public TimeSpan SpawnRate { get; init; }
}
