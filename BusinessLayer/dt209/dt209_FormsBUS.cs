using DataAccessLayer;
using Logger;
using System;
using System.Collections.Generic;
using System.Data.Entity.Migrations;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer
{
    public class dt209_FormsBUS
    {
        TPLogger logger;

        private static dt209_FormsBUS instance;

        public static dt209_FormsBUS Instance
        {
            get { if (instance == null) instance = new dt209_FormsBUS(); return instance; }
            private set { instance = value; }
        }

        private dt209_FormsBUS() { logger = new TPLogger(MethodBase.GetCurrentMethod().DeclaringType.FullName); }

        public static DateTime? CalculateSuggestedUpdateDate(DateTime startDate, int? notifyCycle)
        {
            int months = notifyCycle.GetValueOrDefault();
            int remainingMonths = (DateTime.MaxValue.Year - startDate.Year) * 12 + DateTime.MaxValue.Month - startDate.Month;
            return months > 0 && months <= remainingMonths ? startDate.Date.AddMonths(months) : (DateTime?)null;
        }

        // Dùng cho luồng thêm/sửa nội dung; luồng ký/trả hồ sơ vẫn giữ nguyên ngày của bản ghi cũ.
        public int SaveDocument(dt209_Forms item, string userId)
        {
            try
            {
                userId = (userId ?? "").Trim().ToUpperInvariant();
                using (var context = new DBDocumentManagementSystemEntities())
                {
                    bool allowed = (from member in context.dm_GroupUser
                        join groupInfo in context.dm_Group on member.IdGroup equals groupInfo.Id
                        join user in context.dm_User on member.IdUser equals user.Id
                        where member.IdUser == userId && user.Status == 0
                            && (groupInfo.DisplayName == "ISO14001文件【編輯及刪除】" || groupInfo.DisplayName == "ISO14001文件【僅編輯】")
                        select member.Id).Any();
                    if (!allowed) throw new UnauthorizedAccessException("無權新增或修改文件。");
                    var notifyCycle = (from year in context.dt209_Base
                                       join document in context.dt209_Base on year.IdParent equals document.Id
                                       where year.Id == item.IdBase
                                       select document.NotifyCycle).SingleOrDefault();
                    item.SuggestedUpdateDate = CalculateSuggestedUpdateDate(item.UploadTime, notifyCycle);
                    if (item.Id == 0) context.dt209_Forms.Add(item);
                    else
                    {
                        var existing = context.dt209_Forms.Single(r => r.Id == item.Id);
                        if (existing.IsDel == true || existing.IdBase != item.IdBase)
                            throw new InvalidOperationException("文件狀態已變更，請重新載入。");
                        context.Entry(existing).CurrentValues.SetValues(item);
                    }
                    context.SaveChanges();
                    return item.Id;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                return -1;
            }
        }

        public int Add(dt209_Forms item)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    _context.dt209_Forms.Add(item);
                    int affectedRecords = _context.SaveChanges();

                    if (affectedRecords > 0)
                    {
                        return item.Id;
                    }

                    return -1;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                return -1;
            }
        }

        public bool AddRange(List<dt209_Forms> item)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    _context.dt209_Forms.AddRange(item);
                    int affectedRecords = _context.SaveChanges();

                    if (affectedRecords > 0)
                    {
                        return true;
                    }

                    return false;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                return false;
            }
        }

        public List<dt209_Forms> GetList()
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt209_Forms.Where(r => r.IsDel != true).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt209_Forms> GetListByBaseId(int baseId)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt209_Forms.Where(r => r.IdBase == baseId && r.IsDel != true).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt209_Forms> GetListByBaseIds(List<int> baseIds)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt209_Forms.Where(r => baseIds.Contains(r.IdBase) && r.IsDel != true).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt209_Forms> GetListProcessing()
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt209_Forms.Where(r => r.IsProcessing == true && r.IsDel != true).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public dt209_Forms GetItemById(int id)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt209_Forms.FirstOrDefault(r => r.Id == id);
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public bool AddOrUpdate(dt209_Forms item)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    _context.dt209_Forms.AddOrUpdate(item);
                    int affectedRecords = _context.SaveChanges();
                    return affectedRecords > 0;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                return false;
            }
        }

        public bool Remove(int Id)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    var entity = _context.dt209_Forms.FirstOrDefault(r => r.Id == Id);
                    if (entity == null || entity.IsDel == true) return false;
                    entity.DelTime = DateTime.Now;
                    entity.IsDel = true;
                    int affectedRecords = _context.SaveChanges();
                    return affectedRecords > 0;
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
