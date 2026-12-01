using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Graphics;
using GTA.Native;

namespace SixStar;

public class StreamingController : Script
{
	private class StreamingResource
	{
		public readonly string ID;

		public readonly IScriptStreamingResource Resource;

		public StreamingResource(IScriptStreamingResource resource)
		{
			Resource = resource;
			ID = GetResourceIdentifier(resource);
		}

		public static string GetResourceIdentifier(IScriptStreamingResource resource)
		{
			if (resource is Model m)
			{
				return m.ToString();
			}
			if (resource is ClipSet cs)
			{
				return cs.ToString();
			}
			if (resource is CrClipDictionary cd)
			{
				return cd.ToString();
			}
			if (resource is ParticleEffectAsset p)
			{
				return p.ToString();
			}
			if (resource is WeaponAsset w)
			{
				return w.ToString();
			}
			if (resource is Txd t)
			{
				return t.ToString();
			}
			throw new ArgumentException("Resource is not of a valid type");
		}

		public bool IsValidResource()
		{
			if (Resource is Model m)
			{
				return m.IsInCdImage;
			}
			if (Resource is CrClipDictionary cd)
			{
				return cd.Exists;
			}
			if (Resource is WeaponAsset w)
			{
				return w.IsValid;
			}
			return true;
		}

		public override string ToString()
		{
			string init = "";
			if (Resource is Model)
			{
				init = "Model ";
			}
			else if (Resource is ClipSet)
			{
				init = "ClipSet ";
			}
			else if (Resource is CrClipDictionary)
			{
				init = "ClipDictionary ";
			}
			else if (Resource is ParticleEffectAsset)
			{
				init = "ParticleEffect ";
			}
			else if (Resource is Txd)
			{
				init = "TextureDictionary ";
			}
			return init + "[" + ID + "]";
		}

		public override bool Equals(object obj)
		{
			if (obj is StreamingResource r)
			{
				return ID == r.ID;
			}
			if (obj is IScriptStreamingResource res)
			{
				return ID == GetResourceIdentifier(res);
			}
			return base.Equals(obj);
		}

		public override int GetHashCode()
		{
			if (Resource is Model m)
			{
				return m.GetHashCode();
			}
			if (Resource is ClipSet cs)
			{
				return cs.GetHashCode();
			}
			if (Resource is CrClipDictionary cd)
			{
				return cd.GetHashCode();
			}
			if (Resource is ParticleEffectAsset p)
			{
				return p.GetHashCode();
			}
			if (Resource is WeaponAsset w)
			{
				return w.GetHashCode();
			}
			if (Resource is Txd t)
			{
				return t.GetHashCode();
			}
			return base.GetHashCode();
		}
	}

	private static StreamingController Instance;

	private static readonly ConcurrentDictionary<StreamingResource, int> RequestsActive = new ConcurrentDictionary<StreamingResource, int>();

	private static readonly ConcurrentQueue<StreamingResource> RequestQueue = new ConcurrentQueue<StreamingResource>();

	public const int DefaultStreamTime = 5000;

	public StreamingController()
	{
		base.Tick += OnTick;
		base.Interval = 50;
		Instance = Instance ?? this;
	}

	private static void WakeUpScript()
	{
		Instance?.Resume();
	}

	private static bool Request(StreamingResource sresource, int streamTime = 5000)
	{
		if (!sresource.IsValidResource())
		{
			return false;
		}
		sresource.Resource.Request();
		if (streamTime >= 0)
		{
			if (RequestsActive.ContainsKey(sresource))
			{
				RequestsActive[sresource] = Math.Max(RequestsActive[sresource], Time.Current + streamTime);
			}
			else
			{
				RequestsActive[sresource] = Time.Current + streamTime;
			}
		}
		else
		{
			RequestsActive.TryRemove(sresource, out var _);
		}
		WakeUpScript();
		return true;
	}

	private static bool RequestNow(StreamingResource sresource, int streamTime = 5000)
	{
		if (!sresource.IsValidResource())
		{
			return false;
		}
		sresource.Resource.Request();
		WaitForAllResourcesToLoad();
		if (streamTime >= 0)
		{
			if (RequestsActive.ContainsKey(sresource))
			{
				RequestsActive[sresource] = Math.Max(RequestsActive[sresource], Time.Current + streamTime);
			}
			else
			{
				RequestsActive[sresource] = Time.Current + streamTime;
			}
		}
		else
		{
			RequestsActive.TryRemove(sresource, out var _);
		}
		WakeUpScript();
		return true;
	}

	private static bool RequestNowAsync(StreamingResource sresource, int waitTime, int streamTime = 5000)
	{
		if (!sresource.IsValidResource())
		{
			return false;
		}
		sresource.Resource.Request();
		int start = Environment.TickCount;
		while (!sresource.Resource.IsLoaded)
		{
			if (Environment.TickCount - start > waitTime)
			{
				return false;
			}
			Script.Yield();
		}
		if (streamTime >= 0)
		{
			if (RequestsActive.ContainsKey(sresource))
			{
				RequestsActive[sresource] = Math.Max(RequestsActive[sresource], Time.Current + streamTime);
			}
			else
			{
				RequestsActive[sresource] = Time.Current + streamTime;
			}
		}
		else
		{
			RequestsActive.TryRemove(sresource, out var _);
		}
		WakeUpScript();
		return true;
	}

	private static void RequestFromQueue(StreamingResource sresource)
	{
		if (!Request(sresource))
		{
			Log.Write(Log.Level.VERBOSE, "StreamingController", $"Requested {sresource} from Queue does not exist!");
		}
		else
		{
			Log.Write(Log.Level.VERBOSE, "StreamingController", $"Requesting {sresource} from Queue - Time = {Time.Current}.");
		}
	}

	public static bool Request(IScriptStreamingResource resource, int streamTime = 5000)
	{
		StreamingResource sresource = new StreamingResource(resource);
		if (!Request(sresource, streamTime))
		{
			Log.Write(Log.Level.VERBOSE, "StreamingController", $"Requested {sresource} does not exist!");
			return false;
		}
		Log.Write(Log.Level.VERBOSE, "StreamingController", $"Requesting {sresource} - Time = {Time.Current}.");
		return sresource.Resource.IsLoaded;
	}

	public static bool Request(string resource)
	{
		return Request(new Model(resource));
	}

	public static bool RequestNow(IScriptStreamingResource resource, int streamTime = 5000)
	{
		StreamingResource sresource = new StreamingResource(resource);
		if (!RequestNow(sresource, streamTime))
		{
			Log.Write(Log.Level.VERBOSE, "StreamingController", $"Requested {sresource} cannot be loaded in memory!");
			return false;
		}
		Log.Write(Log.Level.VERBOSE, "StreamingController", $"Requesting {sresource} - Time = {Time.Current}.");
		return sresource.Resource.IsLoaded;
	}

	public static bool RequestNowAsync(IScriptStreamingResource resource, int waitTime, int streamTime = 5000)
	{
		StreamingResource sresource = new StreamingResource(resource);
		if (!RequestNowAsync(sresource, waitTime, streamTime))
		{
			Log.Write(Log.Level.VERBOSE, "StreamingController", $"Requested {sresource} cannot be loaded in memory!");
			return false;
		}
		Log.Write(Log.Level.VERBOSE, "StreamingController", $"Requesting {sresource} - Time = {Time.Current}.");
		return sresource.Resource.IsLoaded;
	}

	public static void EnqueueRequest(IScriptStreamingResource resource)
	{
		StreamingResource sresource = new StreamingResource(resource);
		if (!RequestQueue.Contains(sresource))
		{
			RequestQueue.Enqueue(sresource);
		}
		WakeUpScript();
	}

	public static void KeepAliveRequest(IScriptStreamingResource resource, int streamTime = 5000)
	{
		StreamingResource sresource = new StreamingResource(resource);
		if (!RequestsActive.ContainsKey(sresource))
		{
			Request(resource, streamTime);
			return;
		}
		RequestsActive[sresource] = Time.Current + streamTime;
		Log.Write(Log.Level.VERBOSE, "StreamingController", $"Keep {sresource} in memory - Time = {Time.Current}.");
	}

	public static void RemoveResource(IScriptStreamingResource resource)
	{
		StreamingResource sresource = new StreamingResource(resource);
		RequestsActive.TryRemove(sresource, out var _);
		resource.MarkAsNoLongerNeeded();
		Log.Write(Log.Level.VERBOSE, "StreamingController", $"Removing {sresource} from memory - Time = {Time.Current}.");
	}

	public static void WaitForAllResourcesToLoad()
	{
		int loadTime = Environment.TickCount;
		Log.Write(Log.Level.DEBUG, "StreamingController", "Waiting for all resources to load...");
		Native.Call(Hash.LOAD_ALL_OBJECTS_NOW);
		Log.Write(print: true, Log.Level.DEBUG, "StreamingController", $"All requested resources have been loaded - Time elapsed = {Environment.TickCount - loadTime}");
	}

	public void OnTick(object sender, EventArgs e)
	{
		if (RequestQueue.Count == 0 && RequestsActive.Count == 0)
		{
			Pause();
			return;
		}
		bool dequeueSuccess = true;
		while (!RequestQueue.IsEmpty & dequeueSuccess)
		{
			dequeueSuccess = RequestQueue.TryDequeue(out var sresource);
			if (dequeueSuccess)
			{
				RequestFromQueue(sresource);
			}
		}
		int time = Time.Current;
		foreach (KeyValuePair<StreamingResource, int> x in RequestsActive.ToList())
		{
			if (time > x.Value && RequestsActive.TryRemove(x.Key, out var _))
			{
				x.Key.Resource.MarkAsNoLongerNeeded();
				Log.Write(Log.Level.VERBOSE, "StreamingController", $"Removing {x.Key} as stream time expired - Time = {time}.");
			}
		}
	}
}
