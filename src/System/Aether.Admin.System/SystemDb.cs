using Aether.Data.Context;
using Aether.System.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Aether.System;

public sealed class SystemDb(AppDbContext db)
{
    public AppDbContext Context => db;
    public DatabaseFacade Database => db.Database;
    public DbSet<Tenant> Tenants => db.Set<Tenant>();
    public DbSet<Organization> Organizations => db.Set<Organization>();
    public DbSet<Department> Departments => db.Set<Department>();
    public DbSet<User> Users => db.Set<User>();
    public DbSet<Post> Posts => db.Set<Post>();
    public DbSet<Role> Roles => db.Set<Role>();
    public DbSet<Menu> Menus => db.Set<Menu>();
    public DbSet<UserRole> UserRoles => db.Set<UserRole>();
    public DbSet<UserPost> UserPosts => db.Set<UserPost>();
    public DbSet<UserDepartment> UserDepartments => db.Set<UserDepartment>();
    public DbSet<RoleMenu> RoleMenus => db.Set<RoleMenu>();
    public DbSet<DataScope> DataScopes => db.Set<DataScope>();
    public DbSet<RoleDepartment> RoleDepartments => db.Set<RoleDepartment>();
    public DbSet<AuditLog> AuditLogs => db.Set<AuditLog>();
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
