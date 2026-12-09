# Aether.Admin AI-First Development System

This directory (`.ai/`) is the single source of truth for AI-assisted development on **Aether.Admin** (.NET 10, ASP.NET Core Minimal API, EF Core 10, PostgreSQL, Native AOT, Modular Monolith).

## Directory Layout

- `architecture/`: Ground-truth architecture, module boundaries, and dependency rules derived directly from the codebase.
- `rules/`: Non-negotiable engineering rules (`coding-rules.md`, `architecture-rules.md`, `aot-rules.md`, `database-rules.md`, `security-rules.md`).
- `skills/`: Progressive-disclosure AI Skills (`SKILL.md` + `references/` + `examples/`).
  - `aether-admin/` — Master entry skill & workflow orchestrator
  - `minimal-api/` — Minimal API endpoints, routing, DTOs, `EndpointHelper`, `ApiResponse<T>`
  - `efcore-aot/` — EF Core 10, `AppDbContext`, `IEntityConfigurationContributor`, static LINQ, compiled models, JSON Source Gen, Native AOT
  - `module-architecture/` — Creating and registering new business modules under `src/Modules/`
  - `security-rbac/` — JWT + Security Stamp, `IPermissionDefinitionContributor`, `RequirePermission`, `DataPermissionQueryExtensions`, `AuditMiddleware`
  - `multi-tenancy/` — `TenantEntity`, composite `(TenantId, Id)` keys, `ITenantRepository`, tenant locking, cross-tenant isolation
  - `testing/` — `UnitTests` & `IntegrationTests` (xUnit), `integration.ps1`
  - `code-review/` — Automated & manual pre-merge checklist (ERROR / WARNING / INFO)
- `templates/`: Ready-to-copy C# templates extracted from real modules (`Aether.Admin.Inventory` and `Aether.Admin.System`).

## Tool Integration

- Root `AGENTS.md` is the entry point for Codex / Antigravity / generic agents.
- `.claude/skills/` (or `CLAUDE.md`) mirrors/references `.ai/skills/` for Claude Code compatibility.
- `.agent/skills/` mirrors/references `.ai/skills/` for Antigravity workspace skills compatibility.

## Validation Scripts

Run from repository root:

- `scripts/ai-validation/check-architecture.ps1`
- `scripts/ai-validation/check-aot-rules.ps1`
- `scripts/ai-validation/validate-aot.ps1`
