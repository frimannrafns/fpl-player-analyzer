using System.Text.Json;
using FPLAnalyzer.Models;

namespace FPLAnalyzer.Services;

public class FPLApiService
{
    private readonly HttpClient _httpClient;
    private const string BASE_URL = "https://fantasy.premierleague.com/api";

    public FPLApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<BootstrapStatic?> GetBootstrapStaticAsync()
    {
        try
        {
            var url = $"{BASE_URL}/bootstrap-static/";
            Console.WriteLine($"Fetching: {url}");
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"Received {json.Length} characters of JSON");
            return JsonSerializer.Deserialize<BootstrapStatic>(json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching bootstrap-static: {ex.Message}");
            return null;
        }
    }

    public async Task<List<StandingEntry>> GetTop100PlayersAsync()
    {
        var allEntries = new List<StandingEntry>();

        try
        {
            // Get overall league standings (page 1 has top 50)
            // We'll fetch first 2 pages to get top 100
            for (int page = 1; page <= 2; page++)
            {
                var url = $"{BASE_URL}/leagues-classic/314/standings/?page_new_entries=1&page_standings={page}";
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                var standings = JsonSerializer.Deserialize<LeagueStandings>(json);

                if (standings?.standings?.results != null)
                {
                    allEntries.AddRange(standings.standings.results);
                }

                if (standings?.standings?.has_next == false)
                {
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching top 100 players: {ex.Message}");
        }

        return allEntries.Take(100).ToList();
    }

    public async Task<EntryDetail?> GetEntryTeamAsync(int entryId, int? gameweek = null)
    {
        try
        {
            var url = gameweek.HasValue
                ? $"{BASE_URL}/entry/{entryId}/event/{gameweek}/picks/"
                : $"{BASE_URL}/entry/{entryId}/event/1/picks/"; // Default to current/latest gameweek

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<EntryDetail>(json);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching entry team {entryId}: {ex.Message}");
            return null;
        }
    }

    public async Task<int> GetCurrentGameweekAsync()
    {
        try
        {
            var bootstrapData = await GetBootstrapStaticAsync();
            if (bootstrapData?.events != null)
            {
                // Find the current gameweek
                var currentEvent = bootstrapData.events.FirstOrDefault(e => e.is_current);
                if (currentEvent != null)
                {
                    Console.WriteLine($"Current gameweek: {currentEvent.id}");
                    return currentEvent.id;
                }

                // If no current event, find the next one
                var nextEvent = bootstrapData.events.FirstOrDefault(e => e.is_next);
                if (nextEvent != null)
                {
                    Console.WriteLine($"Next gameweek: {nextEvent.id}");
                    return nextEvent.id;
                }

                // Otherwise, find the last finished event
                var lastFinished = bootstrapData.events.LastOrDefault(e => e.finished);
                if (lastFinished != null)
                {
                    Console.WriteLine($"Last finished gameweek: {lastFinished.id}");
                    return lastFinished.id;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting current gameweek: {ex.Message}");
        }

        Console.WriteLine("Defaulting to gameweek 1");
        return 1;
    }

    public async Task<List<Fixture>> GetFixturesAsync()
    {
        try
        {
            var url = $"{BASE_URL}/fixtures/";
            Console.WriteLine($"Fetching fixtures: {url}");
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var fixtures = JsonSerializer.Deserialize<List<Fixture>>(json);
            Console.WriteLine($"Fetched {fixtures?.Count ?? 0} fixtures");
            return fixtures ?? new List<Fixture>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error fetching fixtures: {ex.Message}");
            return new List<Fixture>();
        }
    }
}
