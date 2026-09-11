using System.Net.Http;
using System.Text.RegularExpressions;
async Task DownloadImage(HttpClient client, string imageUrl, string filePath)
{
    if (File.Exists(filePath)){
        Console.WriteLine($"Already exists: {filePath}");
        return;
    }
    if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out Uri? uri)){
        Console.WriteLine($"Invalid Image URL: {imageUrl}");
        return;
    }
    try{
        HttpResponseMessage response = await client.GetAsync(uri);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentType?.MediaType?.StartsWith("image/") != true){
            Console.WriteLine("Response is not an image.");
            return;
        }
        byte[] image = await response.Content.ReadAsByteArrayAsync();
        await File.WriteAllBytesAsync(filePath, image);
        Console.WriteLine($"Downloaded: {filePath}");
    }
    catch (HttpRequestException ex){
        Console.WriteLine($"Download failed: {ex.Message}");
    }
    catch (TaskCanceledException){
        Console.WriteLine("Download timed out.");
    }
}

async Task<string?> GetImageUrl(HttpClient client, ulong imageId)
{
    string url =$"https://steamcommunity.com/sharedfiles/filedetails/?id={imageId}";
    string html = await client.GetStringAsync(url);
    Match match = Regex.Match( html, @"https://images\.steamusercontent\.com/[^""'\s]+");
    if (!match.Success) return null;
    string imageUrl = match.Value;
    int queryIndex = imageUrl.IndexOf('?');
    if (queryIndex >= 0) imageUrl = imageUrl[..queryIndex];
    return imageUrl;
}
async Task<List<ulong>> GetImageID(HttpClient client, string steamId, int isCustom)
{
    List<ulong> files = new();
    string url = isCustom == 0 ? 
        $"https://steamcommunity.com/profiles/{steamId}/screenshots/?appid=0" 
        : $"https://steamcommunity.com/id/{steamId}/screenshots/?appid=0";
    string html = await client.GetStringAsync(url);
    var matches = Regex.Matches(html,@"https:\/\/steamcommunity\.com\/sharedfiles\/filedetails\/\?id=([0-9]+)");
    foreach (Match match in matches){
        if (ulong.TryParse(match.Groups[1].Value, out ulong imageId)) files.Add(imageId);
    }
    return files;
}
long GetSteamId(string steamId){
    long id;
    Match match = Regex.Match( steamId,@"(?:https?://)?steamcommunity\.com/(?:profiles|id)/([a-zA-Z0-9]+)/?");
    if (match.Success){
        return long.TryParse(match.Groups[1].Value, out id) ? id : 0;
    }
    if (Regex.IsMatch(steamId, @"^\d+$")){
        if (long.TryParse(steamId, out id)) return id;
    }
    if (Regex.IsMatch(steamId, @"^\d{17}$") && long.TryParse(steamId, out id))
        return id;
    return 0;
}
int inputTries = 0;
Console.WriteLine("Steam Screenshot Downloader");
Console.WriteLine("---------------------------");
input:
if (inputTries > 3){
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
if(cleanSteamId==0){
    Console.WriteLine("Steam ID is invalid");
    goto input;
}
Console.WriteLine($"clean Steam ID: {cleanSteamId}");
int isCustom;
isCustom=cleanSteamId.ToString().Length == 17? 0:1;
using var client = new HttpClient();
client.Timeout = TimeSpan.FromSeconds(15);
string folder = DateTime.Now.ToString("dd-MM-yyyy");
foreach (ulong imageId in await GetImageID(client, cleanSteamId.ToString(), isCustom))
{
    Console.WriteLine($"Image ID: {imageId}");
    string? imageUrl = await GetImageUrl(client, imageId);
    if (imageUrl != null){
        Console.WriteLine($"Image URL: {imageUrl}");
        Directory.CreateDirectory(folder);
        await DownloadImage( client,imageUrl,Path.Combine(folder, $"screenshot_{imageId}.jpg")
        );
    }
}