namespace 崴正.Models
{
    public class ProjectSimilarityTargetDto
    {
        public string ProjectType { get; set; } =
            string.Empty;

        public string StructureType { get; set; } =
            string.Empty;

        public string City { get; set; } =
            string.Empty;

        public decimal TotalFloorArea { get; set; }

        public decimal SiteArea { get; set; }

        public int FloorCount { get; set; }

        public int BasementFloorCount { get; set; }

        // In closure-date mode ProjectDate is the estimation as-of calendar date.
        public DateTime ProjectDate { get; set; }
        public bool UseCloseDate { get; set; }
        public int? ExcludeProjectId { get; set; }
    }
}