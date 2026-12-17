# Implementation plan

## Technical context
C# WinForms, DevExpress, .NET Framework 4.7.2, EF6 database-first, SQL Server.

## Constitution check
All operations use EF entities and LINQ. SQL only stores data. Preserve the user-updated EDMX/generated entities and unrelated changes. No raw SQL, new PlanFile table, or SQL menu/role registration.

## Data model
Plan.IdAdt references dm_Attachment through code. PlanDepartment/PlanUser store actual department/group membership. PlanParticipant stores optional recipients (RoleType 1) and confirmation participants (2), ordered by SequenceNo. Report/ReportFile remain report attachments.

## Sequence
1. Update spec and tasks for the applied schema.
2. Include generated participant entity in project; use EF to save all plan data transactionally.
3. Use Plan.IdAdt for filename display/opening. Keep file cleanup on database failure.
4. Compose two child menu elements in f00_FluentFrame using existing 320 access; retain plan auto-open.
5. Verify management grid, cycle selection, build and runtime structure without accessing production data; document remaining database acceptance checks.
