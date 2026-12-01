using GTA;

namespace SixStar.AI.Definitions;

public abstract class PedAI : EntityAI, IPedAI, IEntityAI
{
	protected abstract override int DefaultStateFSM { get; }

	public sealed override Entity Entity => Ped;

	public Ped Ped { get; private set; }

	protected PedAI(Ped ped)
	{
		Ped = ped;
	}
}
