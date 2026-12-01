using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using GTA;
using GTA.Math;
using SixStar.Enums;
using SixStar.Helpers;
using SixStar.Objects;

namespace SixStar;

public static class ReadXML
{
	private const string ResponseAI = "ResponseAI";

	private const string ResponsePeds = "ResponsePeds";

	private const string ResponseProps = "ResponseProps";

	private const string ResponseVehicles = "ResponseVehicles";

	private const string ResponseRoadblocks = "ResponseRoadblocks";

	private const string ResponseLoadouts = "ResponseLoadouts";

	private const string ResponseLocations = "ResponseLocations";

	private const string ResponseDispatchLocations = "ResponseDispatchLocations";

	private const string ResponseDispatchGroups = "ResponseDispatchGroups";

	private const string ResponseSpawnInfo = "ResponseSpawnInfo";

	private const string ResponseZones = "ResponseZones";

	private const string VehicleGroups = "VehicleGroups";

	private const string VehicleClasses = "VehicleClass";

	private const string ScriptReplacements = "ScriptReplacements";

	private static readonly string[] Elementarray = new string[10] { "OneStar", "TwoStar", "ThreeStar", "FourStar", "FiveStar", "SixStar", "SevenStar", "EightStar", "NineStar", "TenStar" };

	private static Dictionary<string, WeightedList<string>> GetReplacementList(XElement element)
	{
		Dictionary<string, WeightedList<string>> list = new Dictionary<string, WeightedList<string>>();
		if (element == null)
		{
			return list;
		}
		foreach (XElement entry in element.Elements("Replacement"))
		{
			string orig = entry.Element("From")?.Value;
			if (orig == null)
			{
				Log.Write(print: true, Log.Level.ERROR, "GetReplacementList", $"A replacement has no 'From' element. Tag: {element.Name}");
				continue;
			}
			if (entry.Elements("To").Count() == 0)
			{
				Log.Write(print: true, Log.Level.ERROR, "GetReplacementList", "Replacement for " + orig + " has no 'To' elements");
				continue;
			}
			WeightedList<string> wlist = new WeightedList<string>();
			foreach (XElement repl in entry.Elements("To"))
			{
				if (repl.Attribute("Multi") == null || !int.TryParse(repl.Attribute("Multi").Value, out var multi))
				{
					multi = 1;
				}
				wlist.Add(repl.Value, multi);
			}
			list[orig] = wlist;
		}
		return list;
	}

	private static Dictionary<string, string> GetReplacementListNoMultis(XElement element)
	{
		Dictionary<string, string> list = new Dictionary<string, string>();
		if (element == null)
		{
			return list;
		}
		foreach (XElement entry in element.Elements("Replacement"))
		{
			string orig = entry.Element("From")?.Value;
			if (orig == null)
			{
				Log.Write(print: true, Log.Level.ERROR, "GetReplacementList", $"A replacement has no 'From' element. Tag: {element.Name}");
			}
			else if (entry.Elements("To").Count() != 1)
			{
				Log.Write(print: true, Log.Level.ERROR, "GetReplacementList", "Replacement for " + orig + " has either no or too many 'To' elements");
			}
			else
			{
				list[orig] = entry.Element("To").Value;
			}
		}
		return list;
	}

	private static Dictionary<(string, string), WeightedList<string>> GetReplacementList(XElement element, string arg1)
	{
		Dictionary<(string, string), WeightedList<string>> list = new Dictionary<(string, string), WeightedList<string>>();
		if (element == null)
		{
			return list;
		}
		foreach (XElement entry in element.Elements("Replacement"))
		{
			string orig = entry.Element("From")?.Value;
			if (orig == null)
			{
				Log.Write(print: true, Log.Level.ERROR, "GetReplacementList", "A replacement has no 'From' element");
				continue;
			}
			string arg1val = entry.Attribute(arg1)?.Value ?? "";
			if (entry.Elements("To").Count() == 0)
			{
				Log.Write(print: true, Log.Level.ERROR, "GetReplacementList", "Replacement for " + orig + " has no 'To' elements");
				continue;
			}
			WeightedList<string> wlist = new WeightedList<string>();
			foreach (XElement repl in entry.Elements("To"))
			{
				if (repl.Attribute("Multi") == null || !int.TryParse(repl.Attribute("Multi").Value, out var multi))
				{
					multi = 1;
				}
				wlist.Add(repl.Value, multi);
			}
			list[(orig, arg1val)] = wlist;
		}
		return list;
	}

	public static void GetScriptReplacements()
	{
		string xmlfileString = "ScriptReplacements*.xml";
		Log.Write(print: false, Log.Level.INFO, "ScriptReplacements", "Getting Script Replacements XML...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(print: false, Log.Level.INFO, "ScriptReplacements", file + " found! Loading ScriptReplacements Data...");
				foreach (XElement script in XDocument.Load(file).Element("SixStarResponse").Elements("ScriptReplacementSets")
					.Elements("Set"))
				{
					try
					{
						if (script.Element("ScriptName")?.Value == null)
						{
							Log.Write(print: true, Log.Level.ERROR, "ScriptReplacements", "A set is missing a script name");
							continue;
						}
						ScriptReplacementSet scriptReplacementSet = new ScriptReplacementSet(script.Element("ScriptName").Value.ToLowerInvariant());
						scriptReplacementSet.CreatePed = GetReplacementList(script.Element("CreatePed"));
						scriptReplacementSet.CreateVehicle = GetReplacementList(script.Element("CreateVehicle"));
						scriptReplacementSet.GiveWeaponToPed = GetReplacementList(script.Element("GiveWeaponToPed"));
						scriptReplacementSet.IsVehicleModel = GetReplacementList(script.Element("IsVehicleModel"));
						scriptReplacementSet.GetEntityModel = GetReplacementListNoMultis(script.Element("GetEntityModel"));
						scriptReplacementSet.SetCurrentPedWeapon = GetReplacementList(script.Element("SetCurrentPedWeapon"));
						scriptReplacementSet.RegisterEntityForCutscene = GetReplacementList(script.Element("RegisterEntityForCutscene"));
						scriptReplacementSet.ModelManagement = GetReplacementList(script.Element("ModelManagement"));
						scriptReplacementSet.CreatePedInVehicle = GetReplacementList(script.Element("CreatePedInsideVehicle"), "Vehicle");
						scriptReplacementSet.SetPedComponentVar = GetReplacementList(script.Element("SetPedComponentVariation"), "Ped");
						ScriptReplacementSet set = scriptReplacementSet;
						Storage.ScriptReplacementSets.Add(set);
					}
					catch (Exception arg)
					{
						Log.Write(print: true, Log.Level.ERROR, "ScriptReplacements", $"ERROR: {arg}");
					}
				}
				Log.Write(print: false, Log.Level.INFO, "ScriptReplacements", string.Format("{0} loaded. {1} sets added", "ScriptReplacements", Storage.ScriptReplacementSets.Count));
				return;
			}
			catch (Exception arg2)
			{
				Log.Write(print: true, Log.Level.ERROR, "ScriptReplacements", $"ERROR: {arg2}");
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "ScriptReplacements", "ERROR! ScriptReplacements xml does not exist or failed to load");
	}

	public static void GetLoadOutData()
	{
		string xmlfileString = "ResponseLoadouts*.xml";
		Log.Write(print: false, Log.Level.INFO, "ResponseLoadouts", "Getting Loadout XML...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(print: false, Log.Level.DEBUG, "ResponseLoadouts", file + " found! Loading Loadout Data...");
				XDocument xDocument = XDocument.Load(file);
				Storage.LoadoutDictionary = new Dictionary<string, LoadoutInfo>(xDocument.Element("SixStarResponse").Elements("Loadouts").Elements("Loadout")
					.Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement loadout in xDocument.Element("SixStarResponse").Elements("Loadouts").Elements("Loadout"))
				{
					try
					{
						LoadoutInfo linfo = new LoadoutInfo(loadout.Element("Tag").Value.ToLowerInvariant());
						foreach (XElement wepSet in loadout.Element("WeaponSets").Elements("WeaponSet"))
						{
							WeaponSet ws = new WeaponSet
							{
								Weapons = new WeightedList<WeaponInfo>()
							};
							if (wepSet.Attribute("PassengerOnly") == null || !bool.TryParse(wepSet.Attribute("PassengerOnly").Value, out ws.PassengerOnly))
							{
								ws.PassengerOnly = false;
							}
							if (wepSet.Attribute("DoNotSpawnAmbiently") == null || !bool.TryParse(wepSet.Attribute("DoNotSpawnAmbiently").Value, out ws.DoNotSpawnAmbiently))
							{
								ws.DoNotSpawnAmbiently = false;
							}
							foreach (XElement weapon in wepSet.Elements("Weapon"))
							{
								if (weapon.Element("Model").Value.Equals("None", StringComparison.InvariantCultureIgnoreCase))
								{
									continue;
								}
								int modelHash = weapon.Element("Model").Value.ToHash();
								if (!int.TryParse(weapon.Element("Ammo").Value, out var ammo))
								{
									ammo = 5000;
								}
								if (weapon.Attribute("Multi") == null || !int.TryParse(weapon.Attribute("Multi").Value, out var multi))
								{
									multi = 1;
								}
								WeaponInfo ssrweapon = new WeaponInfo(modelHash, ammo);
								foreach (XElement attachment in weapon.Element("Attachments").Elements("Attachment"))
								{
									ssrweapon.AddComponent(attachment.Value, attachment.Attribute("Chance").Value);
								}
								ws.AddWeapon(ssrweapon, multi);
							}
							ws.Weapons.TrimExcess();
							linfo.WeaponSets.Add(ws);
						}
						linfo.WeaponSets.TrimExcess();
						if (loadout.Element("WeaponSets").Attribute("RemoveAllWeapons") != null)
						{
							linfo.RemoveAllWeapons = bool.TryParse(loadout.Element("WeaponSets").Attribute("RemoveAllWeapons").Value, out var _);
						}
						if (!Storage.LoadoutDictionary.TryAdd(linfo.Tag, linfo))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseLoadouts", "A LoadoutInfo with Tag " + linfo.Tag + " was already added in the list!");
						}
					}
					catch (Exception arg)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseLoadouts", $"Unable to add loadout. : {arg}");
					}
				}
				Log.Write(print: false, Log.Level.INFO, "ResponseLoadouts", $"Loadouts Data loaded, {Storage.LoadoutDictionary.Count} Loadouts available to spawn.");
				return;
			}
			catch (Exception arg2)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponseLoadouts", $"Unable to add loadouts. : {arg2}");
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "ResponseLoadouts", "ERROR! ResponseLoadouts xml does not exist or failed to load!");
	}

	public static BlipInfo? ParseBlipInfo(XElement element)
	{
		if (!element.HasElements)
		{
			return null;
		}
		BlipInfo bi = default(BlipInfo);
		if (element.Element("Sprite") != null && Enum.TryParse<BlipSprite>(element.Element("Sprite").Value, ignoreCase: true, out var v))
		{
			bi.Sprite = v;
		}
		if (element.Element("Color") != null && Enum.TryParse<BlipColor>(element.Element("Color").Value, ignoreCase: true, out var v2))
		{
			bi.Color = v2;
		}
		if (element.Element("Color2") != null && Enum.TryParse<BlipColor>(element.Element("Color2").Value, ignoreCase: true, out var v3))
		{
			bi.Color2 = v3;
		}
		if (element.Element("Flash") != null && bool.TryParse(element.Element("Flash").Value, out var v4))
		{
			bi.FlashBlip = v4;
		}
		if (element.Element("Rotate") != null && bool.TryParse(element.Element("Rotate").Value, out var v5))
		{
			bi.RotateBlip = v5;
		}
		if (element.Element("ShowOnLegend") != null && bool.TryParse(element.Element("ShowOnLegend").Value, out var v6))
		{
			bi.ShowOnLegend = v6;
		}
		if (element.Element("Text") != null)
		{
			bi.Text = element.Element("Text").Value;
		}
		if (element.Element("Alpha") != null && int.TryParse(element.Element("Alpha").Value, out var v7))
		{
			bi.Alpha = v7;
		}
		if (element.Element("Size") != null && float.TryParse(element.Element("Size").Value, out var s))
		{
			bi.Size = s;
		}
		bi.Color = ((bi.Color == BlipColor.Blue) ? new BlipColor?(BlipColor.Blue2) : bi.Color);
		bi.Color2 = ((bi.Color2 == BlipColor.Blue) ? new BlipColor?(BlipColor.Blue2) : bi.Color2);
		return bi;
	}

	public static void GetPedData()
	{
		string xmlfileString = "ResponsePeds*.xml";
		Log.Write(print: false, Log.Level.INFO, "ResponsePeds", "Getting Ped XML...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(print: false, Log.Level.DEBUG, "ResponsePeds", file + " found! Loading Ped Data...");
				XDocument xDocument = XDocument.Load(file);
				Storage.PedSpawnInfoDictionary = new Dictionary<string, PedSpawnInfo>(xDocument.Element("SixStarResponse").Elements("Peds").Elements("Ped")
					.Count(), StringComparer.InvariantCultureIgnoreCase);
				Storage.PedSpawnInfoModelDictionary = new Dictionary<Model, PedSpawnInfo>(xDocument.Element("SixStarResponse").Elements("Peds").Elements("Ped")
					.Count());
				foreach (XElement ped in xDocument.Element("SixStarResponse").Elements("Peds").Elements("Ped"))
				{
					try
					{
						PedSpawnInfo pinfo = new PedSpawnInfo(ped.Element("Tag").Value.ToLowerInvariant(), ped.Element("Model").Value);
						XElement blipIcon = ped.Element("BlipIcon");
						if (blipIcon != null)
						{
							pinfo.BlipInfo = ParseBlipInfo(blipIcon);
						}
						if (int.TryParse(ped.Element("Health").Value, out var i2))
						{
							pinfo.Health = i2;
						}
						if (int.TryParse(ped.Element("Armor").Value, out i2))
						{
							pinfo.Armor = i2;
						}
						if (ped.Element("ArmorIfComponent") != null)
						{
							pinfo.ArmorIfComponent = new List<PedSpawnInfo.ArmorPedComponent>(ped.Element("ArmorIfComponent").Elements("Item").Count());
							foreach (XElement aic in ped.Element("ArmorIfComponent").Elements("Item"))
							{
								if (int.TryParse(aic.Element("ComponentID").Value, out var comp))
								{
									if (!int.TryParse(aic.Element("DrawableID").Value, out var draw))
									{
										draw = -1;
									}
									if (!int.TryParse(aic.Element("Armor").Value, out var armor))
									{
										armor = 0;
									}
									pinfo.ArmorIfComponent.Add(new PedSpawnInfo.ArmorPedComponent
									{
										Component = (PedComponentType)comp,
										Drawable = draw,
										Armor = armor
									});
								}
							}
						}
						foreach (XElement loadout in ped.Element("Loadout").Elements("Tag"))
						{
							if (!Storage.LoadoutDictionary.TryGetValue(loadout.Value, out var linfo))
							{
								Log.Write(print: true, Log.Level.ERROR, "ResponsePeds", pinfo.Tag + ": LoadoutInfo with Tag " + loadout.Value + " doesn't exist inside ResponseLoadouts.xml!");
							}
							else
							{
								pinfo.Loadout = linfo;
							}
						}
						pinfo.PedComponents = new Dictionary<PedComponentType, PedComponentInfo>(ped.Element("PedComponents").Elements("Component").Count());
						foreach (XElement pedcomp in ped.Element("PedComponents").Elements("Component"))
						{
							if (!int.TryParse(pedcomp.Element("ComponentID").Value, out var comp2))
							{
								Log.Write(print: true, Log.Level.ERROR, "PedComponents", "Model: " + pinfo.ModelName + " has an invalid or blank component!");
							}
							else
							{
								pinfo.PedComponents[(PedComponentType)comp2] = ParseComponentData(pedcomp);
							}
						}
						foreach (XElement item in ped.Element("RandomPedComponents").Elements("RandomPedComponent"))
						{
							List<KeyValuePair<PedComponentType, PedComponentInfo>> randomCompDict = new List<KeyValuePair<PedComponentType, PedComponentInfo>>(item.Elements("Component").Count());
							foreach (XElement pedcomp2 in item.Elements("Component"))
							{
								if (!int.TryParse(pedcomp2.Element("ComponentID").Value, out var comp3))
								{
									Log.Write(print: true, Log.Level.ERROR, "RandomPedComponents", "Model: " + pinfo.ModelName + " has an invalid or blank component!");
								}
								else
								{
									randomCompDict.Add(new KeyValuePair<PedComponentType, PedComponentInfo>((PedComponentType)comp3, ParseComponentData(pedcomp2)));
								}
							}
							PedSpawnInfo.RandomPedComponent pedObject = new PedSpawnInfo.RandomPedComponent
							{
								RandomComponents = randomCompDict
							};
							pinfo.RandomPedComponents.Add(pedObject);
						}
						foreach (XElement restrictcomp in ped.Element("RestrictPedComponents").Elements("RestrictPedComponent"))
						{
							Dictionary<PedComponentType, PedComponentInfo> restrictedDict = new Dictionary<PedComponentType, PedComponentInfo>(restrictcomp.Element("Restrict").Elements("Component").Count());
							foreach (XElement pedcomp3 in restrictcomp.Element("Restrict").Elements("Component"))
							{
								if (!int.TryParse(pedcomp3.Element("ComponentID").Value, out var comp4))
								{
									Log.Write(print: true, Log.Level.ERROR, "RestrictPedComponents", "Model: " + pinfo.ModelName + " has an invalid or blank component!");
								}
								else
								{
									restrictedDict[(PedComponentType)comp4] = ParseComponentData(pedcomp3);
								}
							}
							List<KeyValuePair<PedComponentType, PedComponentInfo>> randomDict = new List<KeyValuePair<PedComponentType, PedComponentInfo>>(restrictcomp.Element("ReplaceWith").Elements("Component").Count());
							foreach (XElement pedcomp4 in restrictcomp.Element("ReplaceWith").Elements("Component"))
							{
								if (!int.TryParse(pedcomp4.Element("ComponentID").Value, out var comp5))
								{
									Log.Write(print: true, Log.Level.ERROR, "ReplaceWithComponent", "Model: " + pinfo.ModelName + " has an invalid or blank component!");
								}
								else
								{
									randomDict.Add(new KeyValuePair<PedComponentType, PedComponentInfo>((PedComponentType)comp5, ParseComponentData(pedcomp4)));
								}
							}
							PedSpawnInfo.RestrictPedComponent pedObject2 = new PedSpawnInfo.RestrictPedComponent
							{
								RestrictedComponents = restrictedDict,
								ReplaceWithComponents = randomDict
							};
							pinfo.RestrictPedComponents.Add(pedObject2);
						}
						foreach (XElement weathercomp in ped.Element("WeatherPedComponents").Elements("Component"))
						{
							if (!int.TryParse(weathercomp.Element("ComponentID").Value, out var comp6))
							{
								Log.Write(print: true, Log.Level.ERROR, "WeatherPedComponent", "Model: " + pinfo.ModelName + " has an invalid or blank component!");
								continue;
							}
							PedSpawnInfo.WeatherPedComponent pedObject3 = new PedSpawnInfo.WeatherPedComponent
							{
								WeatherComponent = new KeyValuePair<PedComponentType, PedComponentInfo>((PedComponentType)comp6, ParseComponentData(weathercomp))
							};
							pinfo.WeatherPedComponents.Add(pedObject3);
						}
						pinfo.PedProps = new Dictionary<PedPropAnchorPoint, PedPropInfo>(ped.Element("PedProps").Elements("Prop").Count());
						foreach (XElement pedprop in ped.Element("PedProps").Elements("Prop"))
						{
							if (int.TryParse(pedprop.Element("ComponentID").Value, out var comp7))
							{
								pinfo.PedProps[(PedPropAnchorPoint)comp7] = ParsePropData(pedprop);
							}
						}
						foreach (XElement item2 in ped.Element("RandomPedProps").Elements("RandomPedProp"))
						{
							List<KeyValuePair<PedPropAnchorPoint, PedPropInfo>> randomPropDict = new List<KeyValuePair<PedPropAnchorPoint, PedPropInfo>>(item2.Elements("Prop").Count());
							foreach (XElement pedprop2 in item2.Elements("Prop"))
							{
								if (int.TryParse(pedprop2.Element("ComponentID").Value, out var comp8))
								{
									randomPropDict.Add(new KeyValuePair<PedPropAnchorPoint, PedPropInfo>((PedPropAnchorPoint)comp8, ParsePropData(pedprop2)));
								}
							}
							PedSpawnInfo.RandomPedProp pedObject4 = new PedSpawnInfo.RandomPedProp
							{
								RandomProps = randomPropDict
							};
							pinfo.RandomPedProps.Add(pedObject4);
						}
						foreach (XElement restrictprop in ped.Element("RestrictPedProps").Elements("RestrictPedProp"))
						{
							Dictionary<PedPropAnchorPoint, PedPropInfo> restrictedDict2 = new Dictionary<PedPropAnchorPoint, PedPropInfo>(restrictprop.Element("Restrict").Elements("Prop").Count());
							foreach (XElement pedprop3 in restrictprop.Element("Restrict").Elements("Prop"))
							{
								if (int.TryParse(pedprop3.Element("ComponentID").Value, out var comp9))
								{
									restrictedDict2[(PedPropAnchorPoint)comp9] = ParsePropData(pedprop3);
								}
							}
							List<KeyValuePair<PedPropAnchorPoint, PedPropInfo>> randomDict2 = new List<KeyValuePair<PedPropAnchorPoint, PedPropInfo>>(restrictprop.Element("ReplaceWith").Elements("Prop").Count());
							foreach (XElement pedprop4 in restrictprop.Element("ReplaceWith").Elements("Prop"))
							{
								if (int.TryParse(pedprop4.Element("ComponentID").Value, out var comp10))
								{
									randomDict2.Add(new KeyValuePair<PedPropAnchorPoint, PedPropInfo>((PedPropAnchorPoint)comp10, ParsePropData(pedprop4)));
								}
							}
							PedSpawnInfo.RestrictPedProp pedObject5 = new PedSpawnInfo.RestrictPedProp
							{
								RestrictedProps = restrictedDict2,
								ReplaceWithProps = randomDict2
							};
							pinfo.RestrictPedProps.Add(pedObject5);
						}
						foreach (XElement weathercomp2 in ped.Element("WeatherPedProps").Elements("Prop"))
						{
							if (int.TryParse(weathercomp2.Element("ComponentID").Value, out var comp11))
							{
								PedSpawnInfo.WeatherPedProp pedObject6 = new PedSpawnInfo.WeatherPedProp
								{
									WeatherProp = new KeyValuePair<PedPropAnchorPoint, PedPropInfo>((PedPropAnchorPoint)comp11, ParsePropData(weathercomp2))
								};
								pinfo.WeatherPedProps.Add(pedObject6);
							}
						}
						XElement randPropElement = ped.Element("GenericRandomPedProps");
						if (randPropElement == null || !bool.TryParse(randPropElement.Value, out pinfo.GenericRandomProps))
						{
							pinfo.GenericRandomProps = false;
						}
						XElement jugElement = ped.Element("Juggernaut");
						if (jugElement == null || !bool.TryParse(jugElement.Value, out pinfo.Juggernaut))
						{
							pinfo.Juggernaut = false;
						}
						if (ped.Element("JuggernautType")?.Value.ToLowerInvariant() == "light")
						{
							pinfo.JuggernautType = JuggernautType.Light;
						}
						else
						{
							pinfo.JuggernautType = JuggernautType.Heavy;
						}
						XElement k9Element = ped.Element("K9");
						if (k9Element == null || !bool.TryParse(k9Element.Value, out pinfo.K9))
						{
							pinfo.K9 = false;
						}
						if (!Storage.PedSpawnInfoDictionary.TryAdd(pinfo.Tag, pinfo))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponsePeds", "A PedInfo with Tag " + pinfo.Tag + " was already added in the list!");
						}
						else
						{
							Storage.PedSpawnInfoModelDictionary[pinfo.Model] = pinfo;
						}
					}
					catch (Exception arg)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponsePeds", $"Unable to add ped. : {arg}");
					}
				}
				Log.Write(print: false, Log.Level.INFO, "ResponsePeds", $"Ped Data loaded, {Storage.PedSpawnInfoDictionary.Count} Peds available to spawn.");
				return;
			}
			catch (Exception arg2)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponsePeds", $"Unable to add peds. : {arg2}");
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "ResponsePeds", "ERROR! ResponsePeds xml does not exist or failed to load!");
		static PedComponentInfo ParseComponentData(XElement xElement)
		{
			if (!int.TryParse(xElement.Element("DrawableID")?.Value, out var draw2))
			{
				draw2 = -1;
			}
			if (!int.TryParse(xElement.Element("TextureID")?.Value, out var texture))
			{
				texture = -1;
			}
			if (!int.TryParse(xElement.Element("WeatherID")?.Value, out var weather))
			{
				weather = -4;
			}
			return new PedComponentInfo
			{
				Drawable = draw2,
				Texture = texture,
				Weather = (Weather)weather
			};
		}
		static PedPropInfo ParsePropData(XElement xElement)
		{
			int removeIfComp = -1;
			int removeIfDraw = -1;
			if (!int.TryParse(xElement.Element("DrawableID")?.Value, out var draw2))
			{
				draw2 = -1;
			}
			if (!int.TryParse(xElement.Element("TextureID")?.Value, out var texture))
			{
				texture = -1;
			}
			if (!int.TryParse(xElement.Element("WeatherID")?.Value, out var weather))
			{
				weather = -4;
			}
			if (draw2 == -1 && xElement.Attribute("RemoveIf") != null)
			{
				string[] array = xElement.Attribute("RemoveIf").Value.Split(',');
				if (!int.TryParse(array[0], out removeIfComp))
				{
					removeIfComp = -1;
				}
				if (!int.TryParse(array[1], out removeIfDraw))
				{
					removeIfDraw = -1;
				}
			}
			PedPropInfo propinfo = new PedPropInfo
			{
				Drawable = draw2,
				Texture = texture,
				Weather = (Weather)weather
			};
			if (removeIfComp > -1 && removeIfDraw > -1)
			{
				propinfo.RemoveIf = ((PedComponentType)removeIfComp, removeIfDraw);
			}
			return propinfo;
		}
	}

	public static void GetVehicleData()
	{
		string xmlfileString = "ResponseVehicles*.xml";
		Log.Write(print: false, Log.Level.INFO, "ResponseVehicles", "Getting Response Vehicle XML...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(print: false, Log.Level.INFO, "ResponseVehicles", file + " found! Loading Vehicle Data...");
				List<int> argb = new List<int>(4);
				XDocument oXml = XDocument.Load(file);
				int ambientCount = 0;
				int totalCount = 0;
				foreach (XElement element in oXml.Element("SixStarResponse").Elements("VehicleInfo").Elements("Vehicle"))
				{
					try
					{
						totalCount++;
						if (element.Attribute("MonitorAmbient") == null || !bool.TryParse(element.Attribute("MonitorAmbient").Value, out var addToAmbient))
						{
							addToAmbient = false;
						}
						if (addToAmbient)
						{
							ambientCount++;
						}
					}
					catch (Exception ex)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseVehicles", ex.Message);
					}
				}
				Storage.VehicleInfoDictionary = new Dictionary<string, VehicleSpawnInfo>(totalCount, StringComparer.InvariantCultureIgnoreCase);
				Storage.VehicleAmbientMonitor = new Dictionary<Model, VehicleSpawnInfo>(ambientCount);
				foreach (XElement element2 in oXml.Element("SixStarResponse").Elements("VehicleInfo").Elements("Vehicle"))
				{
					try
					{
						VehicleSpawnInfo vinfo = new VehicleSpawnInfo(element2.Element("Tag").Value.ToLowerInvariant(), element2.Element("Model").Value);
						XElement k9animation = element2.Element("K9Animation");
						if (k9animation != null)
						{
							vinfo.K9Animation = new CrClipDictionary(k9animation.Value);
						}
						if (element2.Element("VMS") != null)
						{
							bool.TryParse(element2.Element("VMS").Value, out vinfo.VMS);
						}
						XElement forceSirenHash = element2.Element("ForceSirenHash");
						if (forceSirenHash != null)
						{
							vinfo.ForceSirenHash = forceSirenHash.Value;
						}
						if (bool.TryParse(element2.Element("RandomLivery")?.Value, out var var))
						{
							vinfo.RandomLivery = (var ? VehicleSpawnInfo.LiveryMode.AlwaysRandomize : VehicleSpawnInfo.LiveryMode.NeverRandomize);
						}
						if (bool.TryParse(element2.Element("RandomColorVariation")?.Value, out var))
						{
							vinfo.RandomColorVariation = var;
						}
						XElement colorvariations = element2.Element("ColorVariations");
						if (colorvariations != null)
						{
							foreach (XElement item in colorvariations.Elements("Variation"))
							{
								if (int.TryParse(item.Value, out var x))
								{
									vinfo.ColorVariations.Add(x);
								}
							}
						}
						vinfo.ColorVariations.TrimExcess();
						XElement colorsets = element2.Element("VehicleColorSets");
						if (colorsets != null)
						{
							foreach (XElement item2 in colorsets.Elements("ColorSet"))
							{
								VehicleSpawnInfo.ColorSet colorset = default(VehicleSpawnInfo.ColorSet);
								if (int.TryParse(item2.Element("PrimaryColorIndex")?.Value, out var x2))
								{
									colorset.PrimaryColor = x2;
								}
								if (int.TryParse(item2.Element("SecondaryColorIndex")?.Value, out x2))
								{
									colorset.SecondaryColor = x2;
								}
								else
								{
									colorset.SecondaryColor = colorset.PrimaryColor;
								}
								if (int.TryParse(item2.Element("PearlescentColorIndex")?.Value, out x2))
								{
									colorset.PearlescentColor = x2;
								}
								if (int.TryParse(item2.Element("RimColorIndex")?.Value, out x2))
								{
									colorset.RimColor = x2;
								}
								if (int.TryParse(item2.Element("TrimColorIndex")?.Value, out x2))
								{
									colorset.TrimColor = x2;
								}
								vinfo.VehicleColorSets.Add(colorset);
							}
						}
						else if (element2.Element("ForceVehicleColorIndex") != null)
						{
							foreach (XElement item3 in element2.Element("ForceVehicleColorIndex").Elements("ColorIndex"))
							{
								if (int.TryParse(item3.Value, out var x3))
								{
									vinfo.VehicleColorSets.Add(new VehicleSpawnInfo.ColorSet
									{
										PrimaryColor = x3,
										SecondaryColor = x3
									});
								}
							}
						}
						vinfo.VehicleColorSets.TrimExcess();
						XElement customcolorsets = element2.Element("CustomColorSets");
						if (customcolorsets != null)
						{
							foreach (XElement set in customcolorsets.Elements("ColorSet"))
							{
								VehicleSpawnInfo.CustomColorSet colorset2 = default(VehicleSpawnInfo.CustomColorSet);
								argb.Clear();
								if (set.Element("PrimaryARGBColor") != null)
								{
									string[] array = set.Element("PrimaryARGBColor").Value.Split(',');
									int x4;
									for (int j = 0; j < array.Length && int.TryParse(array[j], out x4); j++)
									{
										if (argb.Count >= 4)
										{
											break;
										}
										argb.Add(x4);
									}
								}
								if (argb.Count >= 4)
								{
									colorset2.PrimaryColor = Color.FromArgb(argb[0], argb[1], argb[2], argb[3]);
								}
								argb.Clear();
								if (set.Element("SecondaryARGBColor") != null)
								{
									string[] array = set.Element("SecondaryARGBColor").Value.Split(',');
									int x5;
									for (int j = 0; j < array.Length && int.TryParse(array[j], out x5); j++)
									{
										if (argb.Count >= 4)
										{
											break;
										}
										argb.Add(x5);
									}
								}
								if (argb.Count >= 4)
								{
									colorset2.SecondaryColor = Color.FromArgb(argb[0], argb[1], argb[2], argb[3]);
								}
								else
								{
									colorset2.SecondaryColor = colorset2.PrimaryColor;
								}
								vinfo.CustomColorSets.Add(colorset2);
							}
						}
						else if (element2.Element("PrimaryARGBColor") != null)
						{
							argb.Clear();
							string[] array = element2.Element("PrimaryARGBColor").Value.Split(',');
							for (int j = 0; j < array.Length; j++)
							{
								if (int.TryParse(array[j], out var x6))
								{
									argb.Add(x6);
									continue;
								}
								argb.Clear();
								break;
							}
							if (argb.Count == 4)
							{
								vinfo.CustomColorSets.Add(new VehicleSpawnInfo.CustomColorSet
								{
									PrimaryColor = Color.FromArgb(argb[0], argb[1], argb[2], argb[3]),
									SecondaryColor = Color.FromArgb(argb[0], argb[1], argb[2], argb[3])
								});
							}
						}
						vinfo.CustomColorSets.TrimExcess();
						XElement liveries = element2.Element("VehicleLiveries");
						if (liveries != null)
						{
							foreach (XElement set2 in liveries.Elements("Livery"))
							{
								if (int.TryParse(set2.Value, out var x7))
								{
									if (int.TryParse(set2.Attribute("Variation")?.Value, out var v))
									{
										vinfo.Liveries.Add(new KeyValuePair<int, int>(x7, v));
									}
									else
									{
										vinfo.Liveries.Add(new KeyValuePair<int, int>(x7, -1));
									}
								}
							}
						}
						vinfo.Liveries.TrimExcess();
						XElement blipInfo = element2.Element("BlipInfo");
						if (blipInfo != null)
						{
							vinfo.BlipInfo = ParseBlipInfo(blipInfo);
						}
						XElement gunnerBlip = element2.Element("GunnerBlipInfo");
						if (gunnerBlip != null)
						{
							vinfo.GunnerBlipInfo = ParseBlipInfo(gunnerBlip);
						}
						XElement extras = element2.Element("Extras");
						if (extras != null)
						{
							foreach (XElement item4 in extras.Elements("Extra"))
							{
								int.TryParse(item4.Value, out var number);
								vinfo.Extras.Add(new KeyValuePair<int, bool>(number, value: true));
							}
						}
						vinfo.Extras.TrimExcess();
						XElement modkits = element2.Element("Modkits");
						if (modkits != null)
						{
							foreach (XElement item5 in modkits.Elements("Modkit"))
							{
								int ModType = int.Parse(item5.Attribute("ModType").Value);
								int Mod = int.Parse(item5.Attribute("Mod").Value);
								vinfo.Modkits.Add(new KeyValuePair<int, int>(ModType, Mod));
							}
						}
						vinfo.Modkits.TrimExcess();
						if (element2.Element("BulletProofTires") != null)
						{
							bool.TryParse(element2.Element("BulletProofTires").Value, out vinfo.BulletProofTires);
						}
						XElement modkitcolors = element2.Element("ModkitColorSets");
						if (modkitcolors != null)
						{
							foreach (XElement item6 in modkitcolors.Elements("ColorSet"))
							{
								VehicleSpawnInfo.ModkitColorSet colorset3 = default(VehicleSpawnInfo.ModkitColorSet);
								XElement primarycolor = item6.Element("PrimaryColor");
								if (primarycolor != null)
								{
									if (int.TryParse(primarycolor.Attribute("PaintType")?.Value, out var x8))
									{
										colorset3.PrimaryPaintType = x8;
									}
									if (int.TryParse(primarycolor.Attribute("ColorIndex")?.Value, out x8))
									{
										colorset3.PrimaryColor = x8;
									}
									if (int.TryParse(primarycolor.Attribute("PearlescentIndex")?.Value, out x8))
									{
										colorset3.PrimaryPearlescentColor = x8;
									}
								}
								XElement secondarycolor = item6.Element("SecondaryColor");
								if (secondarycolor != null)
								{
									if (int.TryParse(secondarycolor.Attribute("PaintType")?.Value, out var x9))
									{
										colorset3.SecondaryPaintType = x9;
									}
									if (int.TryParse(secondarycolor.Attribute("ColorIndex")?.Value, out x9))
									{
										colorset3.SecondaryColor = x9;
									}
								}
								else
								{
									colorset3.SecondaryColor = colorset3.PrimaryColor;
								}
								vinfo.ModkitColorSets.Add(colorset3);
							}
						}
						vinfo.ModkitColorSets.TrimExcess();
						if (bool.TryParse(element2.Attribute("MonitorAmbient")?.Value, out var addToAmbient2) & addToAmbient2)
						{
							Storage.VehicleAmbientMonitor.TryAdd(vinfo.Model, vinfo);
						}
						if (int.TryParse(element2.Element("Passengers").Value, out var i2))
						{
							vinfo.MaxPassengers = i2;
						}
						XElement licenseplateindex = element2.Element("LicensePlateIndex") ?? element2.Element("ForceLicensePlateIndex");
						if (licenseplateindex != null && int.TryParse(licenseplateindex.Value, out i2))
						{
							vinfo.LicensePlateIndex = i2;
						}
						XElement gunnerseats = element2.Element("GunnerSeats");
						if (gunnerseats != null && !gunnerseats.IsEmpty)
						{
							foreach (XElement gunnerseat in element2.Element("GunnerSeats").Elements("GunnerSeat"))
							{
								vinfo.GunnerSeats.Add((VehicleSeat)int.Parse(gunnerseat.Value));
							}
							vinfo.GunnerAccuracy = int.Parse(gunnerseats.Element("GunnerAccuracy").Value);
							vinfo.GunnerShootRate = int.Parse(gunnerseats.Element("GunnerShootRate").Value);
							vinfo.GunnerFiringPattern = (FiringPattern)gunnerseats.Element("GunnerFiringPattern").Value.ToHash();
						}
						vinfo.GunnerSeats.TrimExcess();
						if (element2.Element("ParatrooperPeds") != null)
						{
							vinfo.ParatrooperPeds = new WeightedList<PedSpawnInfo>();
							foreach (XElement ele in element2.Element("ParatrooperPeds").Elements("Ped"))
							{
								if (!Storage.PedSpawnInfoDictionary.TryGetValue(ele.Value, out var pinfo))
								{
									Log.Write(print: true, Log.Level.ERROR, "ResponseVehicles", vinfo.Tag + ": PedInfo with Tag " + ele.Value + " doesn't exist inside ResponsePeds.xml!");
									continue;
								}
								if (!int.TryParse(ele.Attribute("Multi").Value, out var multi))
								{
									multi = 1;
								}
								vinfo.ParatrooperPeds.Add(pinfo, multi);
							}
						}
						XElement paratrooperamount = element2.Element("ParatrooperAmount");
						if (paratrooperamount != null && !paratrooperamount.IsEmpty)
						{
							vinfo.ParatrooperAmount = int.Parse(element2.Element("ParatrooperAmount").Value);
						}
						XElement parachutetintindex = element2.Element("ParachuteTintIndex");
						if (parachutetintindex != null && !parachutetintindex.IsEmpty)
						{
							vinfo.ParachuteTintIndex = int.Parse(element2.Element("ParachuteTintIndex").Value);
						}
						WeightedList<PedSpawnInfo> unassignedPeds = new WeightedList<PedSpawnInfo>();
						vinfo.Peds = new Dictionary<VehicleSeat, WeightedList<PedSpawnInfo>>(element2.Element("Peds").Elements("Ped").Count());
						foreach (XElement ele2 in element2.Element("Peds").Elements("Ped"))
						{
							if (!Storage.PedSpawnInfoDictionary.TryGetValue(ele2.Value, out var pinfo2))
							{
								Log.Write(print: true, Log.Level.ERROR, "ResponseVehicles", vinfo.Tag + ": PedInfo with Tag " + ele2.Value + " doesn't exist inside ResponsePeds.xml!");
								continue;
							}
							if (!int.TryParse(ele2.Attribute("Multi").Value, out var multi2))
							{
								multi2 = 1;
							}
							if (int.TryParse(ele2.Attribute("Seat").Value, out var seatid))
							{
								VehicleSeat seat = (VehicleSeat)seatid;
								if (!vinfo.Peds.ContainsKey(seat))
								{
									vinfo.Peds.Add(seat, new WeightedList<PedSpawnInfo>());
								}
								vinfo.Peds[seat].Add(pinfo2, multi2);
							}
							else
							{
								unassignedPeds.Add(pinfo2, multi2);
							}
							vinfo.PedModels.Add(pinfo2.ModelName);
						}
						if (unassignedPeds.Count > 0)
						{
							while (vinfo.Peds.Count < vinfo.MaxPassengers)
							{
								for (int seatId = -1; seatId <= vinfo.MaxPassengers - 2; seatId++)
								{
									VehicleSeat seat2 = (VehicleSeat)seatId;
									if (!vinfo.Peds.ContainsKey(seat2))
									{
										vinfo.Peds.Add(seat2, unassignedPeds);
										break;
									}
								}
							}
						}
						vinfo.Peds = vinfo.Peds.TrimExcess();
						if (int.TryParse(element2.Element("DespawnDistance").Value, out i2))
						{
							vinfo.DespawnDistance = i2;
						}
						bool addToPopList;
						if (!Storage.VehicleInfoDictionary.TryAdd(vinfo.Tag, vinfo))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseVehicles", "A VehicleInfo with Tag " + vinfo.Tag + " was already added in the list!");
						}
						else if (bool.TryParse(element2.Element("PopEdit").Value, out addToPopList) && addToPopList && vinfo.MaxPassengers > 1)
						{
							vinfo.ModifyPopCycle = true;
							Storage.VehicleAmbientMonitor.TryAdd(vinfo.Model, vinfo);
						}
					}
					catch (Exception ex2)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseVehicles", ex2.Message);
					}
				}
				Log.Write(print: false, Log.Level.INFO, "ResponseVehicles", $"Vehicle Data loaded, {Storage.VehicleInfoDictionary.Count} vehicles available to spawn...");
				return;
			}
			catch (Exception arg)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponseVehicles", $"ERROR: {arg}");
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "ResponseVehicles", "ERROR! ResponseVehicles xml does not exist or failed to load!");
	}

	public static void GetAiData()
	{
		string xmlfileString = "ResponseAI*.xml";
		Log.Write(print: false, Log.Level.INFO, "ResponseAI", "Getting AI XML...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(print: false, Log.Level.INFO, "ResponseAI", file + " found! Loading AI Data...");
				XDocument oXml = XDocument.Load(file);
				int capacity = oXml.Element("SixStarResponse").Element("Types").Elements("AI")
					.Count();
				Storage.AIScriptIntervals = new Dictionary<string, int>(capacity, StringComparer.InvariantCultureIgnoreCase);
				Storage.AIPhases = new Dictionary<string, int>(capacity, StringComparer.InvariantCultureIgnoreCase);
				Storage.AIDictionary = new Dictionary<Model, VehicleAIInfo>(oXml.Element("SixStarResponse").Elements("VehicleAI").Elements("AI")
					.Count());
				foreach (XElement item in oXml.Element("SixStarResponse").Element("Types").Elements("AI"))
				{
					string type = item.Attribute("Type").Value;
					if (!int.TryParse(item.Element("CheckInterval").Value, out var interval))
					{
						interval = 1000;
					}
					if (!int.TryParse(item.Element("Phases").Value, out var phase))
					{
						phase = 5;
					}
					Storage.AIPhases[type] = phase;
					Storage.AIScriptIntervals[type] = interval;
				}
				foreach (XElement e in oXml.Element("SixStarResponse").Elements("VehicleAI").Elements("AI"))
				{
					try
					{
						VehicleAIInfo ai = new VehicleAIInfo(e.Element("Model").Value.ToHash());
						if (!Enum.TryParse<VehicleAIType>(e.Attribute("Type").Value, out ai.Type))
						{
							ai.Type = VehicleAIType.None;
						}
						if (!int.TryParse(e.Element("CooldownRate").Value, out ai.CooldownRate))
						{
							ai.CooldownRate = 1000;
						}
						if (!int.TryParse(e.Element("RefuelTimer")?.Value, out ai.RefuelTimeInterval))
						{
							ai.RefuelTimeInterval = 120;
						}
						if (!bool.TryParse(e.Element("PilotGunner").Value, out ai.PilotGunner))
						{
							ai.PilotGunner = true;
						}
						if (!bool.TryParse(e.Element("SecondaryGunner").Value, out ai.SecondaryGunner))
						{
							ai.SecondaryGunner = false;
						}
						if (!int.TryParse(e.Element("SearchRadius")?.Value, out ai.SearchRadius))
						{
							ai.SearchRadius = -1;
						}
						if (!int.TryParse(e.Element("Countermeasures")?.Value, out ai.Countermeasures))
						{
							ai.Countermeasures = 0;
						}
						if (e.Element("FleesAtThisWantedLevelAndLower") != null && !int.TryParse(e.Element("FleesAtThisWantedLevelAndLower").Value, out ai.FleesAtThisWantedLevelAndLower))
						{
							ai.FleesAtThisWantedLevelAndLower = 0;
						}
						if (e.Element("DontFleeAtThisWantedLevelAndHigher") != null && !int.TryParse(e.Element("DontFleeAtThisWantedLevelAndHigher").Value, out ai.DontFleeAtThisWantedLevelAndHigher))
						{
							ai.DontFleeAtThisWantedLevelAndHigher = 10;
						}
						if (e.Element("DontFleeInResponseZones") != null)
						{
							List<string> zoneList = ai.DontFleeInResponseZones;
							foreach (string zoneString in from v in e.Element("DontFleeInResponseZones").Elements("ResponseZoneName")
								select (string)v)
							{
								zoneList.Add(zoneString.ToLowerInvariant());
							}
						}
						XElement primary = e.Element("PrimaryWeaponSetup");
						if (primary != null && !primary.IsEmpty)
						{
							ai.Loadout.PrimaryWeaponSetup = ParseWeaponSetup(primary);
						}
						XElement secondary = e.Element("SecondaryWeaponSetup");
						if (secondary != null && !secondary.IsEmpty)
						{
							ai.Loadout.SecondaryWeaponSetup = ParseWeaponSetup(secondary);
						}
						XElement tertiary = e.Element("TertiaryWeaponSetup");
						if (tertiary != null && !tertiary.IsEmpty)
						{
							ai.Loadout.TertiaryWeaponSetup = ParseWeaponSetup(tertiary);
						}
						XElement quaternary = e.Element("QuaternaryWeaponSetup");
						if (quaternary != null && !quaternary.IsEmpty)
						{
							ai.Loadout.QuaternaryWeaponSetup = ParseWeaponSetup(quaternary);
						}
						XElement quinary = e.Element("QuinaryWeaponSetup");
						if (quinary != null && !quinary.IsEmpty)
						{
							ai.Loadout.QuinaryWeaponSetup = ParseWeaponSetup(quinary);
						}
						XElement senary = e.Element("SenaryWeaponSetup");
						if (senary != null && !senary.IsEmpty)
						{
							ai.Loadout.SenaryWeaponSetup = ParseWeaponSetup(senary);
						}
						XElement mweap = e.Element("ModkitWeaponOverride");
						if (mweap != null && !mweap.IsEmpty)
						{
							XElement modkit = mweap.Element("Modkit");
							ai.Mod = int.Parse(modkit.Attribute("Mod").Value);
							ai.ModType = (VehicleModType)int.Parse(modkit.Attribute("ModType").Value);
							XElement mprimary = mweap.Element("PrimaryWeaponSetup");
							if (mprimary != null && !mprimary.IsEmpty)
							{
								ai.ModkitLoadout.PrimaryWeaponSetup = ParseWeaponSetup(mprimary);
							}
							XElement msecondary = mweap.Element("SecondaryWeaponSetup");
							if (msecondary != null && !msecondary.IsEmpty)
							{
								ai.ModkitLoadout.SecondaryWeaponSetup = ParseWeaponSetup(msecondary);
							}
							XElement mtertiary = mweap.Element("TertiaryWeaponSetup");
							if (mtertiary != null && !mtertiary.IsEmpty)
							{
								ai.ModkitLoadout.TertiaryWeaponSetup = ParseWeaponSetup(mtertiary);
							}
							XElement mquaternary = mweap.Element("QuaternaryWeaponSetup");
							if (mquaternary != null && !mquaternary.IsEmpty)
							{
								ai.ModkitLoadout.QuaternaryWeaponSetup = ParseWeaponSetup(mquaternary);
							}
							XElement mquinary = mweap.Element("QuinaryWeaponSetup");
							if (mquinary != null && !mquinary.IsEmpty)
							{
								ai.ModkitLoadout.QuinaryWeaponSetup = ParseWeaponSetup(mquinary);
							}
							XElement msenary = mweap.Element("SenaryWeaponSetup");
							if (msenary != null && !msenary.IsEmpty)
							{
								ai.ModkitLoadout.SenaryWeaponSetup = ParseWeaponSetup(msenary);
							}
						}
						if (!Storage.AIDictionary.TryAdd(ai.VehicleHash, ai))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseAI", $"An AIData with Tag {ai.VehicleHash} was already added in the list!");
						}
					}
					catch (Exception text)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseAI", text);
					}
				}
				Log.Write(print: false, Log.Level.INFO, "ResponseAI", $"AI Data loaded, {Storage.AIDictionary.Count} Vehicles available to control.");
				return;
			}
			catch (Exception text2)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponseAI", text2);
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "ResponseAI", "ERROR! ResponseAI xml does not exist or failed to load!");
		static WeaponAIInfo ParseWeaponSetup(XElement element)
		{
			WeaponAIInfo aiWeaponSetup = new WeaponAIInfo
			{
				Weapon = (VehicleWeaponHash)element.Element("Weapon").Value.ToHash(),
				WeaponIndex = int.Parse(element.Element("WeaponIndex").Value),
				ShootRate = int.Parse(element.Element("Rate").Value),
				Accuracy = int.Parse(element.Element("Accuracy").Value)
			};
			if (!Enum.TryParse<WeaponOwnership>(element.Element("WeaponOwner").Value, out aiWeaponSetup.WeaponOwner))
			{
				aiWeaponSetup.WeaponOwner = WeaponOwnership.PrimaryGunner;
			}
			XElement seeing = element.Element("SeeingRange");
			if (seeing != null)
			{
				aiWeaponSetup.SeeingRange = float.Parse(seeing.Value);
				if (!float.TryParse(seeing.Attribute("AirMultiplier")?.Value, out aiWeaponSetup.AirMultiplier))
				{
					aiWeaponSetup.AirMultiplier = 1f;
				}
			}
			XElement restrictions = element.Element("Restrictions");
			if (restrictions != null && !restrictions.IsEmpty)
			{
				if (!bool.TryParse(restrictions.Element("DisallowShootOnFootTarget")?.Value, out var disallowShootOnFootTarget))
				{
					disallowShootOnFootTarget = false;
				}
				if (!bool.TryParse(restrictions.Element("DisallowShootOnVehicleTarget")?.Value, out var disallowShootOnVehicleTarget))
				{
					disallowShootOnVehicleTarget = false;
				}
				if (!int.TryParse(restrictions.Element("DisallowShootAtThisWantedLevelAndLower")?.Value, out var disallowShootAtThisWantedLevelAndLower))
				{
					disallowShootAtThisWantedLevelAndLower = 0;
				}
				if (!bool.TryParse(restrictions.Element("EnhancedFriendlyFireAvoidance")?.Value, out var enhancedFriendlyFireAvoidance))
				{
					enhancedFriendlyFireAvoidance = false;
				}
				aiWeaponSetup.DisallowShootAtThisWantedLevelAndLower = disallowShootAtThisWantedLevelAndLower;
				aiWeaponSetup.DisallowShootOnFootTarget = disallowShootOnFootTarget;
				aiWeaponSetup.DisallowShootOnVehicleTarget = disallowShootOnVehicleTarget;
				aiWeaponSetup.EnhancedFriendlyFireAvoidance = enhancedFriendlyFireAvoidance;
			}
			aiWeaponSetup.FiringPattern = (FiringPattern)element.Element("FiringPattern").Value.ToHash();
			return aiWeaponSetup;
		}
	}

	public static void GetVehGroups()
	{
		string xmlfileString = "VehicleGroups*.xml";
		Log.Write(print: false, Log.Level.INFO, "VehicleGroups", "Getting Vehicle Groups XML...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(print: false, Log.Level.INFO, "VehicleGroups", file + " found! Loading Vehicle Group Data...");
				XDocument xDocument = XDocument.Load(file);
				Storage.VGroupDictionary = new Dictionary<string, VehicleGroup>(xDocument.Element("SixStarResponse").Elements("VehicleGroups").Elements("Group")
					.Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement aGroup in xDocument.Element("SixStarResponse").Elements("VehicleGroups").Elements("Group"))
				{
					try
					{
						string tag = aGroup.Element("Tag").Value.ToLowerInvariant();
						VehicleGroup group = new VehicleGroup(tag);
						foreach (XElement aModel in aGroup.Element("VehicleModels").Elements("Model"))
						{
							int multi = int.Parse(aModel.Attribute("Multi").Value);
							if (!int.TryParse(aModel.Attribute("Limit")?.Value, out var limit))
							{
								limit = 0;
							}
							if (!Storage.VehicleInfoDictionary.TryGetValue(aModel.Value, out var vinfo))
							{
								Log.Write(print: true, Log.Level.ERROR, "VehicleGroups", tag + ": VehicleInfo with Tag " + aModel.Value + " doesn't exist inside ResponseVehicles.xml!");
								continue;
							}
							string xgloballimit = aModel.Attribute("GlobalGroupLimitType")?.Value;
							VehicleSpawnLimit slimit = new VehicleSpawnLimit(limit, xgloballimit);
							Tuple<VehicleSpawnInfo, VehicleSpawnLimit> tuple = Tuple.Create(vinfo, slimit);
							group.Vehicles.Add(tuple, multi);
						}
						group.Vehicles.TrimExcess();
						if (!Storage.VGroupDictionary.TryAdd(tag, group))
						{
							Log.Write(print: true, Log.Level.ERROR, "VehicleGroups", "A VehicleGroup with Tag " + tag + " was already added in the list!");
						}
					}
					catch (Exception text)
					{
						Log.Write(print: true, Log.Level.ERROR, "VehicleGroups", text);
					}
				}
				Log.Write(print: false, Log.Level.INFO, "VehicleGroups", $"Vgroup Data loaded, {Storage.VGroupDictionary.Count} Vgroups available to spawn.");
				return;
			}
			catch (Exception arg)
			{
				Log.Write(print: true, Log.Level.ERROR, "VehicleGroups", $"ERROR: {arg}");
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "VehicleGroups", "ERROR! VehicleGroups xml does not exist or failed to load, loading hardcoded vehicles and AI Data!");
	}

	public static void GetHeavies()
	{
		string xmlfileString = "VehicleClass*.xml";
		Log.Write(print: false, Log.Level.INFO, "VehicleClass", "Loading Vehicle Classes");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				XDocument xDocument = XDocument.Load(file);
				Storage.HeavyClassDictionary = new Dictionary<string, HashSet<int>>(xDocument.Element("SixStarResponse").Elements("HeavyVehicleClasses").Elements("Class")
					.Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement aClass in xDocument.Element("SixStarResponse").Elements("HeavyVehicleClasses").Elements("Class"))
				{
					try
					{
						string cat = aClass.Attribute("Name").Value;
						foreach (XElement m in aClass.Elements("Model"))
						{
							if (Storage.HeavyClassDictionary.ContainsKey(cat))
							{
								Storage.HeavyClassDictionary[cat].Add(m.Value.ToHash());
								continue;
							}
							Storage.HeavyClassDictionary.Add(cat, new HashSet<int> { m.Value.ToHash() });
						}
						if (Storage.HeavyClassDictionary.ContainsKey(cat))
						{
							Storage.HeavyClassDictionary[cat].TrimExcess();
						}
					}
					catch (Exception ex)
					{
						Log.Write(print: true, Log.Level.ERROR, "VehicleClass", "ERROR: " + ex.Message);
					}
				}
				Log.Write(print: false, Log.Level.INFO, "VehicleClass", $"Class Data loaded, {Storage.HeavyClassDictionary.Count} Classes available.");
				return;
			}
			catch (Exception ex2)
			{
				Log.Write(print: true, Log.Level.ERROR, "VehicleClass", "ERROR: " + ex2.Message);
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "VehicleClass", "ERROR! VehicleClass xml does not exist or failed to load!");
	}

	public static void GetResponseSpawnInfo()
	{
		string xmlfileString = "ResponseSpawnInfo*.xml";
		Log.Write(print: false, Log.Level.INFO, "ResponseSpawnInfo", "Loading ResponseSpawnInfo...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(print: false, Log.Level.DEBUG, "ResponseSpawnInfo", file + " found! Loading ResponseSpawnInfo Data...");
				XDocument xDocument = XDocument.Load(file);
				Storage.ResponseSpawnInfoDictionary = new Dictionary<string, ResponseSpawnInfo>(xDocument.Element("SixStarResponse").Elements("SpawnInfos").Elements("SpawnInfo")
					.Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement spawninfo in xDocument.Element("SixStarResponse").Elements("SpawnInfos").Elements("SpawnInfo"))
				{
					try
					{
						string Tag = spawninfo.Element("Tag").Value.ToLowerInvariant();
						if (!int.TryParse(spawninfo.Element("MinQueue").Value, out var minQ))
						{
							minQ = 20;
						}
						if (!int.TryParse(spawninfo.Element("MaxQueue").Value, out var maxQ))
						{
							maxQ = 20;
						}
						if (!int.TryParse(spawninfo.Element("MinSpawn").Value, out var minSpawn))
						{
							minQ = 15;
						}
						if (!int.TryParse(spawninfo.Element("MaxSpawn").Value, out var maxSpawn))
						{
							maxSpawn = 30;
						}
						if (!int.TryParse(spawninfo.Element("MinRespawn").Value, out var minResp))
						{
							minResp = 15;
						}
						if (!int.TryParse(spawninfo.Element("MaxRespawn").Value, out var maxResp))
						{
							maxResp = 30;
						}
						if (!int.TryParse(spawninfo.Element("MinDistance").Value, out var minDist))
						{
							minDist = 150;
						}
						if (!int.TryParse(spawninfo.Element("MaxDistance").Value, out var maxDist))
						{
							maxDist = 250;
						}
						if (!Extensions.TryAdd(value: new ResponseSpawnInfo(Tag, minQ, maxQ, minSpawn, maxSpawn, minResp, maxResp, minDist, maxDist), dictionary: Storage.ResponseSpawnInfoDictionary, key: Tag))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseSpawnInfo", "A SpawnInfo with Tag " + Tag + " was already added in the list!");
						}
					}
					catch (Exception arg)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseSpawnInfo", $"ERROR: {arg}");
					}
				}
				Log.Write(Log.Level.INFO, "ResponseSpawnInfo", $"ResponseSpawnInfo Data loaded, {Storage.ResponseSpawnInfoDictionary.Count} ResponseSpawnInfos available to use.");
				return;
			}
			catch (Exception arg2)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponseSpawnInfo", $"ERROR: {arg2}");
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "ResponseSpawnInfo", "ERROR! ResponseSpawnInfo xml does not exist or failed to load");
	}

	public static void GetLocations()
	{
		string xmlfileString = "ResponseLocations*.xml";
		Log.Write(print: false, Log.Level.INFO, "ResponseLocations", "Loading Locations...");
		string[] files;
		try
		{
			files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		}
		catch (Exception arg)
		{
			Log.Write(print: true, Log.Level.ERROR, "ResponseLocations", $"ERROR: {arg}");
			return;
		}
		string[] array = files;
		foreach (string file in array)
		{
			try
			{
				IEnumerable<XElement> enumerable = XDocument.Load(file).Element("SixStarResponse").Elements("ResponseLocations")
					.Elements("Location");
				Dictionary<string, RawLocationConfig> RawLocationDictionary = new Dictionary<string, RawLocationConfig>();
				foreach (XElement location in enumerable)
				{
					try
					{
						RawLocationConfig rawConfig = ReadLocationConfig(location);
						if (!RawLocationDictionary.TryAdd(rawConfig.Name.ToLowerInvariant(), rawConfig))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseLocations", "A ResponseLocation with Name " + rawConfig.Name + " is already present in the list!");
						}
					}
					catch (Exception arg2)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseLocations", $"ERROR: {arg2}");
					}
				}
				Storage.LocationConfigDictionary = new Dictionary<string, LocationConfig>();
				foreach (KeyValuePair<string, RawLocationConfig> taggedConfig in RawLocationDictionary)
				{
					LocationConfig config = taggedConfig.Value.Compile(RawLocationDictionary);
					Storage.LocationConfigDictionary[taggedConfig.Key] = config;
				}
			}
			catch (Exception arg3)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponseLocations", $"ERROR: {arg3}");
			}
		}
		Log.Write(Log.Level.INFO, "ResponseLocations", $"Location Data loaded, {Storage.LocationConfigDictionary.Count} Locations available to spawn.");
	}

	public static void GetPropData()
	{
		string xmlfileString = "ResponseProps*.xml";
		Log.Write(print: false, Log.Level.INFO, "ResponseProps", "Getting Response Props XML...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(print: false, Log.Level.INFO, "ResponseProps", file + " found! Loading Prop Data...");
				XDocument xDocument = XDocument.Load(file);
				Storage.ResponsePropsDictonary = new Dictionary<string, PropSpawnInfo>(xDocument.Element("SixStarResponse").Elements("Props").Elements("Prop")
					.Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement aGroup in xDocument.Element("SixStarResponse").Elements("Props").Elements("Prop"))
				{
					try
					{
						string tag = aGroup.Element("Tag").Value.ToLowerInvariant();
						PropSpawnInfo propSpawnInfo = new PropSpawnInfo(tag);
						propSpawnInfo.Model = aGroup.Element("PropModel").Value;
						propSpawnInfo.Separation = float.Parse(aGroup.Element("Separation").Value);
						PropSpawnInfo group = propSpawnInfo;
						string text = aGroup.Element("Measure").Value.ToLowerInvariant();
						if (!(text == "length"))
						{
							if (!(text == "width"))
							{
							}
							group.Measure = ModelMeasure.Width;
						}
						else
						{
							group.Measure = ModelMeasure.Length;
						}
						switch (aGroup.Element("Heading").Value.ToLowerInvariant())
						{
						case "xside":
							group.Heading = ModelHeading.XSide;
							break;
						case "yside":
							group.Heading = ModelHeading.YSide;
							break;
						case "yforward":
							group.Heading = ModelHeading.YForward;
							break;
						default:
							group.Heading = ModelHeading.XForward;
							break;
						}
						if (!bool.TryParse(aGroup.Element("IsDynamic")?.Value, out var isDynamic))
						{
							isDynamic = true;
						}
						group.IsDynamic = isDynamic;
						if (!bool.TryParse(aGroup.Element("IsSpike")?.Value, out var isSpike))
						{
							isSpike = false;
						}
						group.IsSpike = isSpike;
						if (!Storage.ResponsePropsDictonary.TryAdd(tag, group))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseProps", "A PropInfo with Tag " + tag + " was already added in the list!");
						}
					}
					catch (Exception text2)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseProps", text2);
					}
				}
				Log.Write(print: false, Log.Level.INFO, "ResponseProps", $"Response Props loaded, {Storage.ResponsePropsDictonary.Count} Props available to spawn.");
				return;
			}
			catch (Exception arg)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponseProps", $"ERROR: {arg}");
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "ResponseProps", "ERROR! ResponseProps xml does not exist or failed to load!");
	}

	public static void GetRoadblockData()
	{
		string xmlfileString = "ResponseRoadblocks*.xml";
		Log.Write(print: false, Log.Level.INFO, "ResponseRoadblocks", "Getting Response Roadblocks XML...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(print: false, Log.Level.INFO, "ResponseRoadblocks", file + " found! Loading Roadblock Data...");
				XDocument oXml = XDocument.Load(file);
				Storage.ResponseBarrierTypeSetsDictonary = new Dictionary<string, ResponseBarrierTypeSet>(oXml.Element("SixStarResponse").Elements("BarrierTypeSet").Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement aGroup in oXml.Element("SixStarResponse").Elements("BarrierTypeSet"))
				{
					try
					{
						string tag = aGroup.Element("Tag").Value.ToLowerInvariant();
						ResponseBarrierTypeSet group = new ResponseBarrierTypeSet(tag);
						foreach (XElement aModel in aGroup.Element("Models").Elements("Model"))
						{
							int multi = int.Parse(aModel.Attribute("Multi").Value);
							if (!Storage.ResponsePropsDictonary.TryGetValue(aModel.Value, out var propinfo))
							{
								Log.Write(print: true, Log.Level.ERROR, "ResponseRoadblocks", tag + ": PropInfo with Tag " + aModel.Value + " doesn't exist inside ResponseProps.xml!");
							}
							else
							{
								group.Models.Add(propinfo, multi);
							}
						}
						group.Models.TrimExcess();
						if (!Storage.ResponseBarrierTypeSetsDictonary.TryAdd(tag, group))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseRoadblocks", "A BarrierTypeSet with Tag " + tag + " was already added in the list!");
						}
					}
					catch (Exception text)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseRoadblocks", text);
					}
				}
				Log.Write(print: false, Log.Level.INFO, "ResponseRoadblocks", $"Response BarrierTypeSets loaded, {Storage.ResponseBarrierTypeSetsDictonary.Count} BarrierTypeSets available to spawn.");
				VMSInfo vmsInfo = default(VMSInfo);
				XElement xElem = oXml.Element("SixStarResponse").Element("VMSInfo");
				if (xElem.Value != null && xElem.Value.Any())
				{
					if (!string.IsNullOrEmpty(xElem.Element("SurrenderTaunts").Value))
					{
						vmsInfo.SurrenderTaunts = ParseTauntList(xElem, "SurrenderTaunts");
					}
					if (!string.IsNullOrEmpty(xElem.Element("Taunts").Value))
					{
						vmsInfo.Taunts = ParseTauntList(xElem, "Taunts");
					}
					if (!string.IsNullOrEmpty(xElem.Element("TrevorTaunts").Value))
					{
						vmsInfo.TrevorTaunts = ParseTauntList(xElem, "TrevorTaunts");
					}
					if (!string.IsNullOrEmpty(xElem.Element("FranklinTaunts").Value))
					{
						vmsInfo.FranklinTaunts = ParseTauntList(xElem, "FranklinTaunts");
					}
					if (!string.IsNullOrEmpty(xElem.Element("MichaelTaunts").Value))
					{
						vmsInfo.MichaelTaunts = ParseTauntList(xElem, "MichaelTaunts");
					}
					if (!string.IsNullOrEmpty(xElem.Element("CheaterTaunts").Value))
					{
						vmsInfo.CheaterTaunts = ParseTauntList(xElem, "CheaterTaunts");
					}
					if (!string.IsNullOrEmpty(xElem.Element("PublicWarnings").Value))
					{
						vmsInfo.PublicWarnings = ParseTauntList(xElem, "PublicWarnings");
					}
					if (!string.IsNullOrEmpty(xElem.Element("MilitaryWarnings").Value))
					{
						vmsInfo.MilitaryWarnings = ParseTauntList(xElem, "MilitaryWarnings");
					}
					if (!string.IsNullOrEmpty(xElem.Element("LeaveAreaWarning").Value))
					{
						vmsInfo.LeaveAreaWarning = ParseTauntList(xElem, "LeaveAreaWarning");
					}
				}
				Storage.VMSInfoStorage = vmsInfo;
				Storage.ResponseRoadblocksDictonary = new Dictionary<string, ResponseRoadblocks>(oXml.Element("SixStarResponse").Elements("Roadblock").Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement aGroup2 in oXml.Element("SixStarResponse").Elements("Roadblock"))
				{
					try
					{
						string tag2 = aGroup2.Element("Tag").Value.ToLowerInvariant();
						ResponseRoadblocks group2 = new ResponseRoadblocks(tag2);
						if (aGroup2.Element("Chance")?.Value != null)
						{
							double.TryParse(aGroup2.Element("Chance").Value, out group2.Chance);
						}
						XElement xElement = aGroup2.Element("FrontBlock");
						if (xElement != null && xElement.Value?.Any() == true)
						{
							XElement blockGroup = aGroup2.Element("FrontBlock");
							group2.FrontBlock = ParseSpickblockData(blockGroup, tag2, "FrontBlock");
						}
						XElement xElement2 = aGroup2.Element("FrontBlock2");
						if (xElement2 != null && xElement2.Value?.Any() == true)
						{
							XElement blockGroup2 = aGroup2.Element("FrontBlock2");
							group2.FrontBlock2 = ParseSpickblockData(blockGroup2, tag2, "FrontBlock2");
						}
						XElement xElement3 = aGroup2.Element("BackBlock");
						if (xElement3 != null && xElement3.Value?.Any() == true)
						{
							XElement blockGroup3 = aGroup2.Element("BackBlock");
							group2.BackBlock = ParseSpickblockData(blockGroup3, tag2, "BackBlock");
						}
						XElement xElement4 = aGroup2.Element("BackBlock2");
						if (xElement4 != null && xElement4.Value?.Any() == true)
						{
							XElement blockGroup4 = aGroup2.Element("BackBlock2");
							group2.BackBlock2 = ParseSpickblockData(blockGroup4, tag2, "BackBlock2");
						}
						if (!Storage.ResponseRoadblocksDictonary.TryAdd(tag2, group2))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseRoadblocks", "A RoadblockInfo with Tag " + tag2 + " was already added in the list!");
						}
					}
					catch (Exception text2)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseRoadblocks", text2);
					}
				}
				Log.Write(print: false, Log.Level.INFO, "ResponseRoadblocks", $"Response Roadblocks loaded, {Storage.ResponseRoadblocksDictonary.Count} Roadblocks available to spawn.");
				return;
			}
			catch (Exception arg)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponseRoadblocks", $"ERROR: {arg}");
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "ResponseRoadblocks", "ERROR! ResponseRoadblocks xml does not exist or failed to load!");
		static SpiceBlock ParseSpickblockData(XElement xElement5, string text5, string blocktype)
		{
			SpiceBlock block = default(SpiceBlock);
			if (!double.TryParse(xElement5.Element("Chance")?.Value, out block.Chance))
			{
				block.Chance = 1.0;
			}
			if (!float.TryParse(xElement5.Element("BlockSpacing")?.Value, out block.BlockSpacing))
			{
				block.BlockSpacing = 0f;
			}
			block.RandomModelOnly = bool.Parse(xElement5.Element("RandomModelOnly")?.Value ?? "False");
			block.BothSidesOnly = bool.Parse(xElement5.Element("BothSidesOnly")?.Value ?? "False");
			block.RightSideOnly = bool.Parse(xElement5.Element("RightSideOnly")?.Value ?? "False");
			block.NightOnly = bool.Parse(xElement5.Element("NightOnly")?.Value ?? "False");
			switch (xElement5.Element("Type").Value.ToLowerInvariant())
			{
			case "prop":
				block.Type = SpiceType.Prop;
				break;
			case "vehicle":
				block.Type = SpiceType.Vehicle;
				break;
			case "ped":
				block.Type = SpiceType.Ped;
				break;
			case "newscrew":
				block.Type = SpiceType.NewsCrew;
				break;
			}
			switch (block.Type)
			{
			case SpiceType.Prop:
				block.PropModels = new WeightedList<PropSpawnInfo>();
				foreach (XElement aModel4 in xElement5.Element("TypeModels").Elements("Model"))
				{
					int multi4 = int.Parse(aModel4.Attribute("Multi").Value);
					if (!Storage.ResponsePropsDictonary.TryGetValue(aModel4.Value, out var propinfo2))
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseRoadblocks", text5 + " " + blocktype + ": PropInfo with Tag " + aModel4.Value + " doesn't exist inside ResponseProps.xml!");
					}
					else
					{
						block.PropModels.Add(propinfo2, multi4);
					}
				}
				block.PropModels.TrimExcess();
				break;
			case SpiceType.Vehicle:
			{
				if (!float.TryParse(xElement5.Element("VehicleSeparation").Value, out var vehicleSeparation))
				{
					vehicleSeparation = 0f;
				}
				block.VehicleSeparation = vehicleSeparation;
				string text4 = xElement5.Element("VehicleMeasure").Value.ToLowerInvariant();
				if (!(text4 == "length"))
				{
					if (!(text4 == "width"))
					{
					}
					block.VehicleMeasure = ModelMeasure.Width;
				}
				else
				{
					block.VehicleMeasure = ModelMeasure.Length;
				}
				switch (xElement5.Element("VehicleHeading").Value.ToLowerInvariant())
				{
				case "xside":
					block.VehicleHeading = ModelHeading.XSide;
					break;
				case "yside":
					block.VehicleHeading = ModelHeading.YSide;
					break;
				case "yforward":
					block.VehicleHeading = ModelHeading.YForward;
					break;
				default:
					block.VehicleHeading = ModelHeading.XForward;
					break;
				}
				if (xElement5.Element("VehicleFillGunSeats") == null || !bool.TryParse(xElement5.Element("VehicleFillGunSeats").Value, out var vehicleFillGunSeats))
				{
					vehicleFillGunSeats = true;
				}
				block.VehicleFillGunSeats = vehicleFillGunSeats;
				if (!xElement5.Element("TypeModels").HasElements)
				{
					block.UseRoadblockGroupVehicles = true;
				}
				else
				{
					block.VehicleModels = new WeightedList<VehicleSpawnInfo>();
					foreach (XElement aModel5 in xElement5.Element("TypeModels").Elements("Model"))
					{
						int multi5 = int.Parse(aModel5.Attribute("Multi").Value);
						if (!Storage.VehicleInfoDictionary.TryGetValue(aModel5.Value, out var vehinfo2))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseRoadblocks", text5 + " " + blocktype + ": VehicleInfo with Tag " + aModel5.Value + " doesn't exist inside ResponseVehicles.xml!");
						}
						else
						{
							block.VehicleModels.Add(vehinfo2, multi5);
						}
					}
					block.VehicleModels.TrimExcess();
				}
				break;
			}
			case SpiceType.Ped:
			{
				if (!float.TryParse(xElement5.Element("PedSeparation").Value, out var pedSeparation))
				{
					pedSeparation = 0f;
				}
				block.PedSeparation = pedSeparation;
				string text4 = xElement5.Element("PedMeasure").Value.ToLowerInvariant();
				if (!(text4 == "length"))
				{
					if (!(text4 == "width"))
					{
					}
					block.PedMeasure = ModelMeasure.Width;
				}
				else
				{
					block.PedMeasure = ModelMeasure.Length;
				}
				switch (xElement5.Element("PedHeading").Value.ToLowerInvariant())
				{
				case "xside":
					block.PedHeading = ModelHeading.XSide;
					break;
				case "yside":
					block.PedHeading = ModelHeading.YSide;
					break;
				case "yforward":
					block.PedHeading = ModelHeading.YForward;
					break;
				default:
					block.PedHeading = ModelHeading.XForward;
					break;
				}
				if (!xElement5.Element("TypeModels").HasElements)
				{
					block.UseRoadblockGroupPeds = true;
				}
				else
				{
					block.PedModels = new WeightedList<PedSpawnInfo>();
					foreach (XElement aModel3 in xElement5.Element("TypeModels").Elements("Model"))
					{
						int multi3 = int.Parse(aModel3.Attribute("Multi").Value);
						if (!Storage.PedSpawnInfoDictionary.TryGetValue(aModel3.Value, out var pinfo3))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseRoadblocks", text5 + " " + blocktype + ": PedInfo with Tag " + aModel3.Value + " doesn't exist inside ResponsePeds.xml!");
						}
						else
						{
							block.PedModels.Add(pinfo3, multi3);
						}
					}
					block.PedModels.TrimExcess();
				}
				break;
			}
			case SpiceType.NewsCrew:
				if (!xElement5.Element("TypeModels").HasElements)
				{
					VehicleSpawnInfo vinfo = new VehicleSpawnInfo("rumpo");
					PedSpawnInfo reporterinfo = new PedSpawnInfo("csb_reporter");
					PedSpawnInfo cameramaninfo = new PedSpawnInfo("s_m_y_grip_01");
					block.NewsCrew.ReporterModels = new WeightedList<PedSpawnInfo>();
					block.NewsCrew.CameramanModels = new WeightedList<PedSpawnInfo>();
					block.NewsCrew.VehicleModels = new WeightedList<VehicleSpawnInfo>();
					block.NewsCrew.ReporterModels.Add(reporterinfo);
					block.NewsCrew.CameramanModels.Add(cameramaninfo);
					block.NewsCrew.VehicleModels.Add(vinfo);
					block.NewsCrew.Camera = "prop_v_cam_01";
					block.NewsCrew.Microphone = "p_ing_microphonel_01";
				}
				else
				{
					block.NewsCrew.Camera = xElement5.Element("TypeModels").Element("Camera").Value;
					block.NewsCrew.Microphone = xElement5.Element("TypeModels").Element("Microphone").Value;
					foreach (XElement aModel2 in xElement5.Element("TypeModels").Elements("Model"))
					{
						int multi2 = int.Parse(aModel2.Attribute("Multi").Value);
						string text3 = aModel2.Attribute("Type").Value.ToLowerInvariant();
						if (text3 == "reporter")
						{
							block.NewsCrew.ReporterModels = new WeightedList<PedSpawnInfo>();
							if (!Storage.PedSpawnInfoDictionary.TryGetValue(aModel2.Value, out var pinfo))
							{
								PedSpawnInfo reporterinfo2 = new PedSpawnInfo(aModel2.Value);
								block.NewsCrew.ReporterModels.Add(reporterinfo2);
							}
							else
							{
								block.NewsCrew.ReporterModels.Add(pinfo, multi2);
							}
						}
						if (text3 == "cameraman")
						{
							block.NewsCrew.CameramanModels = new WeightedList<PedSpawnInfo>();
							if (!Storage.PedSpawnInfoDictionary.TryGetValue(aModel2.Value, out var pinfo2))
							{
								PedSpawnInfo cameramaninfo2 = new PedSpawnInfo(aModel2.Value);
								block.NewsCrew.CameramanModels.Add(cameramaninfo2);
							}
							else
							{
								block.NewsCrew.CameramanModels.Add(pinfo2, multi2);
							}
						}
						if (text3 == "vehicle")
						{
							block.NewsCrew.VehicleModels = new WeightedList<VehicleSpawnInfo>();
							if (!Storage.VehicleInfoDictionary.TryGetValue(aModel2.Value, out var vehinfo))
							{
								VehicleSpawnInfo vinfo2 = new VehicleSpawnInfo(aModel2.Value);
								block.NewsCrew.VehicleModels.Add(vinfo2);
							}
							else
							{
								block.NewsCrew.VehicleModels.Add(vehinfo, multi2);
							}
						}
					}
					block.NewsCrew.ReporterModels.TrimExcess();
					block.NewsCrew.CameramanModels.TrimExcess();
					block.NewsCrew.VehicleModels.TrimExcess();
				}
				break;
			}
			return block;
		}
		static VMSInfo.MessageList ParseTauntList(XElement xel, string key)
		{
			VMSInfo.MessageList tauntList = new VMSInfo.MessageList
			{
				SpecificAgency = "None",
				List = new List<int>()
			};
			string specificAgency = xel.Element(key)?.Attribute("SpecificAgency")?.Value;
			if (!string.IsNullOrEmpty(specificAgency))
			{
				tauntList.SpecificAgency = specificAgency;
			}
			string[] array = xel.Element(key).Value.Split(',');
			for (int j = 0; j < array.Length; j++)
			{
				if (int.TryParse(array[j], out var i2))
				{
					tauntList.List.Add(i2);
				}
			}
			tauntList.List.TrimExcess();
			return tauntList;
		}
	}

	public static void GetDispatchGroups()
	{
		string xmlfileString = "ResponseDispatchGroups*.xml";
		Log.Write(Log.Level.INFO, "ResponseDispatchGroups", "Getting Dispatch Groups XML...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(Log.Level.INFO, "ResponseDispatchGroups", file + " found! Loading Dispatch Group Data...");
				XDocument xDocument = XDocument.Load(file);
				Storage.DispatchGroupDictionary = new Dictionary<string, DispatchGroup>(xDocument.Element("SixStarResponse").Elements("VehicleGroups").Elements("Group")
					.Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement aGroup in xDocument.Element("SixStarResponse").Elements("DispatchVehicleSets").Elements("DispatchVehicleSet"))
				{
					try
					{
						string tag = aGroup.Element("Tag").Value.ToLowerInvariant();
						DispatchGroup group = new DispatchGroup(tag);
						string agency = aGroup.Element("Agency")?.Value.ToUpperInvariant();
						if (!string.IsNullOrEmpty(agency))
						{
							group.Agency = agency;
						}
						foreach (XElement item in aGroup.Element("BarrierTypeSets")?.Elements("Type") ?? Enumerable.Empty<XElement>())
						{
							string barriertag = item.Value.ToLowerInvariant();
							if (barriertag == "none")
							{
								group.ObjectModels.Add("prop_roadcone01a");
								continue;
							}
							if (!Storage.ResponseBarrierTypeSetsDictonary.TryGetValue(barriertag, out var binfo))
							{
								Log.Write(print: true, Log.Level.ERROR, "ResponseDispatchGroups", tag + ": BarrierTypeSet with Tag " + barriertag + " doesn't exist inside ResponseRoadblocks.xml!");
								continue;
							}
							group.BarrierTypeSets.Add(binfo);
							group.ObjectModels.Add("p_ld_stinger_s");
						}
						group.BarrierTypeSets.TrimExcess();
						foreach (XElement item2 in aGroup.Element("RoadblockTags")?.Elements("Tag") ?? Enumerable.Empty<XElement>())
						{
							int multi = int.Parse(item2.Attribute("Multi")?.Value ?? "1");
							string roadblocktag = item2.Value.ToLowerInvariant();
							if (!Storage.ResponseRoadblocksDictonary.TryGetValue(roadblocktag, out var rinfo))
							{
								Log.Write(print: true, Log.Level.ERROR, "ResponseDispatchGroups", tag + ": Roadblock with Tag " + roadblocktag + " doesn't exist inside ResponseRoadblocks.xml!");
								continue;
							}
							for (int j = 0; j < multi; j++)
							{
								group.RoadblockSets.Add(rinfo);
							}
						}
						group.RoadblockSets.TrimExcess();
						string PilotStr = aGroup.Element("Pilot")?.Value?.ToLowerInvariant();
						if (PilotStr != null && Storage.PedSpawnInfoDictionary.ContainsKey(PilotStr))
						{
							group.Pilot = Storage.PedSpawnInfoDictionary[PilotStr];
						}
						foreach (XElement item3 in aGroup.Element("Peds")?.Elements("Ped") ?? Enumerable.Empty<XElement>())
						{
							int multi2 = int.Parse(item3.Attribute("Multi")?.Value ?? "1");
							string pedtag = item3.Value.ToLowerInvariant();
							if (!Storage.PedSpawnInfoDictionary.TryGetValue(pedtag, out var pinfo))
							{
								Log.Write(print: true, Log.Level.ERROR, "ResponseDispatchGroups", tag + ": PedInfo with Tag " + pedtag + " doesn't exist inside ResponsePeds.xml!");
								continue;
							}
							for (int k = 0; k < multi2; k++)
							{
								group.PedInfos.Add(pinfo);
							}
						}
						group.PedInfos.TrimExcess();
						foreach (XElement item4 in aGroup.Element("VehicleModels")?.Elements("Vehicle") ?? Enumerable.Empty<XElement>())
						{
							int multi3 = int.Parse(item4.Attribute("Multi")?.Value ?? "1");
							string vehstring = item4.Value.ToLowerInvariant();
							if (Storage.VehicleInfoDictionary.TryGetValue(vehstring, out var vinfo))
							{
								for (int l = 0; l < multi3; l++)
								{
									if (group.Pilot.HasValue)
									{
										WeightedList<PedSpawnInfo> pilotlist = new WeightedList<PedSpawnInfo> { group.Pilot.Value };
										WeightedList<PedSpawnInfo> passengerslist = new WeightedList<PedSpawnInfo>();
										group.PedInfos.ForEach(delegate(PedSpawnInfo item)
										{
											passengerslist.Add(item);
										});
										vinfo.MaxPassengers = 3;
										vinfo.DespawnDistance = 500f;
										vinfo.ModifyPopCycle = false;
										vinfo.Peds = new Dictionary<VehicleSeat, WeightedList<PedSpawnInfo>>
										{
											{
												VehicleSeat.Driver,
												pilotlist
											},
											{
												VehicleSeat.LeftRear,
												passengerslist
											},
											{
												VehicleSeat.RightRear,
												passengerslist
											}
										};
										vinfo.PedModels.Add(group.Pilot.Value.ModelName);
										group.PedInfos.ForEach(delegate(PedSpawnInfo info)
										{
											vinfo.PedModels.Add(info.ModelName);
										});
									}
									group.VehicleInfos.Add(vinfo);
								}
								continue;
							}
							for (int i2 = 0; i2 < multi3; i2++)
							{
								if (group.Pilot.HasValue)
								{
									WeightedList<PedSpawnInfo> pilotlist2 = new WeightedList<PedSpawnInfo> { group.Pilot.Value };
									WeightedList<PedSpawnInfo> passengerslist2 = new WeightedList<PedSpawnInfo>();
									group.PedInfos.ForEach(delegate(PedSpawnInfo item)
									{
										passengerslist2.Add(item);
									});
									vinfo = new VehicleSpawnInfo(vehstring)
									{
										MaxPassengers = 3,
										DespawnDistance = 500f,
										ModifyPopCycle = false,
										Peds = new Dictionary<VehicleSeat, WeightedList<PedSpawnInfo>>
										{
											{
												VehicleSeat.Driver,
												pilotlist2
											},
											{
												VehicleSeat.LeftRear,
												passengerslist2
											},
											{
												VehicleSeat.RightRear,
												passengerslist2
											}
										}
									};
									if (vehstring.ToLowerInvariant() == "polmav")
									{
										vinfo.RandomLivery = VehicleSpawnInfo.LiveryMode.NeverRandomize;
										vinfo.Liveries.Add(new KeyValuePair<int, int>(0, -1));
									}
									vinfo.PedModels.Add(group.Pilot.Value.ModelName);
									group.PedInfos.ForEach(delegate(PedSpawnInfo info)
									{
										vinfo.PedModels.Add(info.ModelName);
									});
								}
								else
								{
									vinfo = new VehicleSpawnInfo(vehstring);
									if (vehstring.ToLowerInvariant() == "polmav")
									{
										vinfo.RandomLivery = VehicleSpawnInfo.LiveryMode.NeverRandomize;
										vinfo.Liveries.Add(new KeyValuePair<int, int>(0, -1));
									}
								}
								group.VehicleInfos.Add(vinfo);
							}
						}
						group.VehicleInfos.TrimExcess();
						if (!Storage.DispatchGroupDictionary.TryAdd(tag, group))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseDispatchGroups", "A DispatchGroup with Tag " + tag + " was already added in the list!");
						}
					}
					catch (Exception text)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseDispatchGroups", text);
					}
				}
				Log.Write(Log.Level.INFO, "ResponseDispatchGroups", $"Dispatch Group Data loaded, {Storage.DispatchGroupDictionary.Count} Dispatch groups available to spawn.");
				return;
			}
			catch (Exception arg)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponseDispatchGroups", $"ERROR: {arg}");
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "ResponseDispatchGroups", "ERROR! ResponseDispatchGroups xml does not exist or failed to load");
	}

	public static void GetDispatchLocations()
	{
		string xmlfileString = "ResponseDispatchLocations*.xml";
		Log.Write(print: false, Log.Level.INFO, "ResponseDispatchLocations", "Loading Dispatch Locations...");
		Dictionary<string, LocationConfig> configDict = new Dictionary<string, LocationConfig>();
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				IEnumerable<XElement> enumerable = XDocument.Load(file).Element("SixStarResponse").Elements("ResponseDispatchLocations")
					.Elements("Location");
				Dictionary<string, RawLocationConfig> RawLocationDictionary = new Dictionary<string, RawLocationConfig>();
				foreach (XElement location in enumerable)
				{
					try
					{
						RawLocationConfig rawConfig = ReadLocationConfig(location);
						if (!RawLocationDictionary.TryAdd(rawConfig.Name.ToLowerInvariant(), rawConfig))
						{
							Log.Write(print: true, Log.Level.ERROR, "ResponseDispatchLocations", "A DispatchLocation with Name " + rawConfig.Name + " is already present in the list!");
						}
					}
					catch (Exception arg)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseDispatchLocations", $"ERROR: {arg}");
					}
				}
				foreach (KeyValuePair<string, RawLocationConfig> taggedConfig in RawLocationDictionary)
				{
					LocationConfig config = taggedConfig.Value.Compile(RawLocationDictionary);
					configDict[taggedConfig.Key.ToLowerInvariant()] = config;
				}
			}
			catch (Exception arg2)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponseDispatchLocations", $"ERROR: {arg2}");
			}
		}
		int count = 0;
		foreach (KeyValuePair<string, LocationConfig> cfg in configDict)
		{
			if (!Storage.LocationConfigDictionary.TryGetValue(cfg.Key, out var config2))
			{
				continue;
			}
			count++;
			config2.Emergency = cfg.Value.Emergency;
			foreach (KeyValuePair<ResponseFlags, SituationWantedResponse> wr in config2.WantedResponse.ToList())
			{
				if (!cfg.Value.WantedResponse.TryGetValue(wr.Key, out var swr))
				{
					continue;
				}
				foreach (KeyValuePair<ResponseWanted, WantedResponse> r1 in wr.Value.Response.ToList())
				{
					if (swr.Response.TryGetValue(r1.Key, out var r2))
					{
						WantedResponse merged = new WantedResponse
						{
							PoliceDispatch = config2.WantedResponse[wr.Key].Response[r1.Key].PoliceDispatch,
							PoliceRoadblock = r2.PoliceRoadblock,
							PoliceHelicopter = r2.PoliceHelicopter,
							SwatHelicopter = r2.SwatHelicopter
						};
						config2.WantedResponse[wr.Key].Response[r1.Key] = merged;
					}
				}
			}
			Storage.LocationConfigDictionary[cfg.Key] = config2;
		}
		Log.Write(Log.Level.INFO, "ResponseDispatchLocations", $"Location Data loaded, {count} Locations available to spawn.");
	}

	public static void GetResponseZones()
	{
		string xmlfileString = "ResponseZones*.xml";
		Log.Write(print: false, Log.Level.INFO, "ResponseZones", "Getting Response Zone XML...");
		string[] files = Directory.GetFiles(SixStarResponse.Settings.ConfigDirectory, xmlfileString, SearchOption.TopDirectoryOnly);
		foreach (string file in files)
		{
			try
			{
				Log.Write(print: false, Log.Level.INFO, "ResponseZones", file + " found! Loading ResponseZones Data...");
				XDocument oXml = XDocument.Load(file);
				Storage.ResponseZones = new Dictionary<string, HashSet<string>>(oXml.Element("SixStarResponse").Elements("ResponseZones").Elements("Zone")
					.Count(), StringComparer.InvariantCultureIgnoreCase);
				foreach (XElement zone in oXml.Element("SixStarResponse").Elements("ResponseZones").Elements("Zone"))
				{
					try
					{
						HashSet<string> set = new HashSet<string>(StringComparer.InvariantCultureIgnoreCase);
						string Name = zone.Attribute("Name").Value;
						foreach (XElement area in zone.Element("Areas").Elements("Area"))
						{
							set.Add(area.Value);
							Storage.ZoneAssignments[area.Value.ToLowerInvariant()] = Name.ToLowerInvariant();
						}
						set.TrimExcess();
						Storage.ResponseZones[Name.ToLowerInvariant()] = set;
						if (int.TryParse(zone.Attribute("MinSpawnDelay")?.Value, out var min) && int.TryParse(zone.Attribute("MaxSpawnDelay")?.Value, out var max))
						{
							Storage.ZoneSpawnDelays[Name.ToLowerInvariant()] = (min, max);
						}
					}
					catch (Exception arg)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseZones", $"ERROR: {arg}");
					}
				}
				foreach (XElement zone2 in oXml.Element("SixStarResponse").Elements("ResponseZones").Elements("CustomLandZone"))
				{
					try
					{
						string Name2 = zone2.Attribute("Name").Value;
						foreach (XElement bounds in zone2.Elements("Bounds"))
						{
							if (!float.TryParse(bounds.Attribute("x1")?.Value, out var x1) || !float.TryParse(bounds.Attribute("x2")?.Value, out var x2) || !float.TryParse(bounds.Attribute("y1")?.Value, out var y1) || !float.TryParse(bounds.Attribute("y2")?.Value, out var y2))
							{
								Log.Write(print: true, Log.Level.ERROR, "ResponseZones", "CustomLandZone " + Name2 + " has an invalid Bounds");
								continue;
							}
							float x3 = Math.Min(x1, x2);
							float w = Math.Abs(x1 - x2);
							float y3 = Math.Min(y1, y2);
							float h = Math.Abs(y1 - y2);
							Storage.SpecialLandZones.Add((new RectangleF(x3, y3, w, h), Name2.ToLowerInvariant()));
						}
						if (int.TryParse(zone2.Attribute("MinSpawnDelay")?.Value, out var min2) && int.TryParse(zone2.Attribute("MaxSpawnDelay")?.Value, out var max2))
						{
							Storage.ZoneSpawnDelays[Name2] = (min2, max2);
						}
					}
					catch (Exception arg2)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseZones", $"ERROR: {arg2}");
					}
				}
				foreach (XElement zone3 in oXml.Element("SixStarResponse").Elements("ResponseZones").Elements("CustomSeaZone"))
				{
					try
					{
						string Name3 = zone3.Attribute("Name").Value;
						foreach (XElement bounds2 in zone3.Elements("Bounds"))
						{
							if (!float.TryParse(bounds2.Attribute("x1")?.Value, out var x4) || !float.TryParse(bounds2.Attribute("x2")?.Value, out var x5) || !float.TryParse(bounds2.Attribute("y1")?.Value, out var y4) || !float.TryParse(bounds2.Attribute("y2")?.Value, out var y5))
							{
								Log.Write(print: true, Log.Level.ERROR, "ResponseZones", "CustomSeaZone " + Name3 + " has an invalid Bounds");
								continue;
							}
							float x6 = Math.Min(x4, x5);
							float w2 = Math.Abs(x4 - x5);
							float y6 = Math.Min(y4, y5);
							float h2 = Math.Abs(y4 - y5);
							Storage.SpecialSeaZones.Add((new RectangleF(x6, y6, w2, h2), Name3.ToLowerInvariant()));
						}
						if (int.TryParse(zone3.Attribute("MinSpawnDelay")?.Value, out var min3) && int.TryParse(zone3.Attribute("MaxSpawnDelay")?.Value, out var max3))
						{
							Storage.ZoneSpawnDelays[Name3] = (min3, max3);
						}
					}
					catch (Exception arg3)
					{
						Log.Write(print: true, Log.Level.ERROR, "ResponseZones", $"ERROR: {arg3}");
					}
				}
				Log.Write(print: false, Log.Level.INFO, "ResponseZones", string.Format("{0} loaded. {1} zones added.", "ResponseZones", Storage.ResponseZones.Count));
				XElement element = oXml.Element("SixStarResponse").Element("LocationForNearestCarNodeOverrides");
				if (element == null)
				{
					return;
				}
				Dispatch.LocationForNearestCarNodeOverrides = new HashSet<Dispatch.AreaOverride>(element.Elements("AngledArea").Count() + element.Elements("BoxArea").Count());
				foreach (XElement area2 in element.Elements("AngledArea"))
				{
					try
					{
						Vector3 start = default(Vector3);
						Vector3 end = default(Vector3);
						Vector3 loc = default(Vector3);
						if (!float.TryParse(area2.Element("Start")?.Attribute("x")?.Value, out start.X) || !float.TryParse(area2.Element("Start")?.Attribute("y")?.Value, out start.Y) || !float.TryParse(area2.Element("Start")?.Attribute("z")?.Value, out start.Z))
						{
							Log.Write(print: true, Log.Level.ERROR, "LocationForNearestCarNodeOverrides", "Found AngledArea with invalid Start point!");
							continue;
						}
						if (!float.TryParse(area2.Element("End")?.Attribute("x")?.Value, out end.X) || !float.TryParse(area2.Element("End")?.Attribute("y")?.Value, out end.Y) || !float.TryParse(area2.Element("End")?.Attribute("z")?.Value, out end.Z))
						{
							Log.Write(print: true, Log.Level.ERROR, "LocationForNearestCarNodeOverrides", "Found AngledArea with invalid End point!");
							continue;
						}
						if (!float.TryParse(area2.Element("Override")?.Attribute("x")?.Value, out loc.X) || !float.TryParse(area2.Element("Override")?.Attribute("y")?.Value, out loc.Y) || !float.TryParse(area2.Element("Override")?.Attribute("z")?.Value, out loc.Z))
						{
							Log.Write(print: true, Log.Level.ERROR, "LocationForNearestCarNodeOverrides", "Found AngledArea with invalid Override point!");
							continue;
						}
						if (!float.TryParse(area2.Attribute("width")?.Value, out var width))
						{
							Log.Write(print: true, Log.Level.ERROR, "LocationForNearestCarNodeOverrides", "Found AngledArea with invalid Width!");
							continue;
						}
						Dispatch.LocationForNearestCarNodeOverrides.Add(new Dispatch.AreaOverride
						{
							Area = new Geometry.AngledArea
							{
								Start = start,
								End = end,
								Width = width
							},
							Override = loc
						});
					}
					catch (Exception arg4)
					{
						Log.Write(print: true, Log.Level.ERROR, "LocationForNearestCarNodeOverrides", $"ERROR: {arg4}");
					}
				}
				foreach (XElement area3 in element.Elements("BoxArea"))
				{
					try
					{
						Vector3 start2 = default(Vector3);
						Vector3 end2 = default(Vector3);
						Vector3 loc2 = default(Vector3);
						if (!float.TryParse(area3.Element("Start")?.Attribute("x")?.Value, out start2.X) || !float.TryParse(area3.Element("Start")?.Attribute("y")?.Value, out start2.Y) || !float.TryParse(area3.Element("Start")?.Attribute("z")?.Value, out start2.Z))
						{
							Log.Write(print: true, Log.Level.ERROR, "LocationForNearestCarNodeOverrides", "Found BoxArea with invalid Start point!");
							continue;
						}
						if (!float.TryParse(area3.Element("End")?.Attribute("x")?.Value, out end2.X) || !float.TryParse(area3.Element("End")?.Attribute("y")?.Value, out end2.Y) || !float.TryParse(area3.Element("End")?.Attribute("z")?.Value, out end2.Z))
						{
							Log.Write(print: true, Log.Level.ERROR, "LocationForNearestCarNodeOverrides", "Found BoxArea with invalid End point!");
							continue;
						}
						if (!float.TryParse(area3.Element("Override")?.Attribute("x")?.Value, out loc2.X) || !float.TryParse(area3.Element("Override")?.Attribute("y")?.Value, out loc2.Y) || !float.TryParse(area3.Element("Override")?.Attribute("z")?.Value, out loc2.Z))
						{
							Log.Write(print: true, Log.Level.ERROR, "LocationForNearestCarNodeOverrides", "Found BoxArea with invalid Override point!");
							continue;
						}
						Dispatch.LocationForNearestCarNodeOverrides.Add(new Dispatch.AreaOverride
						{
							Area = new Geometry.BoxArea
							{
								Start = start2,
								End = end2
							},
							Override = loc2
						});
					}
					catch (Exception arg5)
					{
						Log.Write(print: true, Log.Level.ERROR, "LocationForNearestCarNodeOverrides", $"ERROR: {arg5}");
					}
				}
				return;
			}
			catch (Exception arg6)
			{
				Log.Write(print: true, Log.Level.ERROR, "ResponseZones", $"ERROR: {arg6}");
			}
		}
		Log.Write(print: true, Log.Level.ERROR, "ResponseLocations", "ERROR! ResponseLocations xml does not exist or failed to load");
	}

	public static Dictionary<ResponseFlags, List<List<(string, string)>>> ReadLocationConfigEntries(XElement element)
	{
		Dictionary<ResponseFlags, List<List<(string, string)>>> retVal = new Dictionary<ResponseFlags, List<List<(string, string)>>>();
		if (element == null)
		{
			return retVal;
		}
		foreach (XElement responseConfig in element.Elements("ResponseClass"))
		{
			string weightStr = responseConfig.Attribute("Weight")?.Value ?? "Regular";
			if (!Enum.TryParse<ResponseWeight>(weightStr, ignoreCase: true, out var weight))
			{
				Log.Write(print: true, Log.Level.ERROR, "ReadXMLs", weightStr + " is not a valid response weight.");
			}
			string heightStr = responseConfig.Attribute("Height")?.Value ?? "Regular";
			if (!Enum.TryParse<ResponseHeight>(heightStr, ignoreCase: true, out var height))
			{
				Log.Write(print: true, Log.Level.ERROR, "ReadXMLs", heightStr + " is not a valid response height.");
			}
			string speedStr = responseConfig.Attribute("Speed")?.Value ?? "Regular";
			if (!Enum.TryParse<ResponseSpeed>(speedStr, ignoreCase: true, out var speed))
			{
				Log.Write(print: true, Log.Level.ERROR, "ReadXMLs", speedStr + " is not a valid response speed.");
			}
			List<List<(string, string)>> entries = new List<List<(string, string)>>
			{
				new List<(string, string)>()
			};
			for (int i = 0; i < 10; i++)
			{
				XElement starElement = responseConfig.Element(Elementarray[i]);
				List<(string, string)> sublist = new List<(string, string)>();
				if (starElement == null)
				{
					entries.Add(sublist);
					continue;
				}
				foreach (XElement entry in starElement.Elements())
				{
					string siStr = entry.Attribute("SpawnInfo")?.Value ?? "";
					string tag = entry.Value.ToLowerInvariant();
					if (!int.TryParse(entry.Attribute("Multi")?.Value ?? "1", out var multi))
					{
						Log.Write(print: true, Log.Level.ERROR, "ReadXMLs", "Multi must have a number, not " + (entry.Attribute("Multi")?.Value ?? "UNDEFINED"));
						multi = 1;
					}
					for (int j = 0; j < multi; j++)
					{
						sublist.Add((siStr, tag));
					}
				}
				entries.Add(sublist);
			}
			retVal[(weight, height, speed)] = entries;
		}
		return retVal;
	}

	public static RawLocationConfig ReadLocationConfig(XElement element)
	{
		RawLocationConfig retVal = new RawLocationConfig
		{
			Name = (element.Element("Name")?.Value?.ToLowerInvariant() ?? element.GetHashCode().ToString()),
			Parent = element.Element("Parent")?.Value?.ToLowerInvariant(),
			FireEmergency = new List<string>(),
			EmsEmergency = new List<string>(),
			PoliceEmergency = new List<string>()
		};
		if (element.Element("Emergency") != null)
		{
			XElement emergNode = element.Element("Emergency");
			retVal.PoliceEmergency = ParseEmergencyList(emergNode, "Police");
			retVal.FireEmergency = ParseEmergencyList(emergNode, "Firetruck");
			retVal.EmsEmergency = ParseEmergencyList(emergNode, "Ambulance");
		}
		retVal.RoadblockDict = ReadLocationConfigEntries(element.Element("Roadblock"));
		retVal.CopHeliDict = ReadLocationConfigEntries(element.Element("GunnerHeli"));
		retVal.SwatHeliDict = ReadLocationConfigEntries(element.Element("RappelHeli"));
		retVal.SpawnDict = ReadLocationConfigEntries(element.Element("Spawns"));
		retVal.Variables = new Dictionary<string, string>();
		if (element.Element("Variables") != null)
		{
			foreach (XElement varElt in element.Element("Variables").Elements("Var"))
			{
				if (varElt.Attribute("Name") == null || varElt.Attribute("Value") == null)
				{
					Log.Write(print: true, Log.Level.ERROR, "ReadXMLs", "A variable is missing a name or value");
				}
				else
				{
					retVal.Variables[varElt.Attribute("Name").Value.ToLowerInvariant()] = varElt.Attribute("Value").Value.ToLowerInvariant();
				}
			}
		}
		return retVal;
		static List<string> ParseEmergencyList(XElement xelement, string key)
		{
			List<string> list = new List<string>();
			if (xelement.Element(key) != null)
			{
				foreach (XElement child in xelement.Element(key).Elements("Group"))
				{
					if (!int.TryParse(child.Attribute("Multi")?.Value ?? "1", out var multi))
					{
						Log.Write(print: true, Log.Level.ERROR, "ReadXMLs", "Multi must have a number, not " + (child.Attribute("Multi")?.Value ?? "UNDEFINED"));
						multi = 1;
					}
					for (int i = 0; i < multi; i++)
					{
						list.Add(child.Value.ToLowerInvariant());
					}
				}
			}
			return list;
		}
	}
}
