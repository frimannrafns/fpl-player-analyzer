using FPLAnalyzer.Models;

namespace FPLAnalyzer.Services;

public class PlayerAnalyzerService
{
    private readonly FPLApiService _apiService;

    public PlayerAnalyzerService(FPLApiService apiService)
    {
        _apiService = apiService;
    }

    public async Task<List<PlayerSuggestion>> GetPlayerSuggestionsAsync()
    {
        Console.WriteLine("Starting player analysis...");

        // Get bootstrap data (all players and teams)
        var bootstrapData = await _apiService.GetBootstrapStaticAsync();
        if (bootstrapData == null)
        {
            Console.WriteLine("ERROR: Failed to fetch bootstrap data");
            return new List<PlayerSuggestion>();
        }
        Console.WriteLine($"Bootstrap data loaded: {bootstrapData.elements?.Count ?? 0} players, {bootstrapData.teams?.Count ?? 0} teams");

        // Get top 100 players
        var topPlayers = await _apiService.GetTop100PlayersAsync();
        Console.WriteLine($"Fetched {topPlayers.Count} top managers");
        if (topPlayers.Count == 0)
        {
            Console.WriteLine("ERROR: No top players found");
            return new List<PlayerSuggestion>();
        }

        // Get current gameweek
        var currentGameweek = await _apiService.GetCurrentGameweekAsync();
        Console.WriteLine($"Current gameweek: {currentGameweek}");

        // Collect player picks from top 100 managers
        var playerPickCounts = new Dictionary<int, int>();
        int processedCount = 0;
        int successCount = 0;

        foreach (var entry in topPlayers.Take(100))
        {
            processedCount++;
            var teamDetail = await _apiService.GetEntryTeamAsync(entry.entry, currentGameweek);
            if (teamDetail?.picks != null)
            {
                successCount++;
                foreach (var pick in teamDetail.picks)
                {
                    if (playerPickCounts.ContainsKey(pick.element))
                    {
                        playerPickCounts[pick.element]++;
                    }
                    else
                    {
                        playerPickCounts[pick.element] = 1;
                    }
                }
            }

            if (processedCount % 10 == 0)
            {
                Console.WriteLine($"Processed {processedCount}/100 managers, {successCount} successful");
            }

            // Add small delay to avoid rate limiting
            await Task.Delay(100);
        }

        Console.WriteLine($"Total: Processed {processedCount} managers, {successCount} successful, {playerPickCounts.Count} unique players");

        // Create team lookup
        var teamLookup = bootstrapData.teams.ToDictionary(t => t.id, t => t.short_name);

        // Analyze and create suggestions
        var suggestions = new List<PlayerSuggestion>();

        foreach (var kvp in playerPickCounts.OrderByDescending(x => x.Value))
        {
            var player = bootstrapData.elements.FirstOrDefault(e => e.id == kvp.Key);
            if (player == null) continue;

            var pickedByTop = kvp.Value;
            var pickPercentage = (pickedByTop / 100.0) * 100;
            var selectedByPercent = double.TryParse(player.selected_by_percent, out var sbp) ? sbp : 0;

            // Determine recommendation
            string recommendation = "";
            if (pickPercentage >= 50)
            {
                recommendation = "Strong Buy - Essential player";
            }
            else if (pickPercentage >= 30)
            {
                recommendation = "Buy - Highly owned by top managers";
            }
            else if (pickPercentage >= 15)
            {
                recommendation = "Consider - Popular among top managers";
            }
            else if (selectedByPercent > 20 && pickPercentage < 10)
            {
                recommendation = "Consider Selling - Low ownership by top managers";
            }

            if (!string.IsNullOrEmpty(recommendation))
            {
                suggestions.Add(new PlayerSuggestion
                {
                    PlayerName = $"{player.first_name} {player.second_name}",
                    TeamName = teamLookup.GetValueOrDefault(player.team, "Unknown"),
                    OwnershipPercentage = pickPercentage,
                    TotalPoints = player.total_points,
                    Form = double.TryParse(player.form, out var form) ? form : 0,
                    Price = player.now_cost / 10.0m,
                    Recommendation = recommendation,
                    PickedByTopManagers = pickedByTop
                });
            }
        }

        // Also check highly owned players not picked by top managers (sell candidates)
        var notPickedByTopManagers = bootstrapData.elements
            .Where(e => !playerPickCounts.ContainsKey(e.id) && (double.TryParse(e.selected_by_percent, out var sbp) && sbp > 15))
            .OrderByDescending(e => double.TryParse(e.selected_by_percent, out var sbp) ? sbp : 0)
            .Take(20);

        foreach (var player in notPickedByTopManagers)
        {
            suggestions.Add(new PlayerSuggestion
            {
                PlayerName = $"{player.first_name} {player.second_name}",
                TeamName = teamLookup.GetValueOrDefault(player.team, "Unknown"),
                OwnershipPercentage = 0,
                TotalPoints = player.total_points,
                Form = double.TryParse(player.form, out var form) ? form : 0,
                Price = player.now_cost / 10.0m,
                Recommendation = "Sell - Highly owned overall but not by top managers",
                PickedByTopManagers = 0
            });
        }

        var finalSuggestions = suggestions.OrderByDescending(s => s.PickedByTopManagers).ToList();
        Console.WriteLine($"Analysis complete: {finalSuggestions.Count} suggestions generated");
        return finalSuggestions;
    }

    public async Task<PersonalTeamAnalysis?> AnalyzePersonalTeamAsync(int entryId)
    {
        Console.WriteLine($"Starting personal team analysis for entry {entryId}...");

        // Get bootstrap data
        var bootstrapData = await _apiService.GetBootstrapStaticAsync();
        if (bootstrapData == null)
        {
            Console.WriteLine("ERROR: Failed to fetch bootstrap data");
            return null;
        }

        // Get current gameweek
        var currentGameweek = await _apiService.GetCurrentGameweekAsync();

        // Get user's team
        var userTeam = await _apiService.GetEntryTeamAsync(entryId, currentGameweek);
        if (userTeam?.picks == null)
        {
            Console.WriteLine("ERROR: Failed to fetch user team");
            return null;
        }

        // Get top 100 managers
        var topPlayers = await _apiService.GetTop100PlayersAsync();
        if (topPlayers.Count == 0)
        {
            Console.WriteLine("ERROR: No top players found");
            return null;
        }

        // Collect player ownership among top 100
        var playerPickCounts = new Dictionary<int, int>();
        int processedCount = 0;

        foreach (var entry in topPlayers.Take(100))
        {
            processedCount++;
            var teamDetail = await _apiService.GetEntryTeamAsync(entry.entry, currentGameweek);
            if (teamDetail?.picks != null)
            {
                foreach (var pick in teamDetail.picks)
                {
                    if (playerPickCounts.ContainsKey(pick.element))
                    {
                        playerPickCounts[pick.element]++;
                    }
                    else
                    {
                        playerPickCounts[pick.element] = 1;
                    }
                }
            }

            if (processedCount % 10 == 0)
            {
                Console.WriteLine($"Processed {processedCount}/100 managers");
            }

            await Task.Delay(100);
        }

        // Create team lookup
        var teamLookup = bootstrapData.teams.ToDictionary(t => t.id, t => t.short_name);
        var positionNames = new Dictionary<int, string>
        {
            { 1, "GK" },
            { 2, "DEF" },
            { 3, "MID" },
            { 4, "FWD" }
        };

        // Get fixture data
        Console.WriteLine("Fetching fixture data...");
        var fixtureInfo = await BuildFixtureInfoAsync(currentGameweek, teamLookup);

        // Analyze user's squad
        var squad = new List<TeamPlayer>();
        foreach (var pick in userTeam.picks)
        {
            var player = bootstrapData.elements.FirstOrDefault(e => e.id == pick.element);
            if (player == null) continue;

            var topManagerPicks = playerPickCounts.GetValueOrDefault(pick.element, 0);
            var topManagerOwnership = (topManagerPicks / 100.0) * 100;

            // Get fixture info for this player's team
            var teamFixtures = fixtureInfo.GetValueOrDefault(player.team);
            var upcomingFixturesDisplay = new List<string>();
            var fixtureDifficulty = 0;

            if (teamFixtures?.UpcomingFixtures.Any() == true)
            {
                foreach (var fixture in teamFixtures.UpcomingFixtures.Take(3))
                {
                    var homeAway = fixture.IsHome ? "(H)" : "(A)";
                    var difficultyStars = new string('★', 6 - fixture.Difficulty); // Easier = more stars
                    upcomingFixturesDisplay.Add($"GW{fixture.Gameweek}: {fixture.Opponent} {homeAway} {difficultyStars}");
                }
                fixtureDifficulty = (int)teamFixtures.AverageDifficulty;
            }

            squad.Add(new TeamPlayer
            {
                ElementId = player.id,
                PlayerName = $"{player.first_name} {player.second_name}",
                TeamName = teamLookup.GetValueOrDefault(player.team, "Unknown"),
                Position = positionNames.GetValueOrDefault(player.element_type, "?"),
                TotalPoints = player.total_points,
                Form = double.TryParse(player.form, out var form) ? form : 0,
                Price = player.now_cost / 10.0m,
                PickedByTopManagers = topManagerPicks,
                TopManagerOwnership = topManagerOwnership,
                InCurrentLineup = pick.position <= 11,
                UpcomingFixtures = upcomingFixturesDisplay,
                FixtureDifficultyScore = fixtureDifficulty
            });
        }

        // Recommend lineup based on top manager ownership, fixture difficulty, and form
        // Lower fixture difficulty score is better (easier fixtures)
        var recommendedLineup = squad
            .OrderByDescending(p => p.PickedByTopManagers)
            .ThenBy(p => p.FixtureDifficultyScore) // Easier fixtures first
            .ThenByDescending(p => p.Form)
            .ThenByDescending(p => p.TotalPoints)
            .ToList();

        // Mark top 11 as recommended starters (respecting formation rules)
        // Consider fixture difficulty in selection
        var gk = squad.Where(p => p.Position == "GK")
            .OrderByDescending(p => p.PickedByTopManagers)
            .ThenBy(p => p.FixtureDifficultyScore)
            .Take(1).ToList();
        var def = squad.Where(p => p.Position == "DEF")
            .OrderByDescending(p => p.PickedByTopManagers)
            .ThenBy(p => p.FixtureDifficultyScore)
            .ThenByDescending(p => p.Form)
            .Take(4).ToList();
        var mid = squad.Where(p => p.Position == "MID")
            .OrderByDescending(p => p.PickedByTopManagers)
            .ThenBy(p => p.FixtureDifficultyScore)
            .ThenByDescending(p => p.Form)
            .Take(4).ToList();
        var fwd = squad.Where(p => p.Position == "FWD")
            .OrderByDescending(p => p.PickedByTopManagers)
            .ThenBy(p => p.FixtureDifficultyScore)
            .ThenByDescending(p => p.Form)
            .Take(2).ToList();

        var bestLineup = gk.Concat(def).Concat(mid).Concat(fwd).ToList();
        foreach (var player in bestLineup)
        {
            player.RecommendStart = true;
        }

        // Sell recommendations - players not owned by top managers
        var sellCandidates = squad
            .Where(p => p.TopManagerOwnership < 10)
            .OrderBy(p => p.TopManagerOwnership)
            .Take(5)
            .ToList();

        foreach (var player in sellCandidates)
        {
            player.Recommendation = $"Only {player.PickedByTopManagers}/100 top managers own this player";
        }

        // Buy recommendations - highly owned by top managers but not in user's squad
        var userPlayerIds = squad.Select(p => p.ElementId).ToHashSet();
        var buyRecommendations = new List<PlayerSuggestion>();

        foreach (var kvp in playerPickCounts.OrderByDescending(x => x.Value).Take(50))
        {
            if (userPlayerIds.Contains(kvp.Key)) continue;

            var player = bootstrapData.elements.FirstOrDefault(e => e.id == kvp.Key);
            if (player == null) continue;

            var topManagerPicks = kvp.Value;
            var topManagerOwnership = (topManagerPicks / 100.0) * 100;

            if (topManagerOwnership >= 30)
            {
                // Get fixture info
                var teamFixtures = fixtureInfo.GetValueOrDefault(player.team);
                var upcomingFixturesDisplay = new List<string>();
                var fixtureDifficulty = 0;

                if (teamFixtures?.UpcomingFixtures.Any() == true)
                {
                    foreach (var fixture in teamFixtures.UpcomingFixtures.Take(3))
                    {
                        var homeAway = fixture.IsHome ? "(H)" : "(A)";
                        var difficultyStars = new string('★', 6 - fixture.Difficulty);
                        upcomingFixturesDisplay.Add($"GW{fixture.Gameweek}: {fixture.Opponent} {homeAway} {difficultyStars}");
                    }
                    fixtureDifficulty = (int)teamFixtures.AverageDifficulty;
                }

                var recommendation = topManagerOwnership >= 50 ? "Essential - Highly recommended" : "Strong buy candidate";
                if (fixtureDifficulty <= 2)
                {
                    recommendation += " + Easy fixtures!";
                }

                buyRecommendations.Add(new PlayerSuggestion
                {
                    PlayerName = $"{player.first_name} {player.second_name}",
                    TeamName = teamLookup.GetValueOrDefault(player.team, "Unknown"),
                    OwnershipPercentage = topManagerOwnership,
                    TotalPoints = player.total_points,
                    Form = double.TryParse(player.form, out var form) ? form : 0,
                    Price = player.now_cost / 10.0m,
                    Recommendation = recommendation,
                    PickedByTopManagers = topManagerPicks,
                    UpcomingFixtures = upcomingFixturesDisplay,
                    FixtureDifficultyScore = fixtureDifficulty
                });
            }
        }

        // Sort buy recommendations considering fixtures
        buyRecommendations = buyRecommendations
            .OrderByDescending(p => p.PickedByTopManagers)
            .ThenBy(p => p.FixtureDifficultyScore)
            .ToList();

        Console.WriteLine($"Personal team analysis complete");

        return new PersonalTeamAnalysis
        {
            EntryId = entryId,
            TeamName = "Your Team",
            Squad = squad,
            RecommendedLineup = bestLineup,
            BuyRecommendations = buyRecommendations.Take(10).ToList(),
            SellRecommendations = sellCandidates
        };
    }

    private async Task<Dictionary<int, TeamFixtureInfo>> BuildFixtureInfoAsync(int currentGameweek, Dictionary<int, string> teamLookup)
    {
        var fixtures = await _apiService.GetFixturesAsync();
        var fixtureInfo = new Dictionary<int, TeamFixtureInfo>();

        // Initialize fixture info for all teams
        foreach (var team in teamLookup)
        {
            fixtureInfo[team.Key] = new TeamFixtureInfo
            {
                TeamId = team.Key,
                TeamName = team.Value,
                UpcomingFixtures = new List<FixtureDetail>()
            };
        }

        // Get next 3 gameweeks of fixtures
        var upcomingFixtures = fixtures
            .Where(f => !f.finished && f.@event >= currentGameweek && f.@event <= currentGameweek + 2)
            .OrderBy(f => f.@event)
            .ToList();

        foreach (var fixture in upcomingFixtures)
        {
            // Home team
            if (fixtureInfo.ContainsKey(fixture.team_h))
            {
                fixtureInfo[fixture.team_h].UpcomingFixtures.Add(new FixtureDetail
                {
                    Opponent = teamLookup.GetValueOrDefault(fixture.team_a, "?"),
                    IsHome = true,
                    Difficulty = fixture.team_h_difficulty,
                    Gameweek = fixture.@event
                });
            }

            // Away team
            if (fixtureInfo.ContainsKey(fixture.team_a))
            {
                fixtureInfo[fixture.team_a].UpcomingFixtures.Add(new FixtureDetail
                {
                    Opponent = teamLookup.GetValueOrDefault(fixture.team_h, "?"),
                    IsHome = false,
                    Difficulty = fixture.team_a_difficulty,
                    Gameweek = fixture.@event
                });
            }
        }

        // Calculate average difficulty
        foreach (var team in fixtureInfo.Values)
        {
            if (team.UpcomingFixtures.Any())
            {
                team.AverageDifficulty = team.UpcomingFixtures.Average(f => f.Difficulty);
            }
        }

        return fixtureInfo;
    }
}
