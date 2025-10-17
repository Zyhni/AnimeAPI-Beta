using Microsoft.AspNetCore.Mvc;
using ScrapeOtakudesu.Models;
using ScrapeOtakudesu.Services;

namespace ScrapeOtakudesu.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AnimeController : ControllerBase
    {
        private readonly IScraperService _scraperService;

        public AnimeController(IScraperService scraperService)
        {
            _scraperService = scraperService;
        }

        [HttpGet("latest")]
        public async Task<ActionResult<List<Anime>>> GetLatestAnime()
        {
            try
            {
                var animes = await _scraperService.GetLatestAnime();
                return Ok(animes);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpGet("detail")]
        public async Task<ActionResult<Anime>> GetAnimeDetail([FromQuery] string url)
        {
            try
            {
                var anime = await _scraperService.GetAnimeDetail(url);
                return Ok(anime);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        [HttpGet("episode")]
        public async Task<ActionResult<Episode>> GetEpisodeDetail([FromQuery] string url)
        {
            try
            {
                var episode = await _scraperService.GetEpisodeDetail(url);
                return Ok(episode);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }
    }
}