using GTA;

namespace SixStar.Objects;

public struct BlipInfo
{
	public string Text;

	public int? Alpha;

	public float? Size;

	public bool? FlashBlip;

	public bool? RotateBlip;

	public bool? ShowOnLegend;

	public BlipColor? Color;

	public BlipColor? Color2;

	public BlipSprite? Sprite;

	public bool DisplayWhenNotWanted;

	public bool DoesBlipMatch(Blip blip, bool isColor2 = false)
	{
		if (!blip.IsUsable())
		{
			return false;
		}
		if (Sprite.HasValue && blip.Sprite != Sprite.Value)
		{
			return false;
		}
		if (Sprite.HasValue && Color.HasValue && !BlipManager.IsSpriteFixedColor(Sprite.Value) && blip.Color != ((((FlashBlip == true) & isColor2) && Color2.HasValue) ? Color2.Value : Color.Value))
		{
			return false;
		}
		return true;
	}
}
