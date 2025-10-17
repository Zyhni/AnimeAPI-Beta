namespace ScrapeOtakudesu.Models
{
    public class Anime
    {
        public string Title { get; set; }
        public string Url { get; set; }
        public string ImageUrl { get; set; }
        public string Score { get; set; }
        public string Status { get; set; }
        public string Genre { get; set; }
        public string Synopsis { get; set; }
        public List<Episode> Episodes { get; set; } = new List<Episode>();
    }

    public class Episode
    {
        public string Title { get; set; }
        public string Url { get; set; }
        public string ReleaseDate { get; set; }
        public string StreamUrl { get; set; }
        public List<DownloadLink> DownloadLinks { get; set; } = new List<DownloadLink>();
    }

    public class DownloadLink
    {
        public string Provider { get; set; }
        public string Quality { get; set; }
        public string Url { get; set; }
    }

    public class StreamLink
    {
        public string Provider { get; set; }
        public string Quality { get; set; }
        public string Url { get; set; }
        public string Server { get; set; }
    }
}
