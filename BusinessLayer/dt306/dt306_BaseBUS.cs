using DataAccessLayer;
using Logger;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity.Migrations;
using System.IO;
using System.Linq;
using System.Net.Mail;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace BusinessLayer
{
    public class dt306_BaseBUS
    {
        TPLogger logger;

        private static dt306_BaseBUS instance;

        public static dt306_BaseBUS Instance
        {
            get { if (instance == null) instance = new dt306_BaseBUS(); return instance; }
            private set { instance = value; }
        }

        private dt306_BaseBUS() { logger = new TPLogger(MethodBase.GetCurrentMethod().DeclaringType.FullName); }

        public List<dt306_Base> GetList()
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt306_Base.ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt306_Base> TakeList(int numRecord)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt306_Base.OrderByDescending(r => r.UploadDate).Take(numRecord).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt306_Base> GetListByUploadUsr(string idUser)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt306_Base.Where(r => r.UploadUsr == idUser).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt306_Base> GetListComplete()
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt306_Base.Where(r => r.IsProcess == false).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt306_Base> GetListProcessing()
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt306_Base.Where(r => r.IsProcess == true).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public List<dt306_Base> GetListByNextStep(string idUser)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt306_Base.Where(r => r.NextStepProg == idUser).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public dt306_Base GetItemById(int id)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    return _context.dt306_Base.FirstOrDefault(r => r.Id == id);
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }

        public bool SaveApprovalStep(int idBase, string userId, int roleId, string documentFolder,
            IReadOnlyDictionary<int, string> signedFiles, IReadOnlyDictionary<int, string> rejectedFiles)
        {
            if (roleId != 1 && roleId != 2)
                return false;

            using (var context = new DBDocumentManagementSystemEntities())
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var document = context.dt306_Base.SingleOrDefault(r => r.Id == idBase);
                if (document == null || !document.IsProcess || document.IsCancel || document.NextStepProg != userId)
                    return false;

                var steps = context.dt306_Progress.Where(r => r.IdBase == idBase).OrderBy(r => r.Id).ToList();
                int stepIndex = steps.FindIndex(r => r.IdUsr == userId && r.IdRole == roleId);
                if (stepIndex < 0)
                    return false;

                var history = context.dt306_ProgInfo.Where(r => r.IdBase == idBase).ToList();
                if (history.Any(r => r.IdUsr == userId && (r.Desc == "簽名" || r.Desc == "確認")))
                    return false;

                var files = (from row in context.dt306_BaseAtts
                             join file in context.dm_Attachment on row.IdAtt equals file.Id into attachments
                             from file in attachments.DefaultIfEmpty()
                             where row.IdBase == idBase && !row.IsCancel
                             select new { Row = row, File = file }).ToList();
                bool isSigning = roleId == 1;
                if (files.Count <= rejectedFiles.Count ||
                    rejectedFiles.Keys.Any(id => files.All(r => r.Row.Id != id)) ||
                    (isSigning && files.Any(r => !rejectedFiles.ContainsKey(r.Row.Id) && !signedFiles.ContainsKey(r.Row.Id))) ||
                    (!isSigning && signedFiles.Count != 0))
                    return false;

                bool isLastStep = stepIndex == steps.Count - 1;
                string stagingFolder = Path.Combine(documentFolder, idBase.ToString());
                foreach (var entry in files)
                {
                    if (entry.File == null)
                        throw new IOException($"Missing metadata for attachment {entry.Row.Id}.");

                    if (rejectedFiles.TryGetValue(entry.Row.Id, out string reason))
                    {
                        entry.Row.Desc = reason;
                        entry.Row.UsrCancel = userId;
                        entry.Row.IsCancel = true;
                        continue;
                    }

                    string fileName = isSigning ? signedFiles[entry.Row.Id] : entry.File.EncryptionName;
                    if (string.IsNullOrWhiteSpace(fileName) || Path.GetFileName(fileName) != fileName)
                        throw new IOException($"Invalid attachment filename for attachment {entry.Row.Id}.");

                    string sourcePath = Path.Combine(stagingFolder, fileName);
                    if (!File.Exists(sourcePath))
                        throw new FileNotFoundException("Missing attachment in the signing folder.", sourcePath);

                    if (isLastStep)
                        PublishSignedFile(sourcePath, Path.Combine(documentFolder, fileName));

                    if (isSigning)
                        entry.File.EncryptionName = fileName;
                }

                var now = DateTime.Now;
                if (isLastStep)
                {
                    foreach (var item in history.Where(r => !r.SendNoteTime.HasValue))
                        item.SendNoteTime = now;
                }

                context.dt306_ProgInfo.Add(new dt306_ProgInfo
                {
                    IdBase = idBase,
                    IdUsr = userId,
                    RespTime = now,
                    Desc = isSigning ? "簽名" : "確認"
                });

                document.IsProcess = !isLastStep;
                document.NextStepProg = isLastStep ? "" : steps[stepIndex + 1].IdUsr;
                context.SaveChanges();
                transaction.Commit();
                return true;
            }
        }

        private static void PublishSignedFile(string sourcePath, string destinationPath)
        {
            if (File.Exists(destinationPath))
            {
                VerifyFileCopy(sourcePath, destinationPath);
                return;
            }

            string temporaryPath = destinationPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.Copy(sourcePath, temporaryPath);
                VerifyFileCopy(sourcePath, temporaryPath);
                File.Move(temporaryPath, destinationPath);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }

        private static void VerifyFileCopy(string sourcePath, string copyPath)
        {
            using (var source = File.OpenRead(sourcePath))
            using (var copy = File.OpenRead(copyPath))
            using (var sha = SHA256.Create())
            {
                if (source.Length == 0 || source.Length != copy.Length ||
                    !sha.ComputeHash(source).SequenceEqual(sha.ComputeHash(copy)))
                    throw new IOException($"Attachment copy does not match the source: {copyPath}");
            }
        }

        public int Add(dt306_Base item)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    _context.dt306_Base.Add(item);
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

        public bool AddOrUpdate(dt306_Base item)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    _context.dt306_Base.AddOrUpdate(item);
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

        public bool RemoveById(int id)
        {
            try
            {
                using (var _context = new DBDocumentManagementSystemEntities())
                {
                    var itemRemove = _context.dt306_Base.FirstOrDefault(r => r.Id == id);
                    _context.dt306_Base.Remove(itemRemove);

                    int affectedRecords = _context.SaveChanges();
                    return affectedRecords > 0;
                }
            }
            catch (Exception ex)
            {
                logger.Error(MethodBase.GetCurrentMethod().ReflectedType.Name, ex.ToString());
                throw;
            }
        }
    }
}
