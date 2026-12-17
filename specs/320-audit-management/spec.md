# Module 320: plan creation and audit item management

## User stories and requirements
1. A manager opens 稽核項目管理 beneath 稽核管理系統 to add, edit and soft-delete audit items with a predefined cycle. Grid shows only 稽核項目 and 週期.
2. A planner selects an active item in f320_Add. Its cycle is filled automatically and read-only. Historical plans keep their saved cycles and item names after item removal.
3. 確認 validates title (1..200 characters), date, active item, existing file and both personnel groups; saves atomically; closes and refreshes the list. Errors retain input.
4. Employees are grouped by actual department and selected group. No duplicates within a group; a department may participate in both groups.
5. Optional notification recipients and confirmation participants are stored in row order. Sending notifications and executing approvals are outside scope.
6. Use the user-updated EDMX: Plan.IdAdt stores the plan file; PlanParticipant stores recipients and confirmation staff. Code creates menu children using existing 320 access; no menu or role SQL is needed. Plan list/report upload remain reachable.
7. Period is derived from audit date because the form has no independent period input. Cycle changes affect future plans.

## Acceptance scenarios
Using the schema already applied by the user, add/edit/delete items; create plan with both groups and optional lists; inspect records/file; reopen list and verify uploads. Exercise missing required data, duplicates, invalid file and database failure with file cleanup. Build affected projects.

## Accepted schema correction
Use EF entities and LINQ only; no raw SQL or PlanFile table. The SQL script is storage-only and has already been applied by the user. Register the new participant entity in DataAccessLayer.csproj.

## Required UI template
Copy uc312_GroupMgmt including its Designer and resx into uc320_jihexiangmuguanli. Preserve its toolbar fonts, 32px icons, layout spacing, grid styles, navigator and footer. Adapt actions to 新增/刷新 and item edit/delete; show 稽核項目 and 週期 with hidden Id. Remove exam-specific settings, export and question-count summary. The control must remain editable in the WinForms Designer.

The add/edit item dialog must copy f312_SettingExam Designer/resx into f320_AuditItemInfo. Keep the original toolbar confirmation, fonts, icon, form size, border and layout style; replace exam inputs with 稽核項目 text and 週期 selection. Remove the former dynamically built dialog.
