namespace FPLAnalyzer.Models;

public class BootstrapStatic
{
    public List<Element> elements { get; set; } = new();
    public List<Team> teams { get; set; } = new();
    public List<Event> events { get; set; } = new();
}

public class Event
{
    public int id { get; set; }
    public bool is_current { get; set; }
    public bool is_next { get; set; }
    public bool finished { get; set; }
}

public class Element
{
    public int id { get; set; }
    public string first_name { get; set; } = string.Empty;
    public string second_name { get; set; } = string.Empty;
    public string web_name { get; set; } = string.Empty;
    public int team { get; set; }
    public int element_type { get; set; }
    public int now_cost { get; set; }
    public string selected_by_percent { get; set; } = "0";
    public string form { get; set; } = string.Empty;
    public int total_points { get; set; }
    public string points_per_game { get; set; } = "0";
}

public class Team
{
    public int id { get; set; }
    public string name { get; set; } = string.Empty;
    public string short_name { get; set; } = string.Empty;
}

public class LeagueStandings
{
    public StandingsData standings { get; set; } = new();
}

public class StandingsData
{
    public List<StandingEntry> results { get; set; } = new();
    public bool has_next { get; set; }
}

public class StandingEntry
{
    public int entry { get; set; }
    public string entry_name { get; set; } = string.Empty;
    public string player_name { get; set; } = string.Empty;
    public int rank { get; set; }
    public int total { get; set; }
}

public class EntryDetail
{
    public List<EntryPick> picks { get; set; } = new();
}

public class EntryPick
{
    public int element { get; set; }
    public int position { get; set; }
    public bool is_captain { get; set; }
    public bool is_vice_captain { get; set; }
}

public class PlayerSuggestion
{
    public string PlayerName { get; set; } = string.Empty;
    public string TeamName { get; set; } = string.Empty;
    public double OwnershipPercentage { get; set; }
    public int TotalPoints { get; set; }
    public double Form { get; set; }
    public decimal Price { get; set; }
    public string Recommendation { get; set; } = string.Empty;
    public int PickedByTopManagers { get; set; }
    public List<string> UpcomingFixtures { get; set; } = new();
    public int FixtureDifficultyScore { get; set; }
}

public class PersonalTeamAnalysis
{
    public int EntryId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public List<TeamPlayer> Squad { get; set; } = new();
    public List<TeamPlayer> RecommendedLineup { get; set; } = new();
    public List<PlayerSuggestion> BuyRecommendations { get; set; } = new();
    public List<TeamPlayer> SellRecommendations { get; set; } = new();
}

public class TeamPlayer
{
    public int ElementId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string TeamName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public int TotalPoints { get; set; }
    public double Form { get; set; }
    public decimal Price { get; set; }
    public int PickedByTopManagers { get; set; }
    public double TopManagerOwnership { get; set; }
    public bool InCurrentLineup { get; set; }
    public bool RecommendStart { get; set; }
    public string Recommendation { get; set; } = string.Empty;
    public List<string> UpcomingFixtures { get; set; } = new();
    public int FixtureDifficultyScore { get; set; }
}

public class Fixture
{
    public int id { get; set; }
    public int @event { get; set; }
    public int team_h { get; set; }
    public int team_a { get; set; }
    public int team_h_difficulty { get; set; }
    public int team_a_difficulty { get; set; }
    public string kickoff_time { get; set; } = string.Empty;
    public bool finished { get; set; }
}

public class TeamFixtureInfo
{
    public int TeamId { get; set; }
    public string TeamName { get; set; } = string.Empty;
    public List<FixtureDetail> UpcomingFixtures { get; set; } = new();
    public double AverageDifficulty { get; set; }
}

public class FixtureDetail
{
    public string Opponent { get; set; } = string.Empty;
    public bool IsHome { get; set; }
    public int Difficulty { get; set; }
    public int Gameweek { get; set; }
}
