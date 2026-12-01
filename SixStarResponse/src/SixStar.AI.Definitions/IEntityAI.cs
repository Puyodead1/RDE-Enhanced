using GTA;

namespace SixStar.AI.Definitions;

public interface IEntityAI
{
	bool Dispose { get; }

	Entity Entity { get; }

	void Abort();

	void Update();
}
