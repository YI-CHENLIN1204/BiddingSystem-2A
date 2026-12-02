using System;
using System.Collections.Generic;

namespace 崴正.Models
{
    public class ProjectMaster
    {
        public int ProjectId { get; set; }

        public string ProjectName { get; set; } = string.Empty;

        public decimal? TotalFloorArea { get; set; }
        public decimal? SiteArea { get; set; }
        public int? FloorCount { get; set; }
        
        public int? BasementFloorCount { get; set; }
        public DateTime? StartDate { get; set; }
        // Verified date of final tender closure; never inferred from StartDate.
        public DateTime? CloseDate { get; set; }

        public bool IsDeleted { get; set; }

        public string? ProjectType { get; set; }

        public string? StructureType { get; set; }

        public string? City { get; set; }
        public string? SourceFileName { get; set; }

        public string? SourceFileHash { get; set; }

        public DateTime? ImportedAt { get; set; }

        public string HistoryStatus { get; set; } = "Draft";

        public DateTime? HistoryApprovedAt { get; set; }

        public string? HistoryApprovedBy { get; set; }

        // 一個建案可包含多筆歷史成交紀錄
        public ICollection<HistoricalTransaction> HistoricalTransactions { get; set; }
            = new List<HistoricalTransaction>();
    }
}