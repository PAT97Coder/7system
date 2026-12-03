using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using DataAccessLayer;

namespace BusinessLayer
{
    public sealed class Lab208Alert
    {
        public string Department { get; set; }
        public string ManagerUserId { get; set; }
        public string SN { get; set; }
        public string DeviceName { get; set; }
        public string Location { get; set; }
        public long? ReadingId { get; set; }
        public DateTime? MeasuredAt { get; set; }
        public DateTime? ReceivedAt { get; set; }
        public DateTime? ReportSlot { get; set; }
        public decimal? Temperature { get; set; }
        public decimal? Humidity { get; set; }
        public decimal TempMin { get; set; }
        public decimal TempMax { get; set; }
        public decimal HumidityMin { get; set; }
        public decimal HumidityMax { get; set; }
        public string Status { get; set; }
    }

    public sealed class dt208_NotificationBUS
    {
        public string GetPreviewDiagnostics(string providerConnectionString)
        {
            using (var db = new Lab208NotificationContext(providerConnectionString))
            {
                int devices = db.Devices.Count();
                long readings = db.Readings.LongCount();
                var departments = db.Groups.Where(g => g.DisplayName == "溫濕度組")
                    .Select(g => g.IdDept).Distinct().OrderBy(x => x).ToList();
                return "Devices=" + devices + Environment.NewLine + "Readings=" + readings + Environment.NewLine
                    + string.Join(Environment.NewLine, departments.Select(d => "DepartmentGroup=" + d + "; Recipients="
                        + string.Join(",", GetRecipients(providerConnectionString, d, new string[0]))));
            }
        }

        public List<string> GetRecipients(string providerConnectionString, string department, IEnumerable<string> managers)
        {
            using (var db = new Lab208NotificationContext(providerConnectionString))
            {
                var membership = (from g in db.Groups.AsNoTracking()
                    join m in db.Members.AsNoTracking() on g.Id equals m.IdGroup
                    join u in db.Users.AsNoTracking() on m.IdUser equals u.Id
                    where (g.IdDept == department && (g.DisplayName == "溫濕度組" || g.DisplayName == "溫濕度【編輯】" || g.DisplayName == "溫濕度【處理】"))
                        || (g.IdDept == "*" && g.DisplayName == "溫濕度【管理】")
                    select new { m.IdUser, g.DisplayName, g.IdDept }).ToList();
                var authorizedManagers = new HashSet<string>(managers.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim().ToUpperInvariant()));
                return membership.Where(m => (m.IdDept == department && m.DisplayName == "溫濕度組") || authorizedManagers.Contains(m.IdUser.Trim().ToUpperInvariant()))
                    .Select(m => m.IdUser.Trim().ToUpperInvariant()).Distinct().OrderBy(x => x).ToList();
            }
        }

        public List<Lab208Alert> GetAlerts(string providerConnectionString, DateTime since, DateTime slot)
        {
            using (var db = new Lab208NotificationContext(providerConnectionString))
            {
                db.Configuration.AutoDetectChangesEnabled = false;
                DateTime cutoff = slot.AddMinutes(30);
                var candidates = (from r in db.Readings.AsNoTracking()
                    join d in db.Devices.AsNoTracking() on r.SN equals d.SN
                    where r.MeasuredAt <= cutoff && r.ReceivedAt <= cutoff
                        && ((r.MeasuredAt.Hour == 7 && r.MeasuredAt.Minute >= 30)
                            || (r.MeasuredAt.Hour == 8 && r.MeasuredAt.Minute <= 30)
                            || (r.MeasuredAt.Hour == 15 && r.MeasuredAt.Minute >= 30)
                            || (r.MeasuredAt.Hour == 16 && r.MeasuredAt.Minute <= 30))
                    let c = db.Configs.Where(c => c.IdDevice == d.Id && c.EffectiveFrom <= r.MeasuredAt)
                        .OrderByDescending(c => c.EffectiveFrom).FirstOrDefault()
                    let action = db.Actions.Where(a => a.ReadingId == r.Id && a.CreatedAt <= cutoff)
                        .OrderByDescending(a => a.Id).FirstOrDefault()
                    where c != null
                    select new { Reading = r, Config = c, Closed = action != null && action.IsClosed }).ToList();
                // Select before checking limits: an abnormal neighbour must not replace a normal report sample.
                var samples = candidates.Where(x => dt208_EnvironmentRules.ReportTarget(x.Reading.MeasuredAt).HasValue)
                    .GroupBy(x => new { x.Reading.SN, x.Config.IdDept, x.Config.Location,
                        Target = dt208_EnvironmentRules.ReportTarget(x.Reading.MeasuredAt).Value })
                    .Where(g => g.Key.Target <= slot)
                    .Select(g => dt208_EnvironmentRules.SelectReportSample(g, g.Key.Target,
                        x => x.Reading.MeasuredAt, x => x.Reading.Id));
                var alerts = samples.Where(x => x.Config.DeviceState == 0
                        && (dt208_EnvironmentRules.IsOutside(x.Reading.Temperature, x.Config.TempMin, x.Config.TempMax)
                            || dt208_EnvironmentRules.IsOutside(x.Reading.Humidity, x.Config.HumidityMin, x.Config.HumidityMax))
                        && (x.Reading.ReceivedAt > since.AddMinutes(30) || !x.Closed))
                    .Select(x => MakeAlert(x.Config, x.Reading.SN, x.Reading,
                        x.Closed ? "本期取樣超限（已結案）" : x.Reading.ReceivedAt > since.AddMinutes(30) ? "新增取樣超限／待處理" : "取樣超限未結案")).ToList();

                var devices = (from d in db.Devices.AsNoTracking()
                    let c = db.Configs.Where(c => c.IdDevice == d.Id && c.EffectiveFrom <= slot)
                        .OrderByDescending(c => c.EffectiveFrom).FirstOrDefault()
                    where c != null && c.DeviceState == 0
                    let r = db.Readings.Where(r => r.SN == d.SN && r.MeasuredAt >= c.EffectiveFrom
                        && r.MeasuredAt <= slot && r.ReceivedAt <= slot).OrderByDescending(r => r.MeasuredAt).FirstOrDefault()
                    select new { d.SN, Config = c, Reading = r }).ToList();
                foreach (var d in devices)
                    if (slot - (d.Reading?.MeasuredAt ?? d.Config.EffectiveFrom) > TimeSpan.FromMinutes(d.Config.ExpectedMinutes))
                        alerts.Add(MakeAlert(d.Config, d.SN, d.Reading, d.Reading == null ? "尚無資料" : "資料逾時"));
                return alerts.OrderBy(a => a.Department).ThenBy(a => a.SN).ThenBy(a => a.MeasuredAt).ToList();
            }
        }

        private static Lab208Alert MakeAlert(Lab208Config c, string sn, Lab208Reading r, string status)
        {
            return new Lab208Alert { Department = c.IdDept, ManagerUserId = c.IdManager, SN = sn,
                DeviceName = c.DisplayName, Location = c.Location, ReadingId = r?.Id, MeasuredAt = r?.MeasuredAt,
                ReceivedAt = r?.ReceivedAt, ReportSlot = r == null ? null : dt208_EnvironmentRules.ReportTarget(r.MeasuredAt),
                Temperature = r?.Temperature, Humidity = r?.Humidity, TempMin = c.TempMin, TempMax = c.TempMax,
                HumidityMin = c.HumidityMin, HumidityMax = c.HumidityMax, Status = status };
        }
    }
}
