using System.Collections.Generic;

namespace SixStar.Objects;

public struct VMSInfo
{
	public struct MessageList
	{
		public string SpecificAgency;

		public List<int> List;
	}

	public MessageList Taunts;

	public MessageList SurrenderTaunts;

	public MessageList TrevorTaunts;

	public MessageList FranklinTaunts;

	public MessageList MichaelTaunts;

	public MessageList CheaterTaunts;

	public MessageList PublicWarnings;

	public MessageList MilitaryWarnings;

	public MessageList LeaveAreaWarning;
}
