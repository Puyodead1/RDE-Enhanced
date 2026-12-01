using System.Collections.Generic;
using SixStar.Enums;

namespace SixStar.Objects;

public struct SituationWantedResponse
{
	public Dictionary<ResponseWanted, WantedResponse> Response;

	public static SituationWantedResponse Default => new SituationWantedResponse
	{
		Response = new Dictionary<ResponseWanted, WantedResponse>()
	};
}
