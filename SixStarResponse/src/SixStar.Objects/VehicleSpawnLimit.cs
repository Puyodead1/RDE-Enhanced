using System.Collections.Generic;

namespace SixStar.Objects;

public class VehicleSpawnLimit
{
	public class GlobalLimit
	{
		public readonly string Tag;

		private readonly HashSet<Spawned> Spawns = new HashSet<Spawned>();

		public int CurrentlySpawned => Spawns.Count;

		public GlobalLimit(string tag)
		{
			Tag = tag;
		}

		public bool AddSpawn(Spawned s)
		{
			return Spawns.Add(s);
		}

		public bool RemoveSpawn(Spawned s)
		{
			return Spawns.Remove(s);
		}

		public override bool Equals(object obj)
		{
			if (obj is GlobalLimit gl)
			{
				return gl.Tag == Tag;
			}
			return false;
		}

		public override int GetHashCode()
		{
			return Tag.GetHashCode();
		}
	}

	private static readonly Dictionary<string, GlobalLimit> GlobalLimiter = new Dictionary<string, GlobalLimit>();

	public readonly int Limit;

	public readonly GlobalLimit GlobalGroupLimit;

	private readonly HashSet<Spawned> Spawns;

	public int CurrentlySpawned => Spawns.Count;

	public VehicleSpawnLimit(int limit)
	{
		Limit = limit;
		Spawns = new HashSet<Spawned>(limit);
	}

	public VehicleSpawnLimit(int limit, GlobalLimit gl)
		: this(limit)
	{
		GlobalGroupLimit = gl;
	}

	public VehicleSpawnLimit(int limit, string globaltag)
		: this(limit)
	{
		if (!string.IsNullOrEmpty(globaltag))
		{
			string gltag = globaltag.ToLowerInvariant();
			if (!GlobalLimiter.TryGetValue(gltag, out var gl))
			{
				gl = new GlobalLimit(gltag);
				GlobalLimiter.Add(gltag, gl);
			}
			GlobalGroupLimit = gl;
		}
	}

	public bool AddSpawn(Spawned s)
	{
		if (CurrentlySpawned >= Limit)
		{
			return false;
		}
		if (GlobalGroupLimit?.CurrentlySpawned >= Limit)
		{
			return false;
		}
		if (Spawns.Add(s))
		{
			return GlobalGroupLimit?.AddSpawn(s) ?? true;
		}
		return false;
	}

	public bool RemoveSpawn(Spawned s)
	{
		if (Spawns.Remove(s))
		{
			return GlobalGroupLimit?.RemoveSpawn(s) ?? true;
		}
		return false;
	}
}
