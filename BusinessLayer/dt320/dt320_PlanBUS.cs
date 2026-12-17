using DataAccessLayer;
using Logger;
using System;
using System.Collections.Generic;
using System.Data.Entity.Migrations;
using System.Linq;
using System.Reflection;

namespace BusinessLayer
{
    public class dt320_PlanBUS
    {
        private readonly TPLogger logger;
        private static dt320_PlanBUS instance;

        public static dt320_PlanBUS Instance
        {
            get { if (instance == null) instance = new dt320_PlanBUS(); return instance; }
            private set { instance = value; }
        }

        private dt320_PlanBUS()
        {
            logger = new TPLogger(MethodBase.GetCurrentMethod().DeclaringType.FullName);
        }

        public List<dt320_Plan> GetList()
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt320_Plan.Where(r => r.RemoveAt == null).OrderBy(r => r.Id).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt320_Plan> GetListIsRemove()
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt320_Plan.Where(r => r.RemoveAt != null).OrderBy(r => r.Id).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt320_Plan> GetListByAuditItem(int idAuditItem)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt320_Plan.Where(r => r.IdAuditItem == idAuditItem && r.RemoveAt == null).OrderBy(r => r.Id).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public dt320_Plan GetItemById(int id)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt320_Plan.FirstOrDefault(r => r.Id == id);
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        // Save the complete plan atomically; physical file copying is handled by the form.
        public int CreatePlan(dt320_Plan plan, dm_Attachment attachment,
            List<string> supervising, List<string> accompanying,
            List<string> recipients, List<string> confirmations)
        {
            using (var context = new DBDocumentManagementSystemEntities())
            using (var transaction = context.Database.BeginTransaction())
            {
                var item = context.dt320_AuditItem.FirstOrDefault(i => i.Id == plan.IdAuditItem && i.IsActive && i.RemoveAt == null);
                if (item == null) throw new InvalidOperationException("稽核項目已停用，請重新選擇。");
                if (!new[] { "M", "H", "Q", "Y" }.Contains(item.CycleType))
                    throw new InvalidOperationException("稽核項目的週期無效。");
                if (plan.CycleType != item.CycleType)
                    throw new InvalidOperationException("週期已變更，請重新開啟表單選擇稽核項目。");
                if (string.IsNullOrWhiteSpace(plan.DisplayName) || plan.DisplayName.Trim().Length > 200 ||
                    supervising.Count == 0 || accompanying.Count == 0)
                    throw new InvalidOperationException("請填寫計劃及兩組參與人員。");
                foreach (var ids in new[] { supervising, accompanying, recipients, confirmations })
                    if (ids.Any(string.IsNullOrWhiteSpace) || ids.Distinct().Count() != ids.Count)
                        throw new InvalidOperationException("請選擇有效且不重複的工號。");
                plan.CycleType = item.CycleType;
                plan.PeriodYear = (short)plan.AuditAt.Year;
                plan.PeriodNo = (byte)(item.CycleType == "M" ? plan.AuditAt.Month :
                    item.CycleType == "Q" ? (plan.AuditAt.Month - 1) / 3 + 1 :
                    item.CycleType == "H" ? (plan.AuditAt.Month - 1) / 6 + 1 : 1);
                context.dm_Attachment.Add(attachment);
                context.SaveChanges();
                plan.IdAdt = attachment.Id;
                context.dt320_Plan.Add(plan);
                context.SaveChanges();
                var groups = new[] { supervising, accompanying };
                for (int index = 0; index < groups.Length; index++)
                {
                    var ids = groups[index];
                    var people = context.dm_User.Where(u => ids.Contains(u.Id) && u.Status == 0).ToList();
                    if (people.Count != ids.Count || people.Any(u => u.IdDepartment == null || !u.IdDepartment.StartsWith("7")))
                        throw new InvalidOperationException("參與人員資料已變更，請重新選擇。");
                    foreach (var department in people.GroupBy(u => u.IdDepartment))
                    {
                        var participation = new dt320_PlanDepartment { IdPlan = plan.Id, IdDept = department.Key,
                            ParticipationType = (byte)(index + 1), CreateAt = plan.CreateAt, CreateBy = plan.CreateBy };
                        context.dt320_PlanDepartment.Add(participation);
                        context.SaveChanges();
                        foreach (var person in department)
                            context.dt320_PlanUser.Add(new dt320_PlanUser { IdPlanDepartment = participation.Id,
                                IdUser = person.Id, CreateAt = plan.CreateAt, CreateBy = plan.CreateBy });
                    }
                }
                var additional = new[] { recipients, confirmations };
                var additionalIds = recipients.Concat(confirmations).Distinct().ToList();
                if (context.dm_User.Count(u => additionalIds.Contains(u.Id) && u.Status == 0 &&
                    u.IdDepartment != null && u.IdDepartment.StartsWith("7")) != additionalIds.Count)
                    throw new InvalidOperationException("通知或確認人員資料已變更，請重新選擇。");
                for (int role = 0; role < additional.Length; role++)
                    for (int order = 0; order < additional[role].Count; order++)
                        context.dt320_PlanParticipant.Add(new dt320_PlanParticipant
                        {
                            IdPlan = plan.Id, IdUser = additional[role][order],
                            RoleType = (byte)(role + 1), SequenceNo = order + 1
                        });
                context.SaveChanges();
                transaction.Commit();
                return plan.Id;
            }
        }

        public int Add(dt320_Plan item)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    _context.dt320_Plan.Add(item);
                    int affectedRecords = _context.SaveChanges();
                    return affectedRecords > 0 ? item.Id : -1;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                return -1;
            }
        }

        public bool AddRange(List<dt320_Plan> items)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    _context.dt320_Plan.AddRange(items);
                    return _context.SaveChanges() > 0;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                return false;
            }
        }

        public bool AddOrUpdate(dt320_Plan item)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    _context.dt320_Plan.AddOrUpdate(item);
                    return _context.SaveChanges() > 0;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                return false;
            }
        }

        // Marks only this record as removed. Related records are handled by the caller.

        public bool SoftRemoveById(int id, string removeBy)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    var item = _context.dt320_Plan.FirstOrDefault(r => r.Id == id && r.RemoveAt == null);
                    if (item == null) return false;
                    item.RemoveAt = DateTime.Now;
                    item.RemoveBy = removeBy;
                    return _context.SaveChanges() > 0;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                return false;
            }
        }

        // Physical deletion, matching RemoveById in the existing BUS classes.

        public bool RemoveById(int id)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    var item = _context.dt320_Plan.FirstOrDefault(r => r.Id == id);
                    if (item == null) return false;
                    _context.dt320_Plan.Remove(item);
                    return _context.SaveChanges() > 0;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                return false;
            }
        }
    }
}
