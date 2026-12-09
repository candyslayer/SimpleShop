# EF Core 10 + Native AOT 统一架构设计与实施说明

本文档详细记录 Aether.Admin 后端数据访问层从“双实现（普通模式 EF Core + AOT 模式原生 Npgsql）”全面升级为“统一 EF Core 10 + Native AOT”的架构设计、核心机制、关键实现与风险边界。

---

## 一、架构升级背景与目标

### 1.1 历史背景
在升级前，Aether.Admin 采用双数据访问架构：
- **普通 JIT 运行模式**：使用 EF Core 10，基于 `AppDbContext` 和 Fluent API 进行 Code First 迁移与编译模型优化。
- **Native AOT 构建模式**：在 `Infrastructure.csproj` 中通过条件编译与 `<Compile Remove="Persistence/**/*.cs" />` 完全剥离 EF Core 相关包和代码，使用手写 SQL、`NpgsqlConnection`、`NpgsqlCommand` 与 `DbDataReader` 实现 ADO.NET 数据访问。

### 1.2 升级痛点
- 同一套业务（用户、角色、部门、组织、菜单、数据权限、审计日志等）需要分别维护两套完全独立的 Repository 实现。
- 业务修改（如字段增删、租户隔离条件、权限过滤规则）必须在两个地方同步修改，维护成本与出错风险极高。

### 1.3 升级目标
- **统一数据访问层**：普通开发运行与 Native AOT 模式完全使用同一套 EF Core 10 实现，架构路径统一为：
  ```
  API (Minimal APIs) → Application (Services/DTOs) → Infrastructure (EF Core 10 + Repositories) → Npgsql → PostgreSQL
  ```
- **完整保留业务规则**：多租户隔离、5 种数据权限范围（ALL / CUSTOM / DEPT / DEPT_CHILD / SELF）、组织部门树结构、Security Stamp 凭证校验、行级排他锁、乐观并发版本控制、Redis 权限失效机制保持 100% 兼容。
- **平滑 Native AOT 发布**：通过 EF Core 10 Compiled Model (`--nativeaot`) 与静态 LINQ 兼容设计，确保在启用 `PublishAot=true` 时可直接生成原生二进制可执行文件。

---

## 二、统一数据访问层设计

### 2.1 依赖与工程配置统一
在 `src/Infrastructure/Infrastructure.csproj` 中移除了所有条件排除逻辑，确保无论是否开启 `PublishAot`，均统一引入核心依赖：
- `Microsoft.EntityFrameworkCore` (10.0.12)
- `Microsoft.EntityFrameworkCore.Relational` (10.0.12)
- `Npgsql.EntityFrameworkCore.PostgreSQL` (10.0.3)
- `Microsoft.EntityFrameworkCore.Tasks` (10.0.12)
- `Microsoft.EntityFrameworkCore.Design` (10.0.12)

在 `Directory.Build.props` 中统一配置了 C# 12 Interceptors 拦截器命名空间及编译参数：
```xml
<InterceptorsNamespaces>$(InterceptorsNamespaces);Microsoft.EntityFrameworkCore.GeneratedInterceptors</InterceptorsNamespaces>
```

### 2.2 统一 DbContext (`AppDbContext`)
所有 14 个业务实体统一由 `AppDbContext` 管理：
- `Tenants`, `Organizations`, `Departments`, `Posts`, `Users`, `Roles`, `Menus`, `DataScopes`
- 关联表：`UserRoles`, `UserDepartments`, `UserPosts`, `RoleMenus`, `RoleDepartments`
- 审计表：`AuditLogs`

特性与配置要求：
- **无运行时反射扫描**：不使用 `ApplyConfigurationsFromAssembly`，所有实体配置均在 `AppDbContext.OnModelCreating` 中显式实例化注册。
- **纯 Fluent API**：通过 `IEntityTypeConfiguration<TEntity>` 显式配置复合主键、外键约束、字段长度、索引及租户隔离约束。
- **编译模型集成**：在构造函数中通过 `optionsBuilder.UseModel(AppDbContextModel.Instance)` 显式绑定编译模型，跳过运行时元数据初始化反射。
- **禁用动态特性**：无延迟加载 (Lazy Loading)、无动态代理、无运行时反射对象映射。

### 2.3 统一 Repository 设计
原手写 ADO.NET 的 `Sql.cs` 及双实现分支全部删除，统一为依赖 `AppDbContext` 的两个核心仓储：
1. **`IdentityRepository`**：
   - 负责用户凭证校验、用户数据权限获取、用户角色与菜单权限查询。
   - 使用静态 LINQ 方法语法 (`Join`, `GroupJoin`, `SelectMany`, `AsNoTracking`)，实现完全类型安全的权限元数据检索。
2. **`AdminRepository`**：
   - 负责用户、部门、组织、岗位、角色、菜单、数据权限范围及审计日志的全部 CRUD。
   - 查询统一采用 `AsNoTracking()` 减少变更追踪开销。
   - 写入统一采用显式事务 `BeginTransactionAsync()`、`SaveChangesAsync()` 与 `CommitAsync()`。

---

## 三、EF Core 10 Native AOT 关键机制

### 3.1 Compiled Model (编译模型)
在 Native AOT 环境下，EF Core 默认的运行时模型构建（分析实体类型、属性、关系并生成元数据）依赖大量运行时反射和泛型构建，这与 AOT 剪裁机制直接冲突。

EF Core 10 提供了针对 Native AOT 优化的编译模型生成机制：
```powershell
dotnet ef dbcontext optimize --project src/Infrastructure --output-dir Persistence/Compiled --namespace Aether.Infrastructure.Persistence.Compiled --nativeaot
```
该命令为每个实体生成专用的 `EntityType.cs` 与 `UnsafeAccessors.cs`：
- 利用 .NET 8/10 引入的 `[UnsafeAccessor(UnsafeAccessorKind.Field)]` 特性，使编译生成的原生机器码能够直接读写私有字段，完全摒弃反射调用。
- 将整个对象关系模型固化为静态 C# 代码，编译进程序集中。

### 3.2 静态 LINQ 查询规范 (AOT-Friendly)
为了保证 EF Core 查询能够被 AOT 编译器静态分析与预编译，代码遵循以下规范：
1. **统一使用 LINQ 方法语法 (Method Syntax)**：
   - EF Core 预编译查询工具不支持 LINQ Comprehension 语法（如 `from u in ... where ... select`），所有查询重写为 `.Where(...)`、`.Select(...)`、`.Join(...)` 等方法链调用。
2. **显式分支代替动态表达式拼接**：
   - 在用户列表分页检索等场景下，避免在运行时通过 `System.Linq.Expressions.Expression` 动态拼接未知类型的表达式树。
   - 采用明确的参数静态判断分支（例如 `if (!string.IsNullOrWhiteSpace(username)) query = query.Where(u => u.Username.Contains(username));`）。
3. **避免闭包与不可分析的反射调用**：
   - 过滤条件使用具名变量或明确闭包参数，确保表达式树在编译期可完全捕获其元数据签名。

### 3.3 数据库行锁与 PostgreSQL 专用 SQL
在系统核心业务中，为了避免多租户并发写操作产生冲突或死锁，需要对租户行加排他锁 (`FOR UPDATE`)：
- 在 EF Core 统一架构下，行锁通过 `context.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM sys_tenant WHERE id={tenantId} FOR UPDATE")` 在显式事务中执行。
- 部门路径树调整（如修改上级部门时级联更新所有子孙部门的 `tree_path`），通过参数化的 `ExecuteSqlInterpolatedAsync` 完成高性能批量更新。
- 既保留了 PostgreSQL 的行级排他锁与路径更新能力，又完全处于 EF Core 的统一事务和连接管理之下，不再需要脱离 EF Core 另建原生连接池。

---

## 四、业务能力与安全机制无缝保留

| 业务能力 | 升级前实现 | 统一 EF Core 10 实现 | 验证方式 |
|---|---|---|---|
| **多租户隔离** | SQL 显式带 `tenant_id` 条件 | 所有 LINQ 查询均带 `.Where(x => x.TenantId == tenantId)` | 跨租户数据访问测试返回 400/403，数据隔离断言 |
| **RBAC 5 种数据权限** | ADO.NET 手写 SQL union 查询 | EF Core 静态 LINQ 方法语法连接查询 | 覆盖 ALL, CUSTOM, DEPT, DEPT_CHILD, SELF 完整测试 |
| **DEPT_CHILD 递归** | 基于 `tree_path` 前缀匹配 | `d.TreePath.StartsWith(targetDeptPath)` 翻译为 PostgreSQL `LIKE` 查询 | 验证层级部门用户筛选断言 |
| **租户行级排他锁** | `NpgsqlCommand` `SELECT FOR UPDATE` | `Database.ExecuteSqlInterpolatedAsync` 内联事务执行 | 事务回滚与版本冲突测试 |
| **乐观并发控制** | SQL 带 `AND version=@version` | 查询实体后比对 `entity.Version == req.Version`，写入时 `Version++` | 过期版本提交返回 409 Conflict |
| **Redis 权限缓存失效** | 事务提交时递增版本号并写入 Redis | 统一事务提交前递增 `tenant.PermissionVersion`，触发 Redis 键版本失效 | 角色权限变更后旧 Token 访问返回 401/403 |
| **密码安全与防重放** | PBKDF2-SHA256 + Security Stamp | 保持原架构加密服务与安全戳校验 | 修改密码后即刻吊销已有 JWT 访问 |

---

## 五、标准开发与发布流程

### 5.1 数据库迁移与模型更新流程
当修改了 `src/Domain` 实体或 `Configurations.cs` 映射时，按以下三步执行：
```powershell
# 1. 生成 EF Core 迁移脚本
dotnet ef migrations add <MigrationName> --project src/Infrastructure --startup-project src/Api --output-dir Persistence/Migrations

# 2. 重新生成 Native AOT 编译模型
dotnet ef dbcontext optimize --project src/Infrastructure --startup-project src/Api --output-dir Persistence/Compiled --namespace Aether.Infrastructure.Persistence.Compiled --nativeaot

# 3. 生成幂等 SQL 部署脚本
dotnet ef migrations script --project src/Infrastructure --startup-project src/Api --idempotent --output deploy/init.sql
```

### 5.2 本地与 CI 构建
```powershell
# 普通模式构建与静态检查 (0 警告, 0 错误)
dotnet build

# 运行集成测试
./tests/integration.ps1 -BaseUrl http://127.0.0.1:5080

# Native AOT 模式发布 (Linux/Windows)
dotnet publish src/Api -r linux-x64 -c Release -p:PublishAot=true
```

---

## 六、风险评估与已知边界说明

1. **EF Core 10 Native AOT 实验性现状**：
   - 微软官方将 EF Core Native AOT 与查询预编译标注为实验性（Experimental）。
   - 在启用 `PublishAot=true` 时，ILC（IL Compiler）会对 EF Core / Npgsql 内部的某些反射元数据辅助方法（如 `RelationalPropertyExtensions.CreateFieldValueGetter`、`StringNumberConverter`）产生 Trim/AOT 警告。
   - 本项目通过 `TreatWarningsAsErrors=false`（在 PublishAot 配置下）保持这些底层类库的剪裁警告可见，同时完成原生机器码编译与部署。
2. **动态查询约束**：
   - 所有业务查询均需使用可静态分析的 LINQ，避免在生产中引入动态构建未注册泛型类型的行为。
3. **环境与生产建议**：
   - Native AOT 二进制在生产上线前，必须在目标 Linux 容器环境进行完整真实数据库端到端集成测试与压测，不能以编译成功作为单一准入指标。
