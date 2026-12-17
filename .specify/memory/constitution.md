# KnowledgeSystem Constitution
Version 1.0.0 | Ratified 2026-12-14

- Preserve C# WinForms, DevExpress, .NET Framework 4.7.2 and Entity Framework 6 architecture.
- Database operations belong in BusinessLayer. Validate input in controls and show actionable errors.
- SQL is only for data storage. All business validation, joins, filtering, grouping, duplicate prevention, permissions decisions, cycle calculations and workflow logic must be implemented in C#/LINQ. Do not add business logic through stored procedures, triggers, views, CHECK/UNIQUE constraints, foreign keys or database defaults. Keep only identity primary keys and required NOT NULL columns according to the existing schema convention. SQL scripts only define storage. Module 320 menu composition and permissions reuse must be handled in C# without SQL menu/role scripts.
- Save related records atomically; clean up copied files on failure.
- Preserve records and permissions; keep schema changes limited to storage requested by the user.
- Traditional Chinese application labels; Vietnamese user communication.
- For new or changed WinForms screens, copy the appropriate existing system Form/UC including Designer and resx; preserve its layout, toolbar, icons, spacing and interactions, then adapt only required fields/actions/business behavior. Apply the same visual conventions to popup menus, dropdown contents/headers, text editors and message dialogs. Explicitly configure popup/dropdown fonts so framework defaults do not render smaller text. For module 320 item management, use the shared TPConfigs.fontUI14 for popup normal/hover text as requested by the user.
- Build affected projects. Record unexecuted database/UI checks honestly.
- No implicit notification dispatch or production migrations.
