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
    public class dt209_BaseBUS
    {
        TPLogger logger;

        private static dt209_BaseBUS instance;

        public static dt209_BaseBUS Instance
        {
            get { if (instance == null) instance = new dt209_BaseBUS(); return instance; }
            private set { instance = value; }
        }

        private dt209_BaseBUS() { logger = new TPLogger(MethodBase.GetCurrentMethod().DeclaringType.FullName); }

        public bool CanCreateRoot(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return false;
            userId = userId.Trim().ToUpperInvariant();
            using (var context = new DBDocumentManagementSystemEntities())
            {
                return (from membership in context.dm_GroupUser
                        join groupInfo in context.dm_Group on membership.IdGroup equals groupInfo.Id
                        where membership.IdUser == userId
                            && groupInfo.DisplayName == "ISO14001組"
                            && groupInfo.IdDept == "7"
                        select membership.Id).Any();
            }
        }

        public int AddForUser(dt209_Base item, string userId)
        {
            if (item.IdParent == -1 && !CanCreateRoot(userId)) return -1;
            return Add(item);
        }

        public List<string> GetRootDepartments(string userId)
        {
            if (!CanCreateRoot(userId)) return new List<string>();
            using (var context = new DBDocumentManagementSystemEntities())
            {
                return context.dm_Group.Where(g => g.DisplayName == "ISO14001組"
                    && g.IdDept != null && g.IdDept != "")
                    .Select(g => g.IdDept).Distinct().OrderBy(d => d).ToList();
            }
        }

        public bool AddRootsForUser(dt209_Base template, IEnumerable<string> departmentIds, string userId)
        {
            try
            {
                var selected = departmentIds.Distinct().ToList();
                var allowed = GetRootDepartments(userId);
                if (selected.Count == 0 || selected.Any(d => !allowed.Contains(d))) return false;

                using (var context = new DBDocumentManagementSystemEntities())
                using (var transaction = context.Database.BeginTransaction())
                {
                    foreach (var departmentId in selected)
                    {
                        context.dt209_Base.Add(new dt209_Base
                        {
                            IdParent = -1,
                            IdDept = departmentId,
                            DocCode = template.DocCode,
                            DisplayName = template.DisplayName,
                            DisplayNameVN = template.DisplayNameVN,
                            Articles = template.Articles,
                            DocumentCategory = template.DocumentCategory,
                            DocType = template.DocType,
                            NotifyCycle = template.NotifyCycle,
                            IsPaperType = template.IsPaperType
                        });
                    }
                    context.SaveChanges();
                    transaction.Commit();
                    return true;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                return false;
            }
        }

        public int Add(dt209_Base item)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    _context.dt209_Base.Add(item);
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

        public List<dt209_Base> GetList()
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt209_Base.Where(r => r.IsDel != true).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt209_Base> GetListByParentId(int idParent)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt209_Base.Where(r => r.IsDel != true && r.IdParent == idParent).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt209_Base> GetAllChildByParentId(int parentId)
        {
            var allChildren = new List<dt209_Base>();
            var visited = new HashSet<int>(); // To track visited nodes and avoid circular references

            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    // Fetch all records in one query to reduce database calls
                    var allRecords = _context.dt209_Base.Where(r => r.IsDel != true).ToList();
                    var parent = allRecords.FirstOrDefault(r => r.Id == parentId);

                    if (parent == null)
                    {
                        return allChildren;
                    }

                    // Recursive local function
                    void FetchChildren(dt209_Base current)
                    {
                        if (current == null || visited.Contains(current.Id))
                            return;

                        visited.Add(current.Id);
                        allChildren.Add(current);

                        var children = allRecords.Where(r => r.IdParent == current.Id).ToList();
                        foreach (var child in children)
                        {
                            FetchChildren(child);
                        }
                    }

                    FetchChildren(parent);
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }

            return allChildren; // Return the entire list of children
        }

        public dt209_Base GetItemById(int id)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt209_Base.FirstOrDefault(r => r.Id == id);
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public dt209_Base GetParentById(int id)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    var child = _context.dt209_Base.FirstOrDefault(r => r.Id == id);
                    if (child == null)
                        return null;

                    return _context.dt209_Base.FirstOrDefault(r => r.Id == child.IdParent);
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public bool AddOrUpdate(dt209_Base item)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    _context.dt209_Base.AddOrUpdate(item);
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

        public bool UpdateRange(List<dt209_Base> items)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    // Thêm hoặc cập nhật các bản ghi trong vòng lặp
                    foreach (var item in items)
                    {
                        _context.dt209_Base.AddOrUpdate(item); // Dùng AddOrUpdate để thêm hoặc cập nhật
                    }

                    // Gọi SaveChanges một lần sau khi tất cả bản ghi đã được thêm/cập nhật
                    int affectedRecords = _context.SaveChanges();

                    // Kiểm tra nếu có bản ghi nào đã bị ảnh hưởng (thêm/cập nhật)
                    return affectedRecords > 0;
                }
            }
            catch (Exception ex)
            {
                // Log lỗi và trả về false nếu xảy ra lỗi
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
                    var entity = _context.dt209_Base.FirstOrDefault(r => r.Id == Id);
                    entity.IsDel = true;
                    _context.dt209_Base.AddOrUpdate(entity);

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
