# Aether.Admin 模块化单体架构升级设计文档

## 一、架构升级概述

本项目从原有的分层单体架构（Layered Monolith）成功升级为**模块化单体架构（Modular Monolith）**。

在严格保留现有技术栈（.NET 10 Minimal API, EF Core 10, PostgreSQL, Redis, JWT, RBAC + 数据权限, Native AOT, System.Text.Json Source Generation, EF Core Compiled Model）与所有数据库表结构的前提下，系统实现了业务模块纵向解耦、职责单一、边界清晰与高内聚低耦合。

---

## 二、模块拆分与目录结构

升级后的工程目录结构如下：

```
src/
├── Api/
│   ├── Endpoints/
│   │   ├── AuthEndpoints.cs         # 登录认证、菜单树检索、权限码检索
│   │   ├── UserEndpoints.cs         # 用户增删改查
│   │   ├── DepartmentEndpoints.cs   # 部门树、部门增删改查
│   │   ├── OrganizationEndpoints.cs # 组织机构增删改查
│   │   ├── PostEndpoints.cs         # 岗位增删改查
│   │   ├── RoleEndpoints.cs         # 角色增删改查
│   │   ├── MenuEndpoints.cs         # 菜单增删改查
│   │   ├── PermissionEndpoints.cs   # 角色权限与数据范围分配
│   │   ├── AuditEndpoints.cs        # 审计日志检索
│   │   └── EndpointHelper.cs        # 统一响应包装与路由辅助
│   ├── Middleware/                  # 审计与异常中间件（含脱敏）
│   ├── Filters/                     # 权限过滤与安全判定
│   ├── Program.cs                   # 显式依赖注入与端点装配入口
│   └── ApiJsonContext.cs            # Native AOT 序列化源生成上下文
│
├── Application/
│   ├── Modules/
│   │   ├── Identity/                # 认证、凭据与安全上下文
│   │   ├── Users/                   # 用户管理应用用例
│   │   ├── Organization/            # 部门树与组织机构用例
│   │   ├── Posts/                   # 岗位应用用例
│   │   ├── Roles/                   # 角色应用用例
│   │   ├── Menus/                   # 菜单与路由组件用例
│   │   ├── Authorization/           # 授权分配与通用数据权限评估器
│   │   ├── Audit/                   # 审计日志查询用例
│   │   └── Tenant/                  # 租户隔离事务与引用校验接口
│   └── Shared/
│       ├── Exceptions/              # AppException 业务异常
│       ├── Validation/              # 通用文本、分页、ID校验工具
│       └── Tree/                    # 通用高性能树形关系装配器
│
├── Domain/
│   ├── Entities/                    # 领域实体
│   ├── Enums/                       # 枚举定义 (DataScopeType, MenuType, RoleType)
│   ├── ValueObjects/                # 权限码清单 (PermissionCatalog)
│   └── Shared/                      # IDataScopedEntity, ITenantScoped 等通用接口
│
├── Infrastructure/
│   ├── Persistence/
│   │   ├── AppDbContext.cs          # 统一 EF Core 上下文
│   │   ├── Configurations/          # Fluent API 映射配置
│   │   └── Compiled/                # Native AOT 编译模型
│   ├── Modules/
│   │   ├── Identity/                # 身份凭据检索仓储
│   │   ├── Users/                   # 用户仓储实现
│   │   ├── Organization/            # 部门与组织机构仓储实现
│   │   ├── Posts/                   # 岗位仓储实现
│   │   ├── Roles/                   # 角色仓储实现
│   │   ├── Menus/                   # 菜单仓储实现
│   │   ├── Authorization/           # 授权仓储与通用数据权限 LINQ 扩展
│   │   ├── Audit/                   # 审计日志存储与分页查询仓储
│   │   └── Tenant/                  # 租户行锁、版本推进与引用校验仓储
│   ├── Redis/                       # 权限快照分布式缓存
│   └── Repositories/                # 兼容性门面 (AdminRepository, DataPermissionService)
│
└── Security/
    ├── Authorization/               # JWT 身份校验与事件处理
    └── Jwt/                         # Token 生成与 PBKDF2 密码服务
```

---

## 三、上帝类重构与职责划分

### 3.1 拆分 `AdminService`
原 `AdminService` 承载了全系统所有管理功能，拆分为 8 个高内聚的业务服务：
- `UserService`：用户检索、创建、更新、删除及密码加密协调。
- `DepartmentService`：部门管理，结合 `TreeHelper` 进行通用树拼装。
- `OrganizationService`：组织机构独立管理。
- `PostService`：岗位独立管理。
- `RoleService`：角色增删改查，严格限制系统保留标识 "ADMIN"。
- `MenuService`：菜单路由资源管理与菜单树拼装。
- `RolePermissionService`：角色菜单分配与数据权限范围配置。
- `AuditService`：审计日志分页检索。
- `AdminService` 保留为兼容门面，委托各独立服务执行，完全保证向后兼容性。

### 3.2 拆分 `AdminRepository`
原 867 行的 `AdminRepository` 拆分为各个领域的单一职责聚合仓储：
- `UserRepository`：负责用户表、用户角色、用户岗位持久化与关联删除。
- `DepartmentRepository`：负责部门树维护、循环引用检测与子树路径更新。
- `OrganizationRepository`：组织机构数据访问。
- `PostRepository`：岗位数据访问。
- `RoleRepository`：角色数据访问与数据权限默认范围初始化。
- `MenuRepository`：菜单资源数据访问与层级防环校验。
- `PermissionRepository`：角色关联菜单与部门范围关系更新。
- `TenantRepository`：租户级行锁（`LockTenantAsync`）、权限版本自增（`CommitTenantAsync`）与跨租户引用边界校验。
- `AuditRepository`：审计日志持久化与分页检索。
- 原 `AdminRepository` 成为轻量级门面，所有调用被转发至专有仓储。

### 3.3 拆分 `Endpoints.cs`
原集中式路由定义文件拆分为各模块独立的 Minimal API 扩展方法：
- `MapAuthEndpoints()`
- `MapUserEndpoints()`
- `MapDeptEndpoints()` / `MapDepartmentEndpoints()`
- `MapOrganizationEndpoints()`
- `MapPostEndpoints()`
- `MapRoleEndpoints()`
- `MapMenuEndpoints()`
- `MapPermissionEndpoints()`
- `MapAuditEndpoints()`

在 `Program.cs` 中统一进行清晰显式的流水线装配，严禁反射扫描。

---

## 四、通用数据权限体系设计

### 4.1 核心组件设计
1. **`DataScopeType` 枚举**：
   - `All = 1`：全租户范围（受租户边界隔离保护，绝不可越界）。
   - `Custom = 2`：自定义部门范围（支持多个部门 ID 联合）。
   - `Dept = 3`：仅限本部门。
   - `DeptChild = 4`：本部门及下属子孙部门树。
   - `Self = 5`：仅限本人（或本人创建的数据）。
2. **`DataPermissionContext`**：
   从当前登录用户的 `AuthorizationSnapshot` 生成安全评估上下文，封装租户、用户、部门及生效的数据权限范围。
3. **`DataPermissionEvaluator`**：
   内存与单项操作评估器，严格遵循：
   - 租户隔离校验（最高优先级，租户不匹配直接拒绝）。
   - ALL 或系统管理员放行（同一租户内）。
   - SELF 校验实体拥有者。
   - 部门集合包含校验（CUSTOM / DEPT / DEPT_CHILD）。
   - 默认拒绝策略（Default Deny）。
4. **`DataPermissionQueryExtensions`**：
   数据库层通用 LINQ 扩展，提供 `ApplyUserDataPermission` 与针对 `IDataScopedEntity` 的通用 `ApplyDataPermission<T>` 过滤，确保过滤在数据库 SQL 层面完成，不依赖在内存中全量拉取。

---

## 五、多租户隔离与并发机制

1. **不可篡改的租户上下文**：
   `TenantId` 强制源自已签名且校验过的 JWT Claim，并在请求时通过安全戳（Security Stamp）和数据库实时租户状态检验。
2. **租户行级排他锁**：
   保留原有高一致性保障，在写入时通过 `TenantRepository.LockTenantAsync` 对 `sys_tenant` 执行行级更新锁定，并在事务提交时自增 `PermissionVersion`，触发全局缓存失效。
3. **外键跨租户防御**：
   在添加或修改用户、部门、岗位、角色时，统一通过 `TenantRepository` 严格验证目标 ID 在当前租户下的有效性，杜绝跨租户数据串扰。

---

## 六、审计基础设施与 Outbox 评估

1. **脱敏机制**：
   `AuditMiddleware` 对敏感键名（`password`, `token`, `secret`, `credential`, `key`, `authorization`）统一脱敏为 `***`，杜绝凭据泄漏。
2. **异常隔离**：
   审计写入错误记录结构化错误日志，不阻断正常业务请求完成。
3. **Outbox Pattern 架构评估**：
   - **实施考量**：在极高并发或分布式场景下，可引入 `sys_audit_outbox` 表，与业务变更在同一个数据库本地事务中持久化；由后台托管服务（`IHostedService`）批量拉取并异步投递。
   - **本次结论**：当前单体架构下，EF Core 统一在单一 PostgreSQL 实例内执行，通过轻量级异步 `AppendAsync` 已具备高吞吐能力；本次保持现有的事务一致性与可靠写入，后续若引入消息队列或分库架构再启动 Outbox 机制。

---

## 七、Native AOT 与质量验证

1. **Native AOT 编译验证**：
   - `dotnet publish src/Api/Api.csproj -c Release -p:PublishAot=true` 执行成功。
   - 成功生成原生二进制可执行文件 `Api.exe`（51,464,704 字节），无动态反射加载，保留 System.Text.Json 源生成。
2. **自动化测试**：
   - 新增 `tests/UnitTests`（32 个测试用例，覆盖输入校验、数据权限 5 种范围、JWT 凭证、密码算法、树形结构）。
   - 新增 `tests/IntegrationTests`（8 个测试用例，覆盖用户、部门、角色保护、租户隔离、审计日志）。
   - 全部 40 个测试用例 100% 通过。
