using System.Globalization;
using Microsoft.EntityFrameworkCore;
using 崴正.Data;
using 崴正.Models;

namespace 崴正.Services
{
    public class ProjectManagementService
    {
        private readonly ApplicationDbContext _context;
        private readonly AuditLogService _auditLogService;
        private readonly FinalBidService _finalBidService;

        public ProjectManagementService(
            ApplicationDbContext context,
            AuditLogService auditLogService,
            FinalBidService finalBidService)
        {
            _context = context;
            _auditLogService = auditLogService;
            _finalBidService = finalBidService;
        }


        public async Task<List<ProjectManagementDto>>
            GetProjectsAsync(
                string? search = null)
        {
            var query =
                _context.ProjectMasters
                    .AsNoTracking()
                    .Where(x =>
                        !x.IsDeleted);

            if (!string.IsNullOrWhiteSpace(search))
            {
                string pattern =
                    $"%{search.Trim()}%";

                query = query.Where(x =>
                    EF.Functions.ILike(
                        x.ProjectName,
                        pattern
                    )
                    ||
                    (
                        x.City != null &&
                        EF.Functions.ILike(
                            x.City,
                            pattern
                        )
                    )
                );
            }

            var projects =
                await query
                    .OrderByDescending(x => x.CloseDate.HasValue)
                    .ThenByDescending(x => x.CloseDate)
                    .ThenByDescending(x =>
                        x.ProjectId)
                    .ToListAsync();

            var projectIds =
                projects
                    .Select(x =>
                        x.ProjectId)
                    .ToList();

            var finalBidCounts =
                await _context.FinalBidItems
                    .AsNoTracking()
                    .Where(x =>
                        projectIds.Contains(
                            x.ProjectMasterId
                        ))
                    .GroupBy(x =>
                        x.ProjectMasterId)
                    .Select(g => new
                    {
                        ProjectId =
                            g.Key,

                        Count =
                            g.Count()
                    })
                    .ToDictionaryAsync(
                        x => x.ProjectId,
                        x => x.Count
                    );

            var historyCounts =
                await _context.HistoricalTransactions
                    .AsNoTracking()
                    .Where(x =>
                        x.ProjectMasterId.HasValue &&
                        projectIds.Contains(
                            x.ProjectMasterId.Value
                        ) &&
                        !x.IsDeleted)
                    .GroupBy(x =>
                        x.ProjectMasterId!.Value)
                    .Select(g => new
                    {
                        ProjectId =
                            g.Key,

                        Count =
                            g.Count()
                    })
                    .ToDictionaryAsync(
                        x => x.ProjectId,
                        x => x.Count
                    );

            return projects
                .Select(project =>
                {
                    int finalBidItemCount =
                        finalBidCounts
                            .TryGetValue(
                                project.ProjectId,
                                out var bidCount)
                            ? bidCount
                            : 0;

                    int historicalCount =
                        historyCounts
                            .TryGetValue(
                                project.ProjectId,
                                out var historyCount)
                            ? historyCount
                            : 0;

                    return new ProjectManagementDto
                    {
                        ProjectId =
                            project.ProjectId,

                        ProjectName =
                            project.ProjectName,

                        ProjectType =
                            project.ProjectType,

                        StructureType =
                            project.StructureType,

                        City =
                            project.City,

                        TotalFloorArea =
                            project.TotalFloorArea,

                        SiteArea =
                            project.SiteArea,

                        FloorCount =
                            project.FloorCount,

                        BasementFloorCount =
                            project.BasementFloorCount,

                        StartDate = project.StartDate,
                        CloseDate = project.CloseDate,

                        HasFinalBid =
                            finalBidItemCount > 0,

                        FinalBidItemCount =
                            finalBidItemCount,

                        HistoricalTransactionCount =
                            historicalCount,

                        HistoryStatus =
                            project.HistoryStatus,

                        HistoryApprovedAt =
                            project.HistoryApprovedAt,

                        HistoryApprovedBy =
                            project.HistoryApprovedBy
                    };
                })
                .ToList();
        }


        // Read-only diagnostic for currently blocked in-scope material items.
        // Read-only inspection of qualified quantity candidates, not an approval.
        public async Task<ServiceResult> GetEligibleMaterialItemsAsync(int projectId)
        {
            var exists = await _context.ProjectMasters.AsNoTracking()
                .AnyAsync(x => x.ProjectId == projectId && !x.IsDeleted);
            if (!exists) return ServiceResult.NotFound("找不到指定建案");

            var items = await _context.FinalBidItems.AsNoTracking()
                .Include(x => x.Material).Include(x => x.ProjectMaster)
                .Where(x => x.ProjectMasterId == projectId && !x.IsIgnored)
                .ToListAsync();

            var eligible = items
                .Where(x => !TargetQuantityReview.HistoryExcluded(x))
                .Where(x => string.Equals(
                    TwoAScopePolicy.ResolveEffectiveMajorCategory(
                        x.MajorCategoryOverride, x.Category1, x.Category2, x.Category3),
                    "結構體工程", StringComparison.OrdinalIgnoreCase))
                .Where(x => TwoAScopePolicy.IsQuantityHistoryMaterial(x.Material?.MaterialName))
                .Where(x => _finalBidService.CanBecomeHistoricalTransaction(x))
                .Select(x => new
                {
                    x.FinalBidItemId, x.ItemName, x.Spec, x.Qty, x.Unit,
                    x.UnitPrice, x.Amount, x.SheetName, x.RowNumber,
                    x.MappingStatus, MaterialName = x.Material?.MaterialName,
                    Warning = x.ItemName.Contains("組立", StringComparison.OrdinalIgnoreCase) ||
                              x.ItemName.Contains("彎紮", StringComparison.OrdinalIgnoreCase) ||
                              x.ItemName.Contains("壓送", StringComparison.OrdinalIgnoreCase) ||
                              x.ItemName.Contains("澆築", StringComparison.OrdinalIgnoreCase)
                        ? "複合計價或施工項：應人工確認是否為實際材料用量；單價不可直接視為純材料價格"
                        : "仍須核對來源與有無重複計量"
                })
                .OrderBy(x => x.MaterialName).ThenBy(x => x.RowNumber)
                .ToArray();

            return ServiceResult.Ok(new
            {
                ProjectId = projectId,
                Count = eligible.Length,
                Items = eligible,
                Notice = "僅代表符合現有數量及單位資格；未完成材料性質、重複計量及價格組成之人工審核"
            });
        }


        public async Task<ServiceResult> GetBlockedMaterialItemsAsync(int projectId)
        {
            var project = await _context.ProjectMasters.AsNoTracking()
                .FirstOrDefaultAsync(x => x.ProjectId == projectId && !x.IsDeleted);
            if (project == null)
                return ServiceResult.NotFound("找不到指定建案");

            var items = await _context.FinalBidItems.AsNoTracking()
                .Include(x => x.Material)
                .Include(x => x.ProjectMaster)
                .Where(x => x.ProjectMasterId == projectId && !x.IsIgnored)
                .ToListAsync();

            var blocked = items
                .Where(x => !TargetQuantityReview.HistoryExcluded(x))
                .Where(x => string.Equals(
                    TwoAScopePolicy.ResolveEffectiveMajorCategory(
                        x.MajorCategoryOverride, x.Category1, x.Category2, x.Category3),
                    "結構體工程", StringComparison.OrdinalIgnoreCase))
                .Where(x => TwoAScopePolicy.IsQuantityHistoryMaterial(x.Material?.MaterialName))
                .Where(x => !_finalBidService.CanBecomeHistoricalTransaction(x))
                .Select(x => new
                {
                    x.FinalBidItemId,
                    x.ItemName,
                    x.Spec,
                    x.Qty,
                    x.Unit,
                    x.UnitPrice,
                    x.Amount,
                    x.MappingStatus,
                    x.MaterialId,
                    MaterialName = x.Material?.MaterialName,
                    x.Category1,
                    x.Category2,
                    x.Category3,
                    x.MajorCategoryOverride,
                    Reason = !x.MaterialId.HasValue ? "材料尚未對應"
                        : x.MappingStatus != "Auto" && x.MappingStatus != "Manual"
                            ? "材料對應狀態尚未確認"
                        : !x.Qty.HasValue || x.Qty.Value <= 0
                            ? "數量無效"
                        : SafeMaterialDictionary.IsIdentityOnly(x.MatchedKeyword)
                            ? "材料身份已辨識，實際材料用量仍待核定"
                        : "材料單位無法安全換算或其他資格限制"
                })
                .ToArray();

            return ServiceResult.Ok(new { ProjectId = projectId, Count = blocked.Length, Items = blocked });
        }


        public async Task<ServiceResult>
            GetProjectAsync(
                int projectId)
        {
            var project =
                await _context.ProjectMasters
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.ProjectId ==
                        projectId &&
                        !x.IsDeleted
                    );

            if (project == null)
            {
                return ServiceResult.NotFound(
                    "找不到指定建案"
                );
            }

            int finalBidItemCount =
                await _context.FinalBidItems
                    .AsNoTracking()
                    .CountAsync(x =>
                        x.ProjectMasterId ==
                        projectId
                    );

            int historyCount =
                await _context.HistoricalTransactions
                    .AsNoTracking()
                    .CountAsync(x =>
                        x.ProjectMasterId ==
                            projectId &&
                        !x.IsDeleted
                    );

            return ServiceResult.Ok(
                new ProjectManagementDto
                {
                    ProjectId =
                        project.ProjectId,

                    ProjectName =
                        project.ProjectName,

                    ProjectType =
                        project.ProjectType,

                    StructureType =
                        project.StructureType,

                    City =
                        project.City,

                    TotalFloorArea =
                        project.TotalFloorArea,

                    SiteArea =
                        project.SiteArea,

                    FloorCount =
                        project.FloorCount,

                    BasementFloorCount =
                        project.BasementFloorCount,

                    StartDate = project.StartDate,
                        CloseDate = project.CloseDate,

                    HasFinalBid =
                        finalBidItemCount > 0,

                    FinalBidItemCount =
                        finalBidItemCount,

                    HistoricalTransactionCount =
                        historyCount,

                    HistoryStatus =
                        project.HistoryStatus,

                    HistoryApprovedAt =
                        project.HistoryApprovedAt,

                    HistoryApprovedBy =
                        project.HistoryApprovedBy
                }
            );
        }


        public async Task<ServiceResult>
            UpdateProjectAsync(
                int projectId,
                ProjectSaveRequest request,
                string? actionUser)
        {
            var validation =
                ValidateRequest(
                    request,
                    out var projectDate
                );

            if (validation != null)
            {
                return validation;
            }

            if (!HistoricalCloseDatePolicy.TryParseCloseDate(request.CloseDate, out var closeDate))
                return ServiceResult.Validation("結案日期須為有效日期，且不得晚於今天。");

            var project =
                await _context.ProjectMasters
                    .FirstOrDefaultAsync(x =>
                        x.ProjectId ==
                            projectId &&
                        !x.IsDeleted
                    );

            if (project == null)
            {
                return ServiceResult.NotFound(
                    "找不到指定建案"
                );
            }

            if (string.Equals(
                    project.HistoryStatus,
                    "Approved",
                    StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult.Conflict(
                    "此建案已納入 2A 歷史基準。若要修改建案條件，請先重新開啟歷史基準審核。"
                );
            }

            string projectName =
                request.ProjectName.Trim();

            bool duplicate =
                await _context.ProjectMasters
                    .AnyAsync(x =>
                        !x.IsDeleted &&
                        x.ProjectId !=
                            projectId &&
                        x.ProjectName ==
                            projectName
                    );

            if (duplicate)
            {
                return ServiceResult.Conflict(
                    "已存在相同名稱的建案"
                );
            }

            var oldValue = new
            {
                project.ProjectName,
                project.ProjectType,
                project.StructureType,
                project.City,
                project.TotalFloorArea,
                project.SiteArea,
                project.FloorCount,
                project.BasementFloorCount,
                project.StartDate,
                project.CloseDate,
                project.IsDeleted
            };

            project.ProjectName =
                projectName;

            project.ProjectType =
                request.ProjectType.Trim();

            project.StructureType =
                request.StructureType.Trim();

            project.City =
                request.City.Trim();

            project.TotalFloorArea =
                request.TotalFloorArea;

            project.SiteArea =
                request.SiteArea;

            project.FloorCount =
                request.FloorCount;

            project.BasementFloorCount =
                request.BasementFloorCount;

            if (projectDate.HasValue && (project.StartDate?.Year != projectDate.Value.Year || project.StartDate?.Month != projectDate.Value.Month))
                project.StartDate = projectDate;
            if (request.CloseDate != null)
                project.CloseDate = closeDate;

            _auditLogService.AddLog(
                module:
                    "建案管理",

                actionType:
                    "UpdateProject",

                entityType:
                    "ProjectMaster",

                entityId:
                    project.ProjectId,

                description:
                    $"修改建案「{project.ProjectName}」",

                actionUser:
                    actionUser ?? "System",

                projectId:
                    project.ProjectId,

                oldValue:
                    oldValue,

                newValue:
                    new
                    {
                        project.ProjectName,
                        project.ProjectType,
                        project.StructureType,
                        project.City,
                        project.TotalFloorArea,
                        project.SiteArea,
                        project.FloorCount,
                        project.BasementFloorCount,
                        project.StartDate,
                        project.CloseDate,
                        project.IsDeleted
                    }
            );

            await _context.SaveChangesAsync();

            return ServiceResult.Ok(new
            {
                message =
                    "建案資料已更新"
            });
        }


        public async Task<ServiceResult> GetHistoryOperationReceiptAsync(
            int projectId, Guid operationId)
        {
            var receipt = await _context.HistoryOperationReceipts
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.OperationId == operationId &&
                                          x.ProjectId == projectId);
            if (receipt == null)
                return ServiceResult.NotFound("尚無該次操作的成功收據");

            return ServiceResult.Ok(new
            {
                receipt.OperationId,
                receipt.ProjectId,
                receipt.ActionType,
                receipt.CreatedAt,
                result = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(
                    receipt.ResultJson)
            });
        }


        public async Task<ServiceResult>
            PublishHistoryAsync(
                int projectId,
                string? actionUser,
                Guid? operationId = null)
        {
            // Uncommitted early-return branches dispose the transaction and roll back.
            // Async disposal avoids synchronous network I/O on the request thread.
            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {
                // Serialize all history-state transitions per project, including across API instances.
                // Advisory XACT lock automatically releases on commit/rollback/disconnect.
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $@"SELECT pg_advisory_xact_lock(2202, {projectId})");
                if (operationId.HasValue)
                {
                    var receipt = await _context.HistoryOperationReceipts
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x => x.OperationId == operationId.Value);
                    if (receipt != null)
                    {
                        if (receipt.ProjectId != projectId || receipt.ActionType != "PublishHistory")
                            return ServiceResult.Conflict("此操作識別碼已被其他操作使用");
                        return ServiceResult.Ok(
                            System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(
                                receipt.ResultJson));
                    }
                }

                var project =
                    await _context.ProjectMasters
                        .FirstOrDefaultAsync(x =>
                            x.ProjectId ==
                                projectId &&
                            !x.IsDeleted
                        );

                if (project == null)
                {
                    return ServiceResult.NotFound(
                        "找不到指定建案"
                    );
                }

                if (string.Equals(
                        project.HistoryStatus,
                        "Approved",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return ServiceResult.Conflict(
                        "此建案已經納入 2A 歷史基準"
                    );
                }

                var items =
                    await _context.FinalBidItems
                        .Include(x =>
                            x.Material)
                        .Include(x =>
                            x.ProjectMaster)
                        .Where(x =>
                            x.ProjectMasterId ==
                                projectId)
                        .ToListAsync();

                if (!items.Any())
                {
                    return ServiceResult.Validation(
                        "此建案沒有可審核的最終標單工項"
                    );
                }

                var reviewItems =
                    items
                        .Where(x =>
                            !x.IsIgnored)
                        .ToList();

                int unclassifiedItemCount =
                    reviewItems.Count(x =>
                        TwoAScopePolicy
                            .ResolveEffectiveMajorCategory(
                                x.MajorCategoryOverride,
                                x.Category1,
                                x.Category2,
                                x.Category3
                            ) == null);

                var structuralReviewItems =
                    reviewItems
                        .Where(x =>
                            string.Equals(
                                TwoAScopePolicy
                                    .ResolveEffectiveMajorCategory(
                                        x.MajorCategoryOverride,
                                        x.Category1,
                                        x.Category2,
                                        x.Category3
                                    ),
                                "結構體工程",
                                StringComparison.OrdinalIgnoreCase
                            ))
                        .ToList();

                // Non-material construction/labor items remain in the final bid,
                // but missing their standalone price cannot block material baselines.
                int structuralUnpricedItemCount =
                    structuralReviewItems.Count(x =>
                        !TargetQuantityReview.HistoryExcluded(x) &&
                        TwoAScopePolicy.IsQuantityHistoryMaterial(x.Material?.MaterialName) &&
                        !(
                            x.Amount.HasValue &&
                            x.Amount.Value > 0
                        ) &&
                        !(
                            x.Qty.HasValue &&
                            x.Qty.Value > 0 &&
                            x.UnitPrice.HasValue &&
                            x.UnitPrice.Value > 0
                        ));

                int invalidQuantityBaselineCount =
                    structuralReviewItems.Count(x =>
                        !TargetQuantityReview.HistoryExcluded(x) &&
                        TwoAScopePolicy
                            .IsQuantityHistoryMaterial(
                                x.Material?.MaterialName
                            ) &&
                        !_finalBidService
                            .CanBecomeHistoricalTransaction(
                                x
                            ));

                int pendingBundleCount = structuralReviewItems.Count(x => TargetQuantityReview.HistoryPending(x));
                if (unclassifiedItemCount > 0 ||
                    structuralUnpricedItemCount > 0 ||
                    invalidQuantityBaselineCount > 0 || pendingBundleCount > 0)
                {
                    var blockers =
                        new List<string>();
                    if(pendingBundleCount>0) blockers.Add($"連工帶料實際材料用量待核定 {pendingBundleCount} 筆");

                    if (unclassifiedItemCount > 0)
                    {
                        blockers.Add(
                            $"未辨識工程大項 {unclassifiedItemCount} 筆"
                        );
                    }

                    if (structuralUnpricedItemCount > 0)
                    {
                        blockers.Add(
                            $"結構體無有效價格 {structuralUnpricedItemCount} 筆"
                        );
                    }

                    if (invalidQuantityBaselineCount > 0)
                    {
                        blockers.Add(
                            $"鋼筋／混凝土數量、單位或材料用量待核定 {invalidQuantityBaselineCount} 筆"
                        );
                    }

                    return ServiceResult.Validation(
                        "尚不能發布歷史基準：" +
                        string.Join(
                            "、",
                            blockers
                        ) +
                        "。請先修正資料，或明確忽略不應參與模型的工項。"
                    );
                }


                string approvedBy =
                    string.IsNullOrWhiteSpace(
                        actionUser)
                        ? "System"
                        : actionUser.Trim();

                project.HistoryStatus =
                    "Approved";

                project.HistoryApprovedAt =
                    DateTime.UtcNow;

                project.HistoryApprovedBy =
                    approvedBy;

                int eligibleCandidateCount =
                    items.Count(x =>
                        _finalBidService
                            .CanBecomeHistoricalTransaction(
                                x
                            ));

                int createdOrUpdatedCount = 0;

                foreach (var item in items)
                {
                    string action =
                        _finalBidService
                            .SyncHistoricalTransaction(
                                item
                            );

                    if (action ==
                            "建立歷史交易" ||
                        action ==
                            "更新歷史交易")
                    {
                        createdOrUpdatedCount++;
                    }
                }

                _auditLogService.AddLog(
                    module:
                        "歷史基準",

                    actionType:
                        "PublishHistoryBaseline",

                    entityType:
                        "ProjectMaster",

                    entityId:
                        project.ProjectId,

                    description:
                        $"確認建案「{project.ProjectName}」並納入 2A 歷史基準",

                    actionUser:
                        approvedBy,

                    projectId:
                        project.ProjectId,

                    oldValue:
                        new
                        {
                            historyStatus =
                                "Draft"
                        },

                    newValue:
                        new
                        {
                            project.HistoryStatus,
                            project.HistoryApprovedAt,
                            project.HistoryApprovedBy,
                            eligibleCandidateCount,
                            createdOrUpdatedCount
                        }
                );

                await _context.SaveChangesAsync();
                int activeHistoryCount =
                    await _context
                        .HistoricalTransactions
                        .AsNoTracking()
                        .CountAsync(x =>
                            x.ProjectMasterId ==
                                projectId &&
                            !x.IsDeleted
                        );

                

                var resultPayload =
                    new
                    {
                        message =
                            "已確認並納入 2A 歷史基準",

                        projectId =
                            project.ProjectId,

                        historyStatus =
                            project.HistoryStatus,

                        historyApprovedAt =
                            project.HistoryApprovedAt,

                        historyApprovedBy =
                            project.HistoryApprovedBy,

                        eligibleCandidateCount,

                        activeHistoryCount
                    };
                if (operationId.HasValue)
                {
                    _context.HistoryOperationReceipts.Add(new 崴正.Models.HistoryOperationReceipt
                    {
                        OperationId = operationId.Value,
                        ProjectId = projectId,
                        ActionType = "PublishHistory",
                        ResultJson = System.Text.Json.JsonSerializer.Serialize(resultPayload),
                        CreatedAt = DateTime.UtcNow
                    });
                    await _context.SaveChangesAsync();
                }
                // Test-only failpoint: terminates the actual Npgsql connection after
                // SaveChanges but BEFORE Commit. Never enabled on Supabase.
#if FAULT_INJECTION_TEST
                if (Environment.GetEnvironmentVariable("FAULT_TEST_DROP_BEFORE_COMMIT") == "1")
                {
                    var connection = _context.Database.GetDbConnection();
                    var settings = new Npgsql.NpgsqlConnectionStringBuilder(connection.ConnectionString);
                    var isolated = operationId.HasValue &&
                        string.Equals(settings.Host, "db", StringComparison.OrdinalIgnoreCase) &&
                        settings.Port == 5432 &&
                        string.Equals(settings.Database, "bidding_fault", StringComparison.Ordinal) &&
                        string.Equals(settings.Username, "fault_user", StringComparison.Ordinal) &&
                        projectId == 1 &&
                        project.ProjectName.StartsWith("[FAULT_FIXTURE_ONLY]", StringComparison.Ordinal);
                    if (!isolated)
                        throw new InvalidOperationException("FAULT_TEST_DROP_BEFORE_COMMIT refused: isolated fixture guard failed. No commit permitted.");
                    Console.Error.WriteLine("[FAULT_TEST_DROP_BEFORE_COMMIT] Triggering isolated precommit failure.");
                    await _context.Database.CloseConnectionAsync();
                    throw new InvalidOperationException("FAULT_TEST_DROP_BEFORE_COMMIT: isolated transaction interrupted.");
                }
#endif
                await transaction.CommitAsync();
                return ServiceResult.Ok(resultPayload);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[PublishHistory] Original failure: " + ex);
                try
                {
                    await transaction.RollbackAsync();
                }
                catch (Exception rollbackEx)
                {
                    Console.Error.WriteLine("[PublishHistory] Rollback failed: " + rollbackEx);
                }
                throw;
            }
        }


        public async Task<ServiceResult>
            ReopenHistoryReviewAsync(
                int projectId,
                string? actionUser,
                Guid? operationId = null)
        {
            // Uncommitted early-return branches dispose the transaction and roll back.
            // Async disposal avoids synchronous network I/O on the request thread.
            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {
                // Serialize all history-state transitions per project, including across API instances.
                // Advisory XACT lock automatically releases on commit/rollback/disconnect.
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $@"SELECT pg_advisory_xact_lock(2202, {projectId})");
                if (operationId.HasValue)
                {
                    var receipt = await _context.HistoryOperationReceipts
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x => x.OperationId == operationId.Value);
                    if (receipt != null)
                    {
                        if (receipt.ProjectId != projectId || receipt.ActionType != "ReopenHistoryReview")
                            return ServiceResult.Conflict("此操作識別碼已被其他操作使用");
                        return ServiceResult.Ok(
                            System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(
                                receipt.ResultJson));
                    }
                }

                var project =
                    await _context.ProjectMasters
                        .FirstOrDefaultAsync(x =>
                            x.ProjectId ==
                                projectId &&
                            !x.IsDeleted
                        );

                if (project == null)
                {
                    return ServiceResult.NotFound(
                        "找不到指定建案"
                    );
                }

                if (!string.Equals(
                        project.HistoryStatus,
                        "Approved",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return ServiceResult.Conflict(
                        "此建案目前不是已發布的歷史基準"
                    );
                }

                var histories =
                    await _context
                        .HistoricalTransactions
                        .Where(x =>
                            x.ProjectMasterId ==
                                projectId &&
                            !x.IsDeleted
                        )
                        .ToListAsync();

                foreach (var history in histories)
                {
                    history.IsDeleted =
                        true;
                }

                var oldValue = new
                {
                    project.HistoryStatus,
                    project.HistoryApprovedAt,
                    project.HistoryApprovedBy,
                    activeHistoricalTransactionCount =
                        histories.Count
                };

                project.HistoryStatus =
                    "Draft";

                project.HistoryApprovedAt =
                    null;

                project.HistoryApprovedBy =
                    null;

                _auditLogService.AddLog(
                    module:
                        "歷史基準",

                    actionType:
                        "ReopenHistoryReview",

                    entityType:
                        "ProjectMaster",

                    entityId:
                        project.ProjectId,

                    description:
                        $"重新開啟建案「{project.ProjectName}」的歷史基準審核",

                    actionUser:
                        actionUser ?? "System",

                    projectId:
                        project.ProjectId,

                    oldValue:
                        oldValue,

                    newValue:
                        new
                        {
                            project.HistoryStatus,
                            disabledHistoricalTransactionCount =
                                histories.Count
                        }
                );

                await _context.SaveChangesAsync();
                

                var resultPayload =
                    new
                    {
                        message =
                            "已重新開啟審核；此建案暫時不參與 2A 模型",

                        projectId =
                            project.ProjectId,

                        historyStatus =
                            project.HistoryStatus,

                        disabledHistoricalTransactionCount =
                            histories.Count
                    }
                ;
                if (operationId.HasValue)
                {
                    _context.HistoryOperationReceipts.Add(new 崴正.Models.HistoryOperationReceipt
                    {
                        OperationId = operationId.Value,
                        ProjectId = projectId,
                        ActionType = "ReopenHistoryReview",
                        ResultJson = System.Text.Json.JsonSerializer.Serialize(resultPayload),
                        CreatedAt = DateTime.UtcNow
                    });
                    await _context.SaveChangesAsync();
                }
                // Test-only failpoint: terminates the actual Npgsql connection after
                // SaveChanges but BEFORE Commit. Never enabled on Supabase.
#if FAULT_INJECTION_TEST
                if (Environment.GetEnvironmentVariable("FAULT_TEST_DROP_BEFORE_COMMIT") == "1")
                {
                    var connection = _context.Database.GetDbConnection();
                    var settings = new Npgsql.NpgsqlConnectionStringBuilder(connection.ConnectionString);
                    var isolated = operationId.HasValue &&
                        string.Equals(settings.Host, "db", StringComparison.OrdinalIgnoreCase) &&
                        settings.Port == 5432 &&
                        string.Equals(settings.Database, "bidding_fault", StringComparison.Ordinal) &&
                        string.Equals(settings.Username, "fault_user", StringComparison.Ordinal) &&
                        projectId == 1 &&
                        project.ProjectName.StartsWith("[FAULT_FIXTURE_ONLY]", StringComparison.Ordinal);
                    if (!isolated)
                        throw new InvalidOperationException("FAULT_TEST_DROP_BEFORE_COMMIT refused: isolated fixture guard failed. No commit permitted.");
                    Console.Error.WriteLine("[FAULT_TEST_DROP_BEFORE_COMMIT] Triggering isolated precommit failure.");
                    await _context.Database.CloseConnectionAsync();
                    throw new InvalidOperationException("FAULT_TEST_DROP_BEFORE_COMMIT: isolated transaction interrupted.");
                }
#endif
                await transaction.CommitAsync();
                return ServiceResult.Ok(resultPayload);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[DatabaseTransaction] Operation failed: " + ex);
                try { await transaction.RollbackAsync(); }
                catch (Exception rollbackEx)
                {
                    Console.Error.WriteLine("[DatabaseTransaction] Rollback also failed: " + rollbackEx);
                }
                throw;
            }
        }


        public async Task<ServiceResult>
            DeleteProjectAsync(
                int projectId,
                string? actionUser)
        {
            using var transaction =
                await _context.Database
                    .BeginTransactionAsync();

            try
            {
                var project =
                    await _context.ProjectMasters
                        .FirstOrDefaultAsync(x =>
                            x.ProjectId ==
                                projectId &&
                            !x.IsDeleted
                        );

                if (project == null)
                {
                    return ServiceResult.NotFound(
                        "找不到指定建案"
                    );
                }

                project.IsDeleted =
                    true;

                var histories =
                    await _context
                        .HistoricalTransactions
                        .Where(x =>
                            x.ProjectMasterId ==
                                projectId &&
                            !x.IsDeleted)
                        .ToListAsync();

                foreach (var history in histories)
                {
                    history.IsDeleted =
                        true;
                }

                _auditLogService.AddLog(
                    module:
                        "建案管理",

                    actionType:
                        "DeleteProject",

                    entityType:
                        "ProjectMaster",

                    entityId:
                        project.ProjectId,

                    description:
                        $"刪除建案「{project.ProjectName}」",

                    actionUser:
                        actionUser ?? "System",

                    projectId:
                        project.ProjectId,

                    oldValue:
                        new
                        {
                            isDeleted =
                                false,

                            activeHistoricalTransactionCount =
                                histories.Count
                        },

                    newValue:
                        new
                        {
                            isDeleted =
                                true,

                            deletedHistoricalTransactionCount =
                                histories.Count
                        }
                );

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    message =
                        $"已刪除建案「{project.ProjectName}」"
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[DatabaseTransaction] Operation failed: " + ex);
                try { await transaction.RollbackAsync(); }
                catch (Exception rollbackEx)
                {
                    Console.Error.WriteLine("[DatabaseTransaction] Rollback also failed: " + rollbackEx);
                }
                throw;
            }
        }

        public async Task<ServiceResult>
            GetFinalBidItemsAsync(
                int projectId,
                string? search,
                int page,
                int pageSize)
        {
            if (page < 1)
            {
                page = 1;
            }

            if (pageSize < 1)
            {
                pageSize = 50;
            }

            if (pageSize > 200)
            {
                pageSize = 200;
            }

            bool projectExists =
                await _context.ProjectMasters
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.ProjectId == projectId &&
                        !x.IsDeleted
                    );

            if (!projectExists)
            {
                return ServiceResult.NotFound(
                    "找不到指定建案"
                );
            }

            var query =
                _context.FinalBidItems
                    .AsNoTracking()
                    .Where(x =>
                        x.ProjectMasterId ==
                        projectId
                    );

            if (!string.IsNullOrWhiteSpace(
                    search))
            {
                string pattern =
                    $"%{search.Trim()}%";

                query = query.Where(x =>
                    EF.Functions.ILike(
                        x.ItemName,
                        pattern
                    )
                    ||
                    (
                        x.Spec != null &&
                        EF.Functions.ILike(
                            x.Spec,
                            pattern
                        )
                    )
                );
            }

            int totalCount =
                await query.CountAsync();

            var items =
                await query
                    .OrderBy(x =>
                        x.RowNumber)
                    .ThenBy(x =>
                        x.FinalBidItemId)
                    .Skip(
                        (page - 1) *
                        pageSize
                    )
                    .Take(pageSize)
                    .Select(x => new
                    {
                        finalBidItemId =
                            x.FinalBidItemId,

                        itemName =
                            x.ItemName,

                        unit =
                            x.Unit,

                        qty =
                            x.Qty,

                        unitPrice =
                            x.UnitPrice,

                        amount =
                            x.Amount,

                        mappingStatus =
                            x.MappingStatus,

                        isIgnored =
                            x.IsIgnored,

                        materialId =
                            x.MaterialId,

                        materialName =
                            x.Material != null
                                ? x.Material.MaterialName
                                : null,

                        materialUnit =
                            x.Material != null
                                ? x.Material.UnitMaster.UnitName
                                : null,

                        sheetName =
                            x.SheetName,

                        rowNumber =
                            x.RowNumber
                    })
                    .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalCount,
                page,
                pageSize,
                items
            });
        }

        public async Task<ServiceResult>
            GetHistoricalDataAsync(
                int projectId)
        {
            bool projectExists =
                await _context.ProjectMasters
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.ProjectId == projectId &&
                        !x.IsDeleted
                    );

            if (!projectExists)
            {
                return ServiceResult.NotFound(
                    "找不到指定建案"
                );
            }

            var history =
                await (
                    from h in
                        _context.HistoricalTransactions
                            .AsNoTracking()

                    join m in
                        _context.MaterialMasters
                            .AsNoTracking()

                    on h.MaterialId
                    equals m.MaterialId

                    where
                        h.ProjectMasterId ==
                            projectId
                        &&
                        !h.IsDeleted

                    group h by new
                    {
                        m.MaterialId,
                        m.MaterialName,
                        Category =
                            m.MaterialCategory.CategoryName,
                        UnitName = m.UnitMaster.UnitName
                    }
                    into g

                    select new
                    {
                        materialId =
                            g.Key.MaterialId,

                        materialName =
                            g.Key.MaterialName,

                        category =
                            g.Key.Category,

                        unitName =
                            g.Key.UnitName,

                        transactionCount =
                            g.Count(),

                        totalQuantity =
                            g.Sum(x =>
                                x.ActualQuantity)
                    }
                )
                .OrderBy(x =>
                    x.category)
                .ThenBy(x =>
                    x.materialName)
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalCount =
                    history.Count,

                items =
                    history
            });
        }


        public async Task<ServiceResult>
            GetTwoASummaryAsync(
                int projectId)
        {
            var project =
                await _context.ProjectMasters
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.ProjectId == projectId &&
                        !x.IsDeleted
                    );

            if (project == null)
            {
                return ServiceResult.NotFound(
                    "找不到指定建案"
                );
            }

            var sourceItems =
                await _context.FinalBidItems
                    .AsNoTracking()
                    .Where(x =>
                        x.ProjectMasterId ==
                            projectId &&
                        !x.IsIgnored
                    )
                    .Select(x => new
                    {
                        x.Category1,
                        x.Category2,
                        x.Category3,
                        x.MajorCategoryOverride,
                        x.Qty,
                        x.UnitPrice,
                        x.Amount,
                        x.MaterialId,
                        MaterialName =
                            x.Material != null
                                ? x.Material.MaterialName
                                : null
                    })
                    .ToListAsync();

            var reviewEntities =
                await _context.FinalBidItems
                    .Include(x =>
                        x.Material)
                    .Include(x =>
                        x.ProjectMaster)
                    .Where(x =>
                        x.ProjectMasterId ==
                            projectId &&
                        !x.IsIgnored
                    )
                    .ToListAsync();

            var structuralItems =
                sourceItems
                    .Where(x =>
                        string.Equals(
                            TwoAScopePolicy
                                .ResolveEffectiveMajorCategory(
                                    x.MajorCategoryOverride,
                                    x.Category1,
                                    x.Category2,
                                    x.Category3
                                ),
                            "結構體工程",
                            StringComparison
                                .OrdinalIgnoreCase
                        ))
                    .ToList();

            int unclassifiedItemCount =
                sourceItems.Count(x =>
                    TwoAScopePolicy
                        .ResolveEffectiveMajorCategory(
                            x.MajorCategoryOverride,
                            x.Category1,
                            x.Category2,
                            x.Category3
                        ) == null);

            int manualMajorCategoryCount =
                sourceItems.Count(x =>
                    !string.IsNullOrWhiteSpace(
                        x.MajorCategoryOverride));

            int structuralUnmappedItemCount =
                structuralItems.Count(x =>
                    !x.MaterialId.HasValue);

            // Use the same reviewed, in-scope material set as Publish.
            // An explicit freight charge is never a rebar quantity baseline,
            // even if a previous material match still points at rebar.
            var quantityMaterialItems = reviewEntities
                .Where(x =>
                    !TargetQuantityReview.HistoryExcluded(x) &&
                    string.Equals(
                        TwoAScopePolicy.ResolveEffectiveMajorCategory(
                            x.MajorCategoryOverride, x.Category1, x.Category2, x.Category3),
                        "結構體工程", StringComparison.OrdinalIgnoreCase) &&
                    TwoAScopePolicy.IsQuantityHistoryMaterial(x.Material?.MaterialName))
                .ToList();

            int rebarSourceItemCount =
                quantityMaterialItems.Count(x =>
                    string.Equals(x.Material?.MaterialName, "鋼筋",
                        StringComparison.OrdinalIgnoreCase));

            int concreteSourceItemCount =
                quantityMaterialItems.Count(x =>
                    string.Equals(x.Material?.MaterialName, "混凝土",
                        StringComparison.OrdinalIgnoreCase));

            int rebarCandidateItemCount =
                quantityMaterialItems.Count(x =>
                    string.Equals(x.Material?.MaterialName, "鋼筋",
                        StringComparison.OrdinalIgnoreCase) &&
                    _finalBidService.CanBecomeHistoricalTransaction(x));

            int concreteCandidateItemCount =
                quantityMaterialItems.Count(x =>
                    string.Equals(x.Material?.MaterialName, "混凝土",
                        StringComparison.OrdinalIgnoreCase) &&
                    _finalBidService.CanBecomeHistoricalTransaction(x));


            decimal structuralAmount =
                0m;

            int structuralPricedItemCount =
                0;

            foreach (var item in structuralItems)
            {
                decimal? amount = BidLineAmountPolicy.Resolve(item.Amount, item.Qty, item.UnitPrice);

                if (!amount.HasValue)
                {
                    continue;
                }

                structuralAmount +=
                    amount.Value;

                structuralPricedItemCount++;
            }

            var publishBlockingIssues =
                new List<string>();
            int pendingBundleCount=reviewEntities.Count(x=>TwoAScopePolicy.IsQuantityEstimableMajorCategory(TwoAScopePolicy.ResolveEffectiveMajorCategory(x.MajorCategoryOverride,x.Category1,x.Category2,x.Category3))&&TargetQuantityReview.HistoryPending(x));
            if(pendingBundleCount>0) publishBlockingIssues.Add($"連工帶料實際材料用量待核定 {pendingBundleCount} 筆");

            if (unclassifiedItemCount > 0)
            {
                publishBlockingIssues.Add(
                    $"未辨識工程大項 {unclassifiedItemCount} 筆"
                );
            }

            int structuralUnpricedItemCount =
                structuralItems.Count -
                structuralPricedItemCount;

            // Keep the all-in structural-price completeness metric informational.
            // Publish validates price only for in-scope rebar/concrete material rows.
            int materialUnpricedItemCount =
                reviewEntities.Count(x =>
                    !x.IsIgnored &&
                    !TargetQuantityReview.HistoryExcluded(x) &&
                    string.Equals(
                        TwoAScopePolicy.ResolveEffectiveMajorCategory(
                            x.MajorCategoryOverride, x.Category1, x.Category2, x.Category3),
                        "結構體工程", StringComparison.OrdinalIgnoreCase) &&
                    TwoAScopePolicy.IsQuantityHistoryMaterial(x.Material?.MaterialName) &&
                    !(x.Amount.HasValue && x.Amount.Value > 0) &&
                    !(x.Qty.HasValue && x.Qty.Value > 0 &&
                      x.UnitPrice.HasValue && x.UnitPrice.Value > 0));

            if (materialUnpricedItemCount > 0)
            {
                publishBlockingIssues.Add(
                    $"目標建材無有效價格 {materialUnpricedItemCount} 筆"
                );
            }

            int quantityBlockedItemCount =
                Math.Max(
                    0,
                    rebarSourceItemCount -
                    rebarCandidateItemCount
                ) +
                Math.Max(
                    0,
                    concreteSourceItemCount -
                    concreteCandidateItemCount
                );

            if (quantityBlockedItemCount > 0)
            {
                publishBlockingIssues.Add(
                    $"鋼筋／混凝土數量或單位不符合 {quantityBlockedItemCount} 筆"
                );
            }


            var history =
                await (
                    from h in
                        _context.HistoricalTransactions
                            .AsNoTracking()

                    join m in
                        _context.MaterialMasters
                            .AsNoTracking()

                    on h.MaterialId
                    equals m.MaterialId

                    where
                        h.ProjectMasterId ==
                            projectId &&
                        !h.IsDeleted &&
                        !h.IsOutlier &&
                        (
                            m.MaterialName ==
                                "鋼筋" ||
                            m.MaterialName ==
                                "混凝土"
                        )

                    group h by m.MaterialName
                    into g

                    select new
                    {
                        MaterialName =
                            g.Key,

                        TransactionCount =
                            g.Count(),

                        Quantity =
                            g.Sum(x =>
                                x.ActualQuantity)
                    }
                )
                .ToListAsync();

            var rebar =
                history.FirstOrDefault(x =>
                    x.MaterialName == "鋼筋");

            var concrete =
                history.FirstOrDefault(x =>
                    x.MaterialName == "混凝土");

            decimal? structuralPricePerPing =
                null;

            if (
                structuralAmount > 0 &&
                project.TotalFloorArea.HasValue &&
                project.TotalFloorArea.Value > 0
            )
            {
                decimal floorAreaPing =
                    project.TotalFloorArea.Value /
                    3.305785m;

                if (floorAreaPing > 0)
                {
                    structuralPricePerPing =
                        Math.Round(
                            structuralAmount /
                            floorAreaPing,
                            2
                        );
                }
            }

            int otherStructuralItemCount =
                structuralItems.Count(x =>
                    !string.Equals(
                        x.MaterialName,
                        "鋼筋",
                        StringComparison
                            .OrdinalIgnoreCase
                    ) &&
                    !string.Equals(
                        x.MaterialName,
                        "混凝土",
                        StringComparison
                            .OrdinalIgnoreCase
                    ));

            return ServiceResult.Ok(
                new ProjectTwoASummaryDto
                {
                    ProjectId =
                        project.ProjectId,

                    HistoryStatus =
                        project.HistoryStatus,

                    HistoryApprovedAt =
                        project.HistoryApprovedAt,

                    HistoryApprovedBy =
                        project.HistoryApprovedBy,

                    StructuralItemCount =
                        structuralItems.Count,

                    StructuralPricedItemCount =
                        structuralPricedItemCount,

                    StructuralUnpricedItemCount =
                        structuralUnpricedItemCount,

                    UnclassifiedItemCount =
                        unclassifiedItemCount,

                    ManualMajorCategoryCount =
                        manualMajorCategoryCount,

                    StructuralUnmappedItemCount =
                        structuralUnmappedItemCount,

                    RebarSourceItemCount =
                        rebarSourceItemCount,

                    RebarCandidateItemCount =
                        rebarCandidateItemCount,

                    RebarExcludedItemCount =
                        Math.Max(
                            0,
                            rebarSourceItemCount -
                            rebarCandidateItemCount
                        ),

                    ConcreteSourceItemCount =
                        concreteSourceItemCount,

                    ConcreteCandidateItemCount =
                        concreteCandidateItemCount,

                    ConcreteExcludedItemCount =
                        Math.Max(
                            0,
                            concreteSourceItemCount -
                            concreteCandidateItemCount
                        ),

                    PublishReady =
                        publishBlockingIssues.Count == 0,

                    PublishBlockingIssues =
                        publishBlockingIssues,

                    StructuralAmount =
                        Math.Round(
                            structuralAmount,
                            2
                        ),

                    StructuralPricePerPing =
                        structuralPricePerPing,

                    RebarQuantity =
                        rebar == null
                            ? null
                            : Math.Round(
                                rebar.Quantity,
                                4
                            ),

                    RebarTransactionCount =
                        rebar?.TransactionCount
                        ?? 0,

                    ContributesRebarHistory =
                        rebar != null &&
                        rebar.Quantity > 0,

                    ConcreteQuantity =
                        concrete == null
                            ? null
                            : Math.Round(
                                concrete.Quantity,
                                4
                            ),

                    ConcreteTransactionCount =
                        concrete
                            ?.TransactionCount
                        ?? 0,

                    ContributesConcreteHistory =
                        concrete != null &&
                        concrete.Quantity > 0,

                    OtherStructuralItemCount =
                        otherStructuralItemCount,

                    Message =
                        structuralItems.Count == 0
                            ? "此最終標單尚未辨識到結構體工程工項。"
                            : string.Equals(
                                project.HistoryStatus,
                                "Approved",
                                StringComparison.OrdinalIgnoreCase)
                                ? "此建案已人工確認並納入 2A 歷史基準。"
                                : "此建案目前仍在審核階段；下列資料僅為候選基準，尚未參與 2A 模型。"
                }
            );
        }


        private static ServiceResult?
            ValidateRequest(
                ProjectSaveRequest request,
                out DateTime? projectDate)
        {
            projectDate =
                default;

            if (string.IsNullOrWhiteSpace(
                    request.ProjectName))
            {
                return ServiceResult.Validation(
                    "請輸入建案名稱"
                );
            }

            if (
                request.ProjectType != "住宅" &&
                request.ProjectType != "廠房"
            )
            {
                return ServiceResult.Validation(
                    "建案類型只允許住宅或廠房"
                );
            }

            if (
                request.StructureType != "RC" &&
                request.StructureType != "SC" &&
                request.StructureType != "SRC"
            )
            {
                return ServiceResult.Validation(
                    "結構類型只允許 RC、SC 或 SRC"
                );
            }

            if (string.IsNullOrWhiteSpace(
                    request.City))
            {
                return ServiceResult.Validation(
                    "請選擇縣市"
                );
            }

            if (!request.TotalFloorArea.HasValue ||
                request.TotalFloorArea.Value <= 0)
            {
                return ServiceResult.Validation(
                    "總樓地板面積必須大於 0"
                );
            }

            if (!request.SiteArea.HasValue ||
                request.SiteArea.Value <= 0)
            {
                return ServiceResult.Validation(
                    "基地面積必須大於 0"
                );
            }

            if (!request.FloorCount.HasValue ||
                request.FloorCount.Value <= 0)
            {
                return ServiceResult.Validation(
                    "地上樓層數必須大於 0"
                );
            }

            if (!request.BasementFloorCount.HasValue ||
                request.BasementFloorCount.Value < 0)
            {
                return ServiceResult.Validation(
                    "地下樓層數不可小於 0"
                );
            }

            if (string.IsNullOrWhiteSpace(request.ProjectMonth)) return null;
            if (!DateTime.TryParseExact(
                    request.ProjectMonth,
                    "yyyy-MM",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsedMonth))
            {
                return ServiceResult.Validation(
                    "建案年月格式錯誤"
                );
            }

            projectDate =
                new DateTime(
                    parsedMonth.Year,
                    parsedMonth.Month,
                    1
                );

            return null;
        }


    }
}