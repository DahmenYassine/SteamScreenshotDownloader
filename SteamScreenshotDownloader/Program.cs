using System.Net.Http;
using System.Text.RegularExpressions;

async Task<string> GetSteamID64(long id)
{
    using var client = new HttpClient();
    string url =
        $"https://steamdb.com/en/tools/steam-id-finder?query={id}";
    string html = await client.GetStringAsync(url);
    Match match = Regex.Match(html,@"<span class=""sid-value""(.*?)>(.*?)</span>");
    if (match.Success){
        string steamId64 = match.Groups[2].Value;
        return steamId64;
    }
    return "";
}

long GetSteamId(string steamId)
{
    Match match = Regex.Match(steamId,@"(?:https?://)?steamcommunity\.com/(?:profiles|id)/([a-zA-Z0-9]+)/?"
    );
    if (match.Success){
        return long.TryParse(match.Groups[1].Value,out long id)? id: 0;
    }
    if (Regex.IsMatch(steamId,"([a-zA-Z0-9]+)")){
        return long.Parse(steamId);
    }
    return 0;
}
int inputTries = 0;
Console.WriteLine("Steam Screenshot Downloader");
Console.WriteLine("---------------------------");
input:
if (inputTries > 3)
{
    Console.WriteLine("Exiting Program");
    return;
}
Console.WriteLine("Please enter your Profile URL / SteamID64:");
Console.WriteLine();
string id = Console.ReadLine().Trim();
inputTries++;

if (string.IsNullOrEmpty(id)){
    Console.WriteLine("Make sure you enter your SteamId:");
    goto input;
}
long cleanSteamId = GetSteamId(id);
if(cleanSteamId==0) {
    Console.WriteLine("Steam ID is invalid");
    goto input;
}
Console.WriteLine($"clean Steam ID: {cleanSteamId}");
string html = await GetSteamID64(cleanSteamId);

Console.WriteLine(html);

