namespace SearchEngineChanger.Models;

/// <summary>
/// Configuration model for search engine settings
/// </summary>
public record SearchEngineConfig
(
    string Domain,           // e.g., "search.yahoo.com"
    string DisplayName,      // e.g., "Yahoo"
    string Keyword,          // e.g., "yahoo.com"
    string SearchUrl,        // e.g., "https://search.yahoo.com/search?p={searchTerms}"
    string SuggestUrl,       // e.g., "https://search.yahoo.com/sugg/ie?output=fxjson&command={searchTerms}"
    string IconUrl           // e.g., "https://search.yahoo.com/favicon.ico"
);

