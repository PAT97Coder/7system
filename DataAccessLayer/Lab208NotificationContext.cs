using System;
using System.Data.Entity;

namespace DataAccessLayer
{
    // Mapping EF6 riêng cho các bảng 208 đã có trong database, không tạo/migrate schema.
    public sealed class Lab208NotificationContext : DbContext
    {
        static Lab208NotificationContext() { Database.SetInitializer<Lab208NotificationContext>(null); }
        public Lab208NotificationContext(string providerConnectionString) : base(providerConnectionString) { }
        public DbSet<Lab208Device> Devices { get; set; }
        public DbSet<Lab208Config> Configs { get; set; }
        public DbSet<Lab208Reading> Readings { get; set; }
        public DbSet<Lab208Action> Actions { get; set; }
        public DbSet<Lab208Group> Groups { get; set; }
        public DbSet<Lab208Member> Members { get; set; }
        public DbSet<Lab208User> Users { get; set; }
        protected override void OnModelCreating(DbModelBuilder model)
        {
            model.Entity<Lab208Device>().ToTable("dt208_Devices", "dbo").HasKey(x => x.Id);
            model.Entity<Lab208Config>().ToTable("dt208_DeviceConfigs", "dbo").HasKey(x => x.Id);
            model.Entity<Lab208Reading>().ToTable("dt208_Readings", "dbo").HasKey(x => x.Id);
            model.Entity<Lab208Action>().ToTable("dt208_ReadingActions", "dbo").HasKey(x => x.Id);
            model.Entity<Lab208Group>().ToTable("dm_Group", "dbo").HasKey(x => x.Id);
            model.Entity<Lab208Member>().ToTable("dm_GroupUser", "dbo").HasKey(x => x.Id);
            model.Entity<Lab208User>().ToTable("dm_User", "dbo").HasKey(x => x.Id);
            model.Entity<Lab208Config>().Property(x => x.TempMin).HasPrecision(8, 2);
            model.Entity<Lab208Config>().Property(x => x.TempMax).HasPrecision(8, 2);
            model.Entity<Lab208Config>().Property(x => x.HumidityMin).HasPrecision(5, 2);
            model.Entity<Lab208Config>().Property(x => x.HumidityMax).HasPrecision(5, 2);
            model.Entity<Lab208Config>().Property(x => x.EffectiveFrom).HasColumnType("datetime2");
            model.Entity<Lab208Reading>().Property(x => x.Temperature).HasPrecision(8, 2);
            model.Entity<Lab208Reading>().Property(x => x.Humidity).HasPrecision(5, 2);
            model.Entity<Lab208Reading>().Property(x => x.MeasuredAt).HasColumnType("datetime2");
            model.Entity<Lab208Reading>().Property(x => x.ReceivedAt).HasColumnType("datetime2");
            model.Entity<Lab208Action>().Property(x => x.CreatedAt).HasColumnType("datetime2");
        }
    }
    public sealed class Lab208Group
    {
        public int Id { get; set; }
        public string DisplayName { get; set; }
        public string IdDept { get; set; }
    }
    public sealed class Lab208Member
    {
        public int Id { get; set; }
        public int IdGroup { get; set; }
        public string IdUser { get; set; }
    }
    public sealed class Lab208User
    {
        public string Id { get; set; }
    }
    public sealed class Lab208Device
    {
        public int Id { get; set; }
        public string SN { get; set; }
    }
    public sealed class Lab208Config
    {
        public long Id { get; set; }
        public int IdDevice { get; set; }
        public string DisplayName { get; set; }
        public string IdDept { get; set; }
        public string Location { get; set; }
        public string IdManager { get; set; }
        public decimal TempMin { get; set; }
        public decimal TempMax { get; set; }
        public decimal HumidityMin { get; set; }
        public decimal HumidityMax { get; set; }
        public int ExpectedMinutes { get; set; }
        public int DeviceState { get; set; }
        public DateTime EffectiveFrom { get; set; }
    }
    public sealed class Lab208Reading
    {
        public long Id { get; set; }
        public string SN { get; set; }
        public DateTime MeasuredAt { get; set; }
        public DateTime ReceivedAt { get; set; }
        public decimal Temperature { get; set; }
        public decimal Humidity { get; set; }
    }
    public sealed class Lab208Action
    {
        public long Id { get; set; }
        public long ReadingId { get; set; }
        public bool IsClosed { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
