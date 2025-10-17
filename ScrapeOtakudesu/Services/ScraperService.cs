using HtmlAgilityPack;
using ScrapeOtakudesu.Models;
using System.Net;

namespace ScrapeOtakudesu.Services
{
    public class ScraperService : IScraperService
    {
        private readonly HttpClient _httpClient;

        public ScraperService(HttpClient httpClient)
        {
            _httpClient = httpClient;
            _httpClient.DefaultRequestHeaders.Add("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        }

        public async Task<List<Anime>> GetPopularAnime()
        {
            var animes = new List<Anime>();
            var html = await _httpClient.GetStringAsync("https://otakudesu.best/");
            var htmlDocument = new HtmlDocument();
            htmlDocument.LoadHtml(html);

            var popularAnimeNodes = htmlDocument.DocumentNode
                .SelectNodes("//div[contains(@class, 'populer')]//ul/li");

            if (popularAnimeNodes != null)
            {
                foreach (var node in popularAnimeNodes)
                {
                    var anime = new Anime
                    {
                        Title = node.SelectSingleNode(".//h4/a")?.InnerText.Trim(),
                        Url = node.SelectSingleNode(".//h4/a")?.GetAttributeValue("href", ""),
                        ImageUrl = node.SelectSingleNode(".//img")?.GetAttributeValue("src", "")
                    };
                    animes.Add(anime);
                }
            }

            return animes;
        }

        public async Task<List<Anime>> GetLatestAnime()
        {
            var animes = new List<Anime>();
            var html = await _httpClient.GetStringAsync("https://otakudesu.best/ongoing-anime/");
            var htmlDocument = new HtmlDocument();
            htmlDocument.LoadHtml(html);

            var animeNodes = htmlDocument.DocumentNode
                .SelectNodes("//div[contains(@class, 'venz')]//ul/li");

            if (animeNodes != null)
            {
                foreach (var node in animeNodes)
                {
                    var anime = new Anime
                    {
                        Title = node.SelectSingleNode(".//h2/a")?.InnerText.Trim(),
                        Url = node.SelectSingleNode(".//h2/a")?.GetAttributeValue("href", ""),
                        ImageUrl = node.SelectSingleNode(".//img")?.GetAttributeValue("src", ""),
                        Score = node.SelectSingleNode(".//div[contains(@class, 'score')]")?.InnerText.Trim(),
                        Status = node.SelectSingleNode(".//div[contains(@class, 'epztipe')]")?.InnerText.Trim()
                    };
                    animes.Add(anime);
                }
            }

            return animes;
        }

        public async Task<Anime> GetAnimeDetail(string animeUrl)
        {
            var html = await _httpClient.GetStringAsync(animeUrl);
            var htmlDocument = new HtmlDocument();
            htmlDocument.LoadHtml(html);

            var anime = new Anime();

            try
            {
                // Get title
                anime.Title = htmlDocument.DocumentNode
                    .SelectSingleNode("//div[contains(@class, 'jdlrx')]//h1")?.InnerText.Trim()
                    ?? htmlDocument.DocumentNode.SelectSingleNode("//h1")?.InnerText.Trim();

                // Get image
                anime.ImageUrl = htmlDocument.DocumentNode
                    .SelectSingleNode("//div[contains(@class, 'fotoanime')]//img")?.GetAttributeValue("src", "");

                // Get synopsis
                anime.Synopsis = htmlDocument.DocumentNode
                    .SelectSingleNode("//div[contains(@class, 'sinopsisc')]")?.InnerText.Trim();

                // Get anime info
                var infoNodes = htmlDocument.DocumentNode.SelectNodes("//div[contains(@class, 'infozin')]//div");
                if (infoNodes != null)
                {
                    foreach (var node in infoNodes)
                    {
                        var text = node.InnerText.Trim();
                        if (text.Contains("Genre"))
                            anime.Genre = node.SelectSingleNode("./span")?.InnerText.Trim();
                        else if (text.Contains("Status"))
                            anime.Status = node.SelectSingleNode("./span")?.InnerText.Trim();
                        else if (text.Contains("Score"))
                            anime.Score = node.SelectSingleNode("./span")?.InnerText.Trim();
                    }
                }

                // Get episodes
                var episodeNodes = htmlDocument.DocumentNode
                    .SelectNodes("//div[contains(@class, 'episodelist')]//ul/li");

                if (episodeNodes != null)
                {
                    foreach (var node in episodeNodes)
                    {
                        var episodeLink = node.SelectSingleNode(".//a");
                        if (episodeLink != null)
                        {
                            var episode = new Episode
                            {
                                Title = episodeLink.InnerText.Trim(),
                                Url = episodeLink.GetAttributeValue("href", ""),
                                ReleaseDate = node.SelectSingleNode(".//span")?.InnerText.Trim()
                            };
                            anime.Episodes.Add(episode);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error scraping anime detail: {ex.Message}");
            }

            return anime;
        }

        public async Task<Episode> GetEpisodeDetail(string episodeUrl)
        {
            var episode = new Episode();

            try
            {
                var html = await _httpClient.GetStringAsync(episodeUrl);
                var htmlDocument = new HtmlDocument();
                htmlDocument.LoadHtml(html);

                // Get episode title
                episode.Title = htmlDocument.DocumentNode
                    .SelectSingleNode("//h1[contains(@class, 'entry-title')]")?.InnerText.Trim();

                episode.Url = episodeUrl;

                // FOKUS: Mencari stream URL dari iframe
                episode.StreamUrl = await FindStreamUrl(htmlDocument);

                // Juga scrape download links
                episode.DownloadLinks = await ScrapeDownloadLinks(htmlDocument);

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error scraping episode detail: {ex.Message}");
            }

            return episode;
        }

        private async Task<string> FindStreamUrl(HtmlDocument htmlDocument)
        {
            try
            {
                // Method 1: Cari iframe dengan src yang mengandung "desustream"
                var iframes = htmlDocument.DocumentNode.SelectNodes("//iframe");
                if (iframes != null)
                {
                    foreach (var iframe in iframes)
                    {
                        var src = iframe.GetAttributeValue("src", "");
                        if (!string.IsNullOrEmpty(src) && src.Contains("desustream"))
                        {
                            return src;
                        }
                    }
                }

                // Method 2: Cari embedded players lainnya
                var embedNodes = htmlDocument.DocumentNode.SelectNodes("//embed");
                if (embedNodes != null)
                {
                    foreach (var embed in embedNodes)
                    {
                        var src = embed.GetAttributeValue("src", "");
                        if (!string.IsNullOrEmpty(src) && (src.Contains("desustream") || src.Contains("stream")))
                        {
                            return src;
                        }
                    }
                }

                // Method 3: Cari di script tags untuk stream URL
                var scriptNodes = htmlDocument.DocumentNode.SelectNodes("//script");
                if (scriptNodes != null)
                {
                    foreach (var script in scriptNodes)
                    {
                        var scriptContent = script.InnerText;
                        if (scriptContent.Contains("desustream"))
                        {
                            // Extract URL dari JavaScript
                            var urlPatterns = new[] {
                                @"['""](https?://[^'""]*desustream[^'""]*)['""]",
                                @"['""](//[^'""]*desustream[^'""]*)['""]",
                                @"(https?://[^\s""'<>]*desustream[^\s""'<>]*)"
                            };

                            foreach (var pattern in urlPatterns)
                            {
                                var matches = System.Text.RegularExpressions.Regex.Matches(scriptContent, pattern);
                                foreach (System.Text.RegularExpressions.Match match in matches)
                                {
                                    if (match.Groups.Count > 1)
                                    {
                                        var url = match.Groups[1].Value;
                                        if (!string.IsNullOrEmpty(url))
                                        {
                                            return url.StartsWith("//") ? "https:" + url : url;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                // Method 4: Cari link yang mengandung "desustream"
                var links = htmlDocument.DocumentNode.SelectNodes("//a");
                if (links != null)
                {
                    foreach (var link in links)
                    {
                        var href = link.GetAttributeValue("href", "");
                        if (!string.IsNullOrEmpty(href) && href.Contains("desustream"))
                        {
                            return href;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error finding stream URL: {ex.Message}");
            }

            return null;
        }

        private async Task<List<DownloadLink>> ScrapeDownloadLinks(HtmlDocument htmlDocument)
        {
            var downloadLinks = new List<DownloadLink>();

            try
            {
                // Cari semua section download
                var downloadSections = htmlDocument.DocumentNode
                    .SelectNodes("//div[contains(@class, 'download')]");

                if (downloadSections != null)
                {
                    foreach (var section in downloadSections)
                    {
                        var links = section.SelectNodes(".//a");
                        if (links != null)
                        {
                            foreach (var link in links)
                            {
                                var linkText = link.InnerText.Trim();
                                var linkUrl = link.GetAttributeValue("href", "");

                                if (!string.IsNullOrEmpty(linkUrl) && linkText.ToLower().Contains("download"))
                                {
                                    var downloadLink = new DownloadLink
                                    {
                                        Provider = GetProviderFromText(linkText),
                                        Quality = GetQualityFromText(linkText),
                                        Url = linkUrl
                                    };
                                    downloadLinks.Add(downloadLink);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error scraping download links: {ex.Message}");
            }

            return downloadLinks;
        }

        private string GetProviderFromText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "Unknown";

            text = text.ToLower();

            if (text.Contains("mega")) return "Mega";
            if (text.Contains("google")) return "Google Drive";
            if (text.Contains("uptobox")) return "Uptobox";
            if (text.Contains("mediafire")) return "Mediafire";
            if (text.Contains("odfiles")) return "ODFiles";
            if (text.Contains("pdrain")) return "Pdrain";
            if (text.Contains("acefile")) return "Acefile";
            if (text.Contains("gofile")) return "GoFile";
            if (text.Contains("kfiles")) return "KFiles";

            return "Unknown";
        }

        private string GetQualityFromText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "Unknown";

            text = text.ToLower();

            if (text.Contains("480p")) return "480p";
            if (text.Contains("720p")) return "720p";
            if (text.Contains("1080p")) return "1080p";
            if (text.Contains("360p")) return "360p";

            return "Auto";
        }
    }
}