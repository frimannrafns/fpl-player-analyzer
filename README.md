# FPL Player Analyzer

A .NET web application that analyzes the top 100 Fantasy Premier League managers and provides player buy/sell recommendations based on their team selections.

## Features

### General Analysis
- Fetches real-time data from the Fantasy Premier League API
- Analyzes the squads of the top 100 managers
- Provides player recommendations categorized as:
  - **Essential** (50%+ ownership among top 100)
  - **Strong Buy** (30-49% ownership)
  - **Consider** (15-29% ownership)
  - **Sell Candidates** (highly owned overall but not by top managers)

### Personal Team Analysis (NEW!)
- Enter your FPL team ID to get personalized recommendations
- **Recommended Starting Lineup**: Best 11 players based on top manager ownership, fixture difficulty, and form
- **Buy Recommendations**: Players highly owned by elite managers that you don't have, prioritized by upcoming fixtures
- **Sell Recommendations**: Players in your squad with low top manager ownership
- **Squad Overview**: Complete analysis of your 15-player squad with ownership stats and upcoming fixtures
- **Fixture Consideration**: Shows next 3 fixtures for each player with difficulty ratings (★ symbols indicate easier matches)

## How to Run

1. Navigate to the project directory:
   ```bash
   cd FPLAnalyzer
   ```

2. Run the application:
   ```bash
   dotnet run
   ```

3. Open your browser and navigate to the URL shown (typically `https://localhost:5001` or `http://localhost:5000`)

4. Choose one of two options:
   - **Analyze Top 100**: See what players elite managers are picking
   - **Analyze My Team**: Get personalized recommendations for your team (requires your FPL team ID)

## Finding Your Team ID

Your FPL team ID can be found in the URL when viewing your team:
```
https://fantasy.premierleague.com/entry/YOUR-TEAM-ID-HERE/event/10
```
For example, if the URL is `https://fantasy.premierleague.com/entry/123456/event/10`, your team ID is `123456`.

## How It Works

1. **Data Collection**: The application fetches data from the Fantasy Premier League public API:
   - Player statistics from `/api/bootstrap-static/`
   - Top 100 manager standings from league standings endpoint
   - Individual team picks for each of the top 100 managers

2. **Analysis**: The analyzer:
   - Counts how many top managers own each player
   - Calculates ownership percentages among elite managers
   - Compares top manager ownership with overall ownership
   - Identifies essential players and sell candidates

3. **Recommendations**: Players are categorized based on:
   - Ownership among top 100 managers
   - Overall ownership statistics
   - Form and points scored
   - Price value

## Technical Details

- **Framework**: ASP.NET Core 9.0 MVC
- **Language**: C# 12
- **API**: Fantasy Premier League public API
- **Architecture**: Clean separation of concerns with Services, Controllers, and Views

## Project Structure

```
FPLAnalyzer/
├── Controllers/
│   ├── FPLController.cs       # Handles FPL analysis requests
│   └── HomeController.cs      # Default home controller
├── Models/
│   └── FPLModels.cs           # Data models for API responses
├── Services/
│   ├── FPLApiService.cs       # API client for FPL endpoints
│   └── PlayerAnalyzerService.cs # Analysis logic
└── Views/
    ├── FPL/
    │   ├── Index.cshtml           # Landing page
    │   ├── Analyze.cshtml         # Top 100 analysis results
    │   ├── MyTeam.cshtml          # Personal team input page
    │   └── AnalyzeMyTeam.cshtml   # Personal team analysis results
    └── Home/
        └── Index.cshtml           # Home page
```

## Notes

- The analysis may take 1-2 minutes as it fetches data from 100 individual teams
- A small delay is added between API calls to avoid rate limiting
- The application uses the current/latest gameweek data

## Future Enhancements

Potential improvements could include:
- Caching results to improve performance
- Historical trend analysis
- Fixture difficulty comparison
- Team composition suggestions
- Price change predictions
