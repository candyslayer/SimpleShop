using Aether.Framework.Permissions;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Member.Permissions;
using Aether.Modules.Member.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Member.Endpoints;

public static class MemberStage2Endpoints
{
    public static IEndpointRouteBuilder MapMemberStage2Endpoints(this IEndpointRouteBuilder app)
    {
        // 1. Finance
        var topUp = app.MapGroup("/api/admin/user/topUpLog").WithTags("AdminFinanceRecharge").RequireAuthorization();
        topUp.MapGet("/list", async (IMemberStage2Service s, CancellationToken ct, string? keywords = null, bool? paid = null, int page = 1, int size = 20) =>
            Ok(await s.GetRechargeLogListAsync(keywords, paid, page, size, ct)))
            .RequirePermission(MemberAdminPermissions.FinanceQuery);
        topUp.MapGet("/delete", async (Guid id, IMemberStage2Service s, CancellationToken ct) => { await s.DeleteRechargeLogAsync(id, ct); return Done(); })
            .RequirePermission(MemberAdminPermissions.FinanceManage);
        topUp.MapPost("/balance", async (IMemberStage2Service s, CancellationToken ct) => Ok(await s.GetRechargeBalanceStatsAsync(ct)))
            .RequirePermission(MemberAdminPermissions.FinanceQuery);

        var apply = app.MapGroup("/api/admin/finance/apply").WithTags("AdminFinanceExtract").RequireAuthorization();
        apply.MapGet("/list", async (IMemberStage2Service s, CancellationToken ct, int? status = null, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetExtractApplyListAsync(status, keywords, page, size, ct)))
            .RequirePermission(MemberAdminPermissions.FinanceQuery);
        apply.MapPost("/update", async (AdminExtractUpdateRequest req, IMemberStage2Service s, CancellationToken ct) => { await s.UpdateExtractApplyAsync(req, ct); return Done(); })
            .RequirePermission(MemberAdminPermissions.FinanceManage);
        apply.MapPost("/balance", async (IMemberStage2Service s, CancellationToken ct) => Ok(await s.GetExtractBalanceStatsAsync(ct)))
            .RequirePermission(MemberAdminPermissions.FinanceQuery);

        var monitor = app.MapGroup("/api/admin/finance/founds/monitor").WithTags("AdminFinanceMonitor").RequireAuthorization();
        monitor.MapGet("/list", async (IMemberStage2Service s, CancellationToken ct, string? keywords = null, int? pm = null, int page = 1, int size = 20) =>
            Ok(await s.GetFundsMonitorListAsync(keywords, pm, page, size, ct)))
            .RequirePermission(MemberAdminPermissions.FinanceQuery);
        monitor.MapGet("/list/user", async (Guid uid, IMemberStage2Service s, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await s.GetFundsMonitorBrokerageAsync(uid, page, size, ct)))
            .RequirePermission(MemberAdminPermissions.FinanceQuery);

        // 2. Retail / Spread
        var retail = app.MapGroup("/api/admin/store/retail").WithTags("AdminRetail").RequireAuthorization();
        retail.MapGet("/list", async (IMemberStage2Service s, CancellationToken ct, string? keywords = null, string? dateLimit = null, int page = 1, int size = 20) =>
            Ok(await s.GetRetailUserListAsync(keywords, dateLimit, page, size, ct)))
            .RequirePermission(MemberAdminPermissions.RetailManage);
        retail.MapGet("/statistics", async (IMemberStage2Service s, CancellationToken ct, string? keywords = null, string? dateLimit = null) =>
            Ok(await s.GetRetailStatisticsAsync(keywords, dateLimit, ct)))
            .RequirePermission(MemberAdminPermissions.RetailManage);
        retail.MapGet("/spread/manage/get", (IMemberStage2Service s) => Ok(s.GetRetailConfig()))
            .RequirePermission(MemberAdminPermissions.RetailManage);
        retail.MapPost("/spread/manage/set", (AdminRetailConfigDto req, IMemberStage2Service s) => Ok(s.SetRetailConfig(req)))
            .RequirePermission(MemberAdminPermissions.RetailManage);
        retail.MapPost("/spread/userlist", async (AdminRetailUserQueryRequest req, IMemberStage2Service s, CancellationToken ct) =>
            Ok(await s.GetRetailSpreadUsersAsync(req, ct)))
            .RequirePermission(MemberAdminPermissions.RetailManage);
        retail.MapPost("/spread/orderlist", async (AdminRetailUserQueryRequest req, IMemberStage2Service s, CancellationToken ct) =>
            Ok(await s.GetRetailSpreadOrdersAsync(req, ct)))
            .RequirePermission(MemberAdminPermissions.RetailManage);
        retail.MapGet("/spread/save", async (IMemberStage2Service s, CancellationToken ct, Guid? uid = null, Guid? spreadUid = null, Guid? currentUserId = null, Guid? spreadUserId = null) =>
        {
            var targetUid = uid ?? currentUserId ?? throw new Aether.Common.Exceptions.AppException(400, "缺少用户ID");
            var targetSpreadUid = spreadUid ?? spreadUserId ?? throw new Aether.Common.Exceptions.AppException(400, "缺少上级推广人ID");
            await s.SaveSpreadRelationAsync(targetUid, targetSpreadUid, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.RetailManage);
        retail.MapGet("/spread/clean/{id:guid}", async (Guid id, IMemberStage2Service s, CancellationToken ct) =>
        {
            await s.CleanSpreadRelationAsync(id, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.RetailManage);

        // 3. System User Level & Task
        var sysLvl = app.MapGroup("/api/admin/system/user/level").WithTags("AdminSystemUserLevel").RequireAuthorization();
        sysLvl.MapGet("/list", async (IMemberStage2Service s, CancellationToken ct, string? name = null, bool? isShow = null, int page = 1, int size = 20) =>
            Ok(await s.GetSystemLevelListAsync(name, isShow, page, size, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);
        sysLvl.MapGet("/info", async (Guid id, IMemberStage2Service s, CancellationToken ct) => Ok(await s.GetSystemLevelInfoAsync(id, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);
        sysLvl.MapPost("/save", async (AdminSystemUserLevelRequest req, IMemberStage2Service s, CancellationToken ct) => Ok(await s.SaveSystemLevelAsync(req, ct)))
            .RequirePermission(MemberAdminPermissions.UserManage);
        sysLvl.MapPost("/update", async (AdminSystemUserLevelRequest req, IMemberStage2Service s, CancellationToken ct) => Ok(await s.SaveSystemLevelAsync(req, ct)))
            .RequirePermission(MemberAdminPermissions.UserManage);
        sysLvl.MapGet("/delete", async (Guid id, IMemberStage2Service s, CancellationToken ct) => { await s.DeleteSystemLevelAsync(id, ct); return Done(); })
            .RequirePermission(MemberAdminPermissions.UserManage);
        sysLvl.MapGet("/use", async (Guid id, bool isShow, IMemberStage2Service s, CancellationToken ct) => { await s.SetSystemLevelUseAsync(id, isShow, ct); return Done(); })
            .RequirePermission(MemberAdminPermissions.UserManage);

        var sysTask = app.MapGroup("/api/admin/system/user/task").WithTags("AdminSystemUserTask").RequireAuthorization();
        sysTask.MapGet("/list", async (IMemberStage2Service s, CancellationToken ct, int? levelId = null, string? name = null, int page = 1, int size = 20) =>
            Ok(await s.GetTaskListAsync(levelId, name, page, size, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);
        sysTask.MapGet("/info", async (Guid id, IMemberStage2Service s, CancellationToken ct) => Ok(await s.GetTaskInfoAsync(id, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);
        sysTask.MapPost("/save", async (AdminUserTaskRequest req, IMemberStage2Service s, CancellationToken ct) => Ok(await s.SaveTaskAsync(req, ct)))
            .RequirePermission(MemberAdminPermissions.UserManage);
        sysTask.MapPost("/update", async (AdminUserTaskRequest req, IMemberStage2Service s, CancellationToken ct) => Ok(await s.SaveTaskAsync(req, ct)))
            .RequirePermission(MemberAdminPermissions.UserManage);
        sysTask.MapGet("/delete", async (Guid id, IMemberStage2Service s, CancellationToken ct) => { await s.DeleteTaskAsync(id, ct); return Done(); })
            .RequirePermission(MemberAdminPermissions.UserManage);

        return app;
    }
}
