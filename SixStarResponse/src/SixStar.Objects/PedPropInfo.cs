using GTA;

namespace SixStar.Objects;

public struct PedPropInfo
{
	public int Drawable;

	public int Texture;

	public Weather Weather;

	public (PedComponentType Component, int Drawable)? RemoveIf;
}
