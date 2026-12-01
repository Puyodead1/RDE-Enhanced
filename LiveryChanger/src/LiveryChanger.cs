using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using GTA;
using GTA.Math;
using GTA.Native;

public class LiveryChanger : Script
{
	public class PedInfo
	{
		public bool IgnorePersistent = true;

		public Dictionary<Model, List<KeyValuePair<int, List<List<Texture>[]>>>> LiveryDependent = new Dictionary<Model, List<KeyValuePair<int, List<List<Texture>[]>>>>();

		public Model Model;

		public int[] Races = new int[6];

		public Dictionary<string, List<List<Texture>[]>> Zones = new Dictionary<string, List<List<Texture>[]>>(StringComparer.InvariantCultureIgnoreCase);
	}

	public class Texture
	{
		public int drawable;

		public Dictionary<int, List<int>> textures = new Dictionary<int, List<int>>();
	}

	public class LiveryInfo
	{
		public bool IgnorePersistent = true;

		public Dictionary<string, List<int>> Zones = new Dictionary<string, List<int>>(StringComparer.InvariantCultureIgnoreCase);

		public Model Model { get; set; }
	}

	private static readonly Random _rand = new Random();

	private int _cleanTime;

	private readonly HashSet<LiveryInfo> _liveries = new HashSet<LiveryInfo>();

	private readonly HashSet<PedInfo> _peds = new HashSet<PedInfo>();

	private readonly Model[] _pedmodels;

	private readonly Model[] _vehiclemodels;

	private readonly string cfgLocation = Path.Combine(Environment.CurrentDirectory, "Scripts\\LiveryChanger");

	private readonly HashSet<Ped> Peds = new HashSet<Ped>();

	private readonly HashSet<Vehicle> Vehicles = new HashSet<Vehicle>();

	private int CleanTime
	{
		get
		{
			return _cleanTime;
		}
		set
		{
			_cleanTime = ((value <= 3) ? value : 0);
		}
	}

	public LiveryChanger()
	{
		Log.Debug = true;
		if (ParseXml())
		{
			_pedmodels = _peds.Select((PedInfo pinfo) => pinfo.Model).Distinct().ToArray();
			_vehiclemodels = _liveries.Select((LiveryInfo vinfo) => vinfo.Model).Distinct().ToArray();
			base.Tick += LiveryChanger_Tick;
			base.Interval = 1000;
		}
	}

	private void LiveryChanger_Tick(object sender, EventArgs e)
	{
		try
		{
			CleanDictionary();
			ChangeLiveries();
			ChangePeds();
		}
		catch (Exception message)
		{
			Log.Write(print: true, message);
		}
	}

	private void ChangePeds()
	{
		try
		{
			if (_peds.Count == 0)
			{
				return;
			}
			Peds.RemoveWhere((Ped ped) => !ped.Exists());
			Vector3 playerpos = Game.LocalPlayerPed.Position;
			Ped[] nearbyPeds = World.GetNearbyPeds(playerpos, 350f, _pedmodels);
			foreach (Ped p in nearbyPeds)
			{
				if (!Peds.Add(p))
				{
					Log.Write(print: false, $"This ped [{p.Handle}] was already edited by this script");
					continue;
				}
				if (p.IsInjured)
				{
					Log.Write(print: false, $"Ped [{p.Handle}] is dead, skipping");
					continue;
				}
				if (Game.LocalPlayerPed == p)
				{
					Log.Write(print: false, $"Ped [{p.Handle}] is player, skipping");
					continue;
				}
				Vector3 position = p.Position;
				EntityPopulationType poptype = p.PopulationType;
				if (poptype != EntityPopulationType.RandomScenario && playerpos.DistanceTo(position) < 10f && !p.IsOccluded)
				{
					Log.Write(print: false, $"Ped [{p.Handle}] is visible and too close to the player, skipping");
					continue;
				}
				Model pedmodel = p.Model;
				Vehicle veh = p.CurrentVehicle;
				string thisZone = position.GetZone();
				int headDrawable = p.GetPedDrawableVariation(0);
				foreach (PedInfo pedinfo in _peds)
				{
					try
					{
						if (pedinfo.Model != pedmodel)
						{
							continue;
						}
						if (poptype == EntityPopulationType.Mission && pedinfo.IgnorePersistent)
						{
							Log.Write(print: false, $"Ped [{p.Handle}] is persistent, skipping");
							continue;
						}
						int race = 0;
						for (int i = 0; i < pedinfo.Races.Length; i++)
						{
							if (pedinfo.Races[i] == headDrawable)
							{
								race = i;
								break;
							}
						}
						if (veh != null && pedinfo.LiveryDependent.ContainsKey(veh.Model))
						{
							Model vehmodel = veh.Model;
							int livery = veh.Mods.Livery;
							if (!pedinfo.LiveryDependent[vehmodel].Exists((KeyValuePair<int, List<List<Texture>[]>> x) => x.Key == livery) || pedinfo.LiveryDependent[vehmodel].Find((KeyValuePair<int, List<List<Texture>[]>> x) => x.Key == livery).Value == null)
							{
								continue;
							}
							List<Texture>[] set = pedinfo.LiveryDependent[vehmodel].Find((KeyValuePair<int, List<List<Texture>[]>> x) => x.Key == livery).Value[_rand.Next(pedinfo.LiveryDependent[vehmodel].Find((KeyValuePair<int, List<List<Texture>[]>> x) => x.Key == livery).Value.Count)];
							for (int i2 = 0; i2 < set.Length; i2++)
							{
								if (set[i2] == null)
								{
									continue;
								}
								foreach (Texture drawable in set[i2])
								{
									SetPedTextures(i2, race, p, drawable);
								}
							}
							break;
						}
						Log.Write(print: false, $"Ped's Zone:{thisZone}");
						if (pedinfo.Zones.ContainsKey(thisZone))
						{
							goto IL_03ab;
						}
						Log.Write(print: false, "Zone does not exist in dictionary, checking map Area");
						thisZone = position.GetMapArea();
						Log.Write(print: false, $"New Zone: {thisZone}");
						if (pedinfo.Zones.ContainsKey(thisZone))
						{
							goto IL_03ab;
						}
						Log.Write(print: false, "Map Area does not exist in dictionary, skipping");
						goto end_IL_0172;
						IL_03ab:
						Log.Write(print: false, $"{pedinfo.Zones[thisZone].Count} sets in the zone");
						List<Texture>[] set2 = pedinfo.Zones[thisZone][_rand.Next(pedinfo.Zones[thisZone].Count)];
						Log.Write(print: false, $"Set length: {set2.Length}");
						for (int i3 = 0; i3 < set2.Length; i3++)
						{
							if (set2[i3] == null)
							{
								continue;
							}
							Log.Write(print: false, $"Component {i3} is not null");
							foreach (Texture drawable2 in set2[i3])
							{
								SetPedTextures(i3, race, p, drawable2);
							}
						}
						break;
						end_IL_0172:;
					}
					catch (Exception message)
					{
						Log.Write(print: true, message);
					}
				}
			}
		}
		catch (Exception message2)
		{
			Log.Write(print: true, message2);
		}
	}

	private void SetPedTextures(int i, int race, Ped p, Texture drawable)
	{
		Log.Write(print: false, $"Ped race: {race}");
		if ((i >= 12 || p.GetPedDrawableVariation(i) != drawable.drawable) && Native.Call<int>(Hash.GET_PED_PROP_INDEX, new InputArgument[2]
		{
			p,
			i - 12
		}) != drawable.drawable)
		{
			return;
		}
		int randomTexture;
		if (drawable.textures.ContainsKey(0) && drawable.textures.ContainsKey(race))
		{
			randomTexture = ((_rand.Next(2) != 0) ? drawable.textures[race][_rand.Next(drawable.textures[race].Count)] : drawable.textures[0][_rand.Next(drawable.textures[0].Count)]);
		}
		else if (drawable.textures.ContainsKey(race))
		{
			randomTexture = drawable.textures[race][_rand.Next(drawable.textures[race].Count)];
		}
		else
		{
			if (!drawable.textures.ContainsKey(0))
			{
				return;
			}
			randomTexture = drawable.textures[0][_rand.Next(drawable.textures[0].Count)];
		}
		if (i > 11)
		{
			p.SetPedPropVariation(i - 12, drawable.drawable, randomTexture);
		}
		else
		{
			p.SetPedComponentVariation(i, drawable.drawable, randomTexture);
		}
		Log.Write(print: false, string.Format("NEW Component: {2} Drawable: {0} Texture: {1}", drawable.drawable, randomTexture, i));
		Log.Write(print: true, "texture set sucessfully!");
	}

	private void ChangeLiveries()
	{
		try
		{
			if (_liveries.Count == 0)
			{
				return;
			}
			Vehicles.RemoveWhere((Vehicle vehicle) => !vehicle.Exists());
			Vector3 playerpos = Game.LocalPlayerPed.Position;
			Vehicle playerveh = Game.LocalPlayerPed.LastVehicle;
			Vehicle[] nearbyVehicles = World.GetNearbyVehicles(playerpos, 350f, _vehiclemodels);
			foreach (Vehicle v in nearbyVehicles)
			{
				if (!Vehicles.Add(v))
				{
					Log.Write(print: false, $"This vehicle [{v.Handle}] was already liveried by this script");
					continue;
				}
				if (!v.IsAlive)
				{
					Log.Write(print: false, $"Vehicle [{v.Handle}] is dead, skipping");
					continue;
				}
				if (playerveh == v)
				{
					Log.Write(print: false, $"Vehicle [{v.Handle}] is player's vehicle, skipping");
					continue;
				}
				Vector3 position = v.Position;
				EntityPopulationType poptype = v.PopulationType;
				if (poptype != EntityPopulationType.RandomParked && playerpos.DistanceTo(position) < 25f && !v.IsOccluded)
				{
					Log.Write(print: false, $"Vehicle [{v.Handle}] is visible and too close to the player, skipping");
					continue;
				}
				int liveryCount = v.Mods.LiveryCount;
				Log.Write(print: false, string.Format($"Vehicle [{v.Handle}] found with available liveries: {0}", liveryCount));
				if (liveryCount == 0)
				{
					Log.Write(print: false, $"Vehicle [{v.Handle}] has no liveries available, skipping");
					continue;
				}
				Model vehmodel = v.Model;
				int liveryCurrent = v.Mods.Livery;
				string thisZone = position.GetZone();
				foreach (LiveryInfo livery in _liveries)
				{
					try
					{
						if (livery.Model != vehmodel)
						{
							continue;
						}
						if (poptype == EntityPopulationType.Mission && livery.IgnorePersistent)
						{
							Log.Write(print: false, $"Vehicle [{v.Handle}] is persistent, skipping");
							continue;
						}
						Log.Write(print: false, $"Vehicle's Zone:{thisZone}");
						if (livery.Zones.ContainsKey(thisZone))
						{
							goto IL_028f;
						}
						Log.Write(print: false, "Zone does not exist in dictionary, checking map Area");
						thisZone = position.GetMapArea();
						Log.Write(print: false, $"New Zone: {thisZone}");
						if (livery.Zones.ContainsKey(thisZone))
						{
							goto IL_028f;
						}
						Log.Write(print: false, "Map Area does not exist in dictionary, skipping");
						goto end_IL_01e3;
						IL_028f:
						if (livery.Zones[thisZone].Contains(liveryCurrent))
						{
							Log.Write(print: false, $"This vehicle already has livery specificed: {liveryCurrent}");
							continue;
						}
						int randomLivery = _rand.Next(livery.Zones[thisZone].Count);
						Log.Write(print: false, $"Random Livery selected: {livery.Zones[thisZone][randomLivery]}");
						v.Mods.Livery = livery.Zones[thisZone][randomLivery];
						Log.Write(print: true, "livery set sucessfully!");
						break;
						end_IL_01e3:;
					}
					catch (Exception message)
					{
						Log.Write(print: true, message);
					}
				}
			}
		}
		catch (Exception message2)
		{
			Log.Write(print: true, message2);
		}
	}

	private void CleanDictionary()
	{
		try
		{
			CleanTime++;
			if (CleanTime == 3)
			{
				Vehicles.RemoveWhere((Vehicle x) => !x.Exists());
				Peds.RemoveWhere((Ped x) => !x.Exists());
			}
		}
		catch (Exception message)
		{
			Log.Write(print: true, message);
		}
	}

	private bool ParseXml()
	{
		string file = Path.Combine(cfgLocation, "LiveryChanger.xml");
		try
		{
			if (!File.Exists(file))
			{
				throw new Exception($"{file} does not exist!");
			}
			XElement LiveryChanger = XDocument.Load(file).Element("LiveryChanger");
			bool.TryParse(LiveryChanger.Attribute("Debug").Value, out Log.Debug);
			Log.Write(print: false, $"{file} found! Loading Livery Data...");
			foreach (XElement model in LiveryChanger.Element("Models").Elements("Model"))
			{
				LiveryInfo livery = new LiveryInfo();
				bool.TryParse(model.Attribute("IgnorePersistent").Value, out livery.IgnorePersistent);
				string modelName = model.Element("Name").Value;
				livery.Model = new Model(modelName);
				livery.Zones = new Dictionary<string, List<int>>(model.Element("Zones").Elements("Zone").Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement item in model.Element("Zones").Elements("Zone"))
				{
					string ZoneName = item.Element("Name").Value;
					if (!livery.Zones.ContainsKey(ZoneName))
					{
						livery.Zones.Add(ZoneName, new List<int>());
					}
					foreach (XElement item2 in item.Element("LiveryIndexes").Elements("Index"))
					{
						if (int.TryParse(item2.Value, out var indexInt))
						{
							livery.Zones[ZoneName].Add(indexInt);
						}
					}
					livery.Zones[ZoneName]?.TrimExcess();
				}
				_liveries.Add(livery);
			}
			_liveries?.TrimExcess();
			foreach (XElement ped in LiveryChanger.Element("Peds").Elements("Ped"))
			{
				Log.Write(print: true, "ped definition");
				PedInfo pedinfo = new PedInfo();
				bool.TryParse(ped.Attribute("IgnorePersistent").Value, out pedinfo.IgnorePersistent);
				string modelName2 = ped.Element("Name").Value;
				pedinfo.Model = new Model(modelName2);
				for (int i = 0; i < pedinfo.Races.Length; i++)
				{
					pedinfo.Races[i] = -1;
				}
				foreach (XElement race in ped.Element("HeadRaces").Elements("Drawable"))
				{
					int raceIndex = 0;
					int drawable = 0;
					if (race.Attribute("race") != null && int.TryParse(race.Attribute("race").Value, out raceIndex) && int.TryParse(race.Value, out drawable))
					{
						pedinfo.Races[raceIndex] = drawable;
					}
				}
				pedinfo.LiveryDependent = new Dictionary<Model, List<KeyValuePair<int, List<List<Texture>[]>>>>(ped.Element("LiveryDependents").Elements("LiveryDependent").Count());
				foreach (XElement item3 in ped.Element("LiveryDependents").Elements("LiveryDependent"))
				{
					string ModelName = item3.Attribute("model").Value;
					if (!pedinfo.LiveryDependent.ContainsKey(ModelName))
					{
						pedinfo.LiveryDependent.Add(ModelName, new List<KeyValuePair<int, List<List<Texture>[]>>>());
					}
					foreach (XElement livery2 in item3.Elements("Livery"))
					{
						int liveryIndex = -1;
						if (int.TryParse(livery2.Attribute("index").Value, out liveryIndex))
						{
							KeyValuePair<int, List<List<Texture>[]>> kvp = new KeyValuePair<int, List<List<Texture>[]>>(liveryIndex, new List<List<Texture>[]>());
							foreach (XElement set in livery2.Elements("ComponentSets"))
							{
								foreach (XElement cs in set.Elements("Components").Concat(set.Elements("Components")))
								{
									List<Texture>[] texlist = new List<Texture>[14];
									foreach (XElement component in cs.Elements("Component").Concat(cs.Elements("Prop")))
									{
										int race2 = 0;
										Texture texture = new Texture();
										if (int.TryParse(component.Attribute("index").Value, out var componentIndex))
										{
											if (component.Name == "Prop")
											{
												componentIndex = 12;
											}
											if (int.TryParse(component.Attribute("drawable").Value, out var drawable2))
											{
												texture.drawable = drawable2;
												foreach (XElement tex in component.Elements("Texture"))
												{
													if (int.TryParse(tex.Attribute("race").Value, out race2))
													{
														if (!texture.textures.ContainsKey(race2))
														{
															texture.textures[race2] = new List<int>();
														}
														if (int.TryParse(tex.Value, out var texIndex))
														{
															texture.textures[race2].Add(texIndex);
														}
													}
												}
												texture.textures[race2]?.TrimExcess();
												if (texlist[componentIndex] == null)
												{
													texlist[componentIndex] = new List<Texture>();
												}
												texlist[componentIndex].Add(texture);
											}
											texlist[componentIndex]?.TrimExcess();
										}
										kvp.Value.Add(texlist);
									}
									kvp.Value?.TrimExcess();
								}
							}
							pedinfo.LiveryDependent[ModelName].Add(kvp);
						}
						pedinfo.LiveryDependent[ModelName]?.TrimExcess();
					}
				}
				pedinfo.Zones = new Dictionary<string, List<List<Texture>[]>>(ped.Element("Zones").Elements("Zone").Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement item4 in ped.Element("Zones").Elements("Zone"))
				{
					string ZoneName2 = item4.Element("Name").Value;
					if (!pedinfo.Zones.ContainsKey(ZoneName2))
					{
						pedinfo.Zones.Add(ZoneName2, new List<List<Texture>[]>());
					}
					foreach (XElement set2 in item4.Elements("ComponentSets"))
					{
						foreach (XElement cs2 in set2.Elements("Components").Concat(set2.Elements("Components")))
						{
							List<Texture>[] texlist2 = new List<Texture>[14];
							foreach (XElement component2 in cs2.Elements("Component").Concat(cs2.Elements("Prop")))
							{
								int drawable3 = 0;
								int race3 = 0;
								Texture texture2 = new Texture();
								if (!int.TryParse(component2.Attribute("index").Value, out var componentIndex2) || !int.TryParse(component2.Attribute("drawable").Value, out drawable3))
								{
									continue;
								}
								if (component2.Name == "Prop")
								{
									componentIndex2 = 12;
								}
								texture2.drawable = drawable3;
								foreach (XElement tex2 in component2.Elements("Texture"))
								{
									if (int.TryParse(tex2.Attribute("race").Value, out race3))
									{
										if (!texture2.textures.ContainsKey(race3))
										{
											texture2.textures[race3] = new List<int>();
										}
										if (int.TryParse(tex2.Value, out var texIndex2))
										{
											texture2.textures[race3].Add(texIndex2);
										}
									}
								}
								texture2.textures[race3]?.TrimExcess();
								if (texlist2[componentIndex2] == null)
								{
									texlist2[componentIndex2] = new List<Texture>();
								}
								texlist2[componentIndex2].Add(texture2);
							}
							List<Texture>[] array = texlist2;
							for (int j = 0; j < array.Length; j++)
							{
								array[j]?.TrimExcess();
							}
							pedinfo.Zones[ZoneName2].Add(texlist2);
						}
					}
					pedinfo.Zones[ZoneName2]?.TrimExcess();
				}
				_peds.Add(pedinfo);
			}
			_peds?.TrimExcess();
			Log.Write(print: true, $"{_peds.Count} ped definitions loaded");
			return true;
		}
		catch (Exception message)
		{
			Log.Write(print: true, message);
			return false;
		}
	}
}
