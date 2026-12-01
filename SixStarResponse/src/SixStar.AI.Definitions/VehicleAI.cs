using GTA;

namespace SixStar.AI.Definitions;

public abstract class VehicleAI : EntityAI, IVehicleAI, IEntityAI
{
	protected abstract override int DefaultStateFSM { get; }

	public sealed override Entity Entity => Vehicle;

	public Vehicle Vehicle { get; private set; }

	protected VehicleAI(Vehicle vehicle)
	{
		Vehicle = vehicle;
	}
}
