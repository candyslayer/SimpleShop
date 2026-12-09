using Aether.Framework.Permissions;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Member.Permissions;
using Aether.Modules.Member.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Member.Endpoints;

public static class MemberAdminEndpoints
{
    public static IEndpointRouteBuilder MapMemberAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var user = app.MapGroup("/api/admin/user").WithTags("AdminMember").RequireAuthorization();

        user.MapGet("/list", async (
            IMemberAdminService service, CancellationToken ct,
            string? keywords = null, int? status = null, int? level = null,
            string? groupId = null, string? labelId = null, bool? isPromoter = null,
            int page = 1, int size = 20) =>
            Ok(await service.GetUserListAsync(keywords, status, level, groupId, labelId, isPromoter, page, size, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        user.MapGet("/info", async (Guid id, IMemberAdminService service, CancellationToken ct) =>
            Ok(await service.GetUserInfoAsync(id, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        user.MapPost("/update", async (Guid id, AdminUserUpdateRequest request, IMemberAdminService service, CancellationToken ct) =>
        {
            await service.UpdateUserAsync(id, request, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.UserManage);

        user.MapGet("/delete", async (Guid id, IMemberAdminService service, CancellationToken ct) =>
        {
            await service.DeleteUserAsync(id, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.UserManage);

        user.MapPost("/group", async (Guid id, string groupId, IMemberAdminService service, CancellationToken ct) =>
        {
            await service.SetUserGroupAsync(id, groupId, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.UserManage);

        user.MapPost("/tag", async (Guid id, string tagId, IMemberAdminService service, CancellationToken ct) =>
        {
            await service.SetUserTagAsync(id, tagId, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.UserManage);

        user.MapGet("/operate/founds", async (Guid uid, IMemberAdminService service, CancellationToken ct, int integralType = 1, int integralValue = 0, int moneyType = 1, decimal moneyValue = 0) =>
        {
            await service.OperateUserFundsAsync(uid, integralType, integralValue, moneyType, moneyValue, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.UserManage);

        user.MapGet("/infobycondition", async (Guid userId, IMemberAdminService service, CancellationToken ct, int type = 0, int page = 1, int size = 20) =>
            Ok(await service.GetUserDetailByConditionAsync(userId, type, page, size, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        user.MapGet("/topdetail", async (Guid userId, IMemberAdminService service, CancellationToken ct) =>
            Ok(await service.GetUserTopDetailAsync(userId, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        // Groups
        var grp = app.MapGroup("/api/admin/user/group").WithTags("AdminMemberGroup").RequireAuthorization();

        grp.MapGet("/list", async (IMemberAdminService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetGroupListAsync(page, size, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        grp.MapGet("/info", async (Guid id, IMemberAdminService service, CancellationToken ct) =>
            Ok(await service.GetGroupInfoAsync(id, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        grp.MapPost("/save", async (AdminUserGroupRequest request, IMemberAdminService service, CancellationToken ct) =>
            Ok(await service.SaveGroupAsync(null, request, ct)))
            .RequirePermission(MemberAdminPermissions.UserManage);

        grp.MapPost("/update", async (Guid id, AdminUserGroupRequest request, IMemberAdminService service, CancellationToken ct) =>
            Ok(await service.SaveGroupAsync(id, request, ct)))
            .RequirePermission(MemberAdminPermissions.UserManage);

        grp.MapGet("/delete", async (Guid id, IMemberAdminService service, CancellationToken ct) =>
        {
            await service.DeleteGroupAsync(id, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.UserManage);

        // Tags
        var tag = app.MapGroup("/api/admin/user/tag").WithTags("AdminMemberTag").RequireAuthorization();

        tag.MapGet("/list", async (IMemberAdminService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetTagListAsync(page, size, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        tag.MapGet("/info", async (Guid id, IMemberAdminService service, CancellationToken ct) =>
            Ok(await service.GetTagInfoAsync(id, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        tag.MapPost("/save", async (AdminUserTagRequest request, IMemberAdminService service, CancellationToken ct) =>
            Ok(await service.SaveTagAsync(null, request, ct)))
            .RequirePermission(MemberAdminPermissions.UserManage);

        tag.MapPost("/update", async (Guid id, AdminUserTagRequest request, IMemberAdminService service, CancellationToken ct) =>
            Ok(await service.SaveTagAsync(id, request, ct)))
            .RequirePermission(MemberAdminPermissions.UserManage);

        tag.MapGet("/delete", async (Guid id, IMemberAdminService service, CancellationToken ct) =>
        {
            await service.DeleteTagAsync(id, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.UserManage);

        // Levels
        var lvl = app.MapGroup("/api/admin/user/level").WithTags("AdminMemberLevel").RequireAuthorization();

        lvl.MapGet("/list", async (IMemberAdminService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetLevelListAsync(page, size, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        lvl.MapPost("/level", async (Guid userId, int levelId, IMemberAdminService service, CancellationToken ct) =>
        {
            await service.SetUserLevelAsync(userId, levelId, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.UserManage);

        lvl.MapPost("/clean", async (Guid userId, IMemberAdminService service, CancellationToken ct) =>
        {
            await service.CleanUserLevelAsync(userId, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.UserManage);

        // Bills
        var bill = app.MapGroup("/api/admin/user/bill").WithTags("AdminMemberBill").RequireAuthorization();

        bill.MapPost("/list", async (IMemberAdminService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetBillListAsync(page, size, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        bill.MapGet("/info", async (Guid id, IMemberAdminService service, CancellationToken ct) =>
            Ok(await service.GetBillInfoAsync(id, ct)))
            .RequirePermission(MemberAdminPermissions.UserQuery);

        bill.MapPost("/save", async (Guid uid, string title, string category, string type, int pm, decimal number, decimal balance, IMemberAdminService service, CancellationToken ct, string? linkId = null, string? mark = null, int status = 1) =>
            Ok(await service.SaveBillAsync(null, uid, title, category, type, pm, number, balance, linkId, mark, status, ct)))
            .RequirePermission(MemberAdminPermissions.UserManage);

        bill.MapPost("/update", async (Guid id, Guid uid, string title, string category, string type, int pm, decimal number, decimal balance, IMemberAdminService service, CancellationToken ct, string? linkId = null, string? mark = null, int status = 1) =>
            Ok(await service.SaveBillAsync(id, uid, title, category, type, pm, number, balance, linkId, mark, status, ct)))
            .RequirePermission(MemberAdminPermissions.UserManage);

        bill.MapGet("/delete", async (Guid id, IMemberAdminService service, CancellationToken ct) =>
        {
            await service.DeleteBillAsync(id, ct);
            return Done();
        }).RequirePermission(MemberAdminPermissions.UserManage);

        return app;
    }
}
