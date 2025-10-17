using ScrapeOtakudesu.Models;
using System.Xml.Linq;

namespace ScrapeOtakudesu.Services
{
    public interface IScraperService
    {
        Task<List<Anime>> GetLatestAnime();
        Task<Anime> GetAnimeDetail(string animeUrl);
        Task<Episode> GetEpisodeDetail(string episodeUrl);
    }
}
