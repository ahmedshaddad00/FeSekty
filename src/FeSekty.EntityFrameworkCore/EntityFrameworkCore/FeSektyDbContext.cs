using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using FeSekty.Complaints;
using FeSekty.Dashboard;
using FeSekty.Notifications;
using FeSekty.Reviews;
using FeSekty.Rides;
using FeSekty.Universities;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.BackgroundJobs.EntityFrameworkCore;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.Modeling;
using Volo.Abp.FeatureManagement.EntityFrameworkCore;
using Volo.Abp.Identity;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.OpenIddict.EntityFrameworkCore;

namespace FeSekty.EntityFrameworkCore;

[ReplaceDbContext(typeof(IIdentityDbContext))]
[ConnectionStringName("Default")]
public class FeSektyDbContext :
    AbpDbContext<FeSektyDbContext>,
    IIdentityDbContext
{
    /* Add DbSet properties for your Aggregate Roots / Entities here. */

    public DbSet<RiderProfile> RiderProfiles { get; set; }
    public DbSet<DriverProfile> DriverProfiles { get; set; }
    public DbSet<DriverApplication> DriverApplications { get; set; }
    public DbSet<RideRoute> RideRoutes { get; set; }
    public DbSet<University> Universities { get; set; }
    public DbSet<Ride> Rides { get; set; }
    public DbSet<RideJoinRequest> RideJoinRequests { get; set; }
    public DbSet<Complaint> Complaints { get; set; }
    public DbSet<Review> Reviews { get; set; }
    public DbSet<Notification> Notifications { get; set; }

    #region Entities from the modules

    /* Notice: We only implemented IIdentityProDbContext 
     * and replaced them for this DbContext. This allows you to perform JOIN
     * queries for the entities of these modules over the repositories easily. You
     * typically don't need that for other modules. But, if you need, you can
     * implement the DbContext interface of the needed module and use ReplaceDbContext
     * attribute just like IIdentityProDbContext .
     *
     * More info: Replacing a DbContext of a module ensures that the related module
     * uses this DbContext on runtime. Otherwise, it will use its own DbContext class.
     */

    // Identity
    public DbSet<IdentityUser> Users { get; set; }
    public DbSet<IdentityRole> Roles { get; set; }
    public DbSet<IdentityClaimType> ClaimTypes { get; set; }
    public DbSet<OrganizationUnit> OrganizationUnits { get; set; }
    public DbSet<IdentitySecurityLog> SecurityLogs { get; set; }
    public DbSet<IdentityLinkUser> LinkUsers { get; set; }
    public DbSet<IdentityUserDelegation> UserDelegations { get; set; }
    public DbSet<IdentitySession> Sessions { get; set; }

    #endregion

    public FeSektyDbContext(DbContextOptions<FeSektyDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        /* Include modules to your migration db context */

        builder.ConfigurePermissionManagement();
        builder.ConfigureSettingManagement();
        builder.ConfigureBackgroundJobs();
        builder.ConfigureAuditLogging();
        builder.ConfigureFeatureManagement();
        builder.ConfigureIdentity();
        builder.ConfigureOpenIddict();
        builder.ConfigureBlobStoring();

        /* Configure your own tables/entities inside here */

        builder.Entity<RiderProfile>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "RiderProfiles", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.University).HasMaxLength(DashboardConsts.MaxNameLength);
            b.Property(x => x.StudentId).HasMaxLength(DashboardConsts.MaxCodeLength);
            b.Property(x => x.Phone).HasMaxLength(DashboardConsts.MaxPhoneLength);
            b.Property(x => x.Location).HasMaxLength(DashboardConsts.MaxNameLength);
            b.Property(x => x.BanReason).HasMaxLength(DashboardConsts.MaxReasonLength);
            b.HasIndex(x => x.UserId);
            b.HasIndex(x => x.Status);
        });

        builder.Entity<DriverProfile>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "DriverProfiles", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.University).HasMaxLength(DashboardConsts.MaxNameLength);
            b.Property(x => x.Phone).HasMaxLength(DashboardConsts.MaxPhoneLength);
            b.Property(x => x.LicenseNumber).IsRequired().HasMaxLength(DashboardConsts.MaxCodeLength);
            b.Property(x => x.VehicleModel).IsRequired().HasMaxLength(DashboardConsts.MaxNameLength);
            b.Property(x => x.PlateNumber).IsRequired().HasMaxLength(DashboardConsts.MaxCodeLength);
            b.Property(x => x.LicenseFile).HasMaxLength(RideConsts.MaxFileReferenceLength);
            b.Property(x => x.CarPhotoFile).HasMaxLength(RideConsts.MaxFileReferenceLength);
            b.Property(x => x.BanReason).HasMaxLength(DashboardConsts.MaxReasonLength);
            b.HasIndex(x => x.UserId);
            b.HasIndex(x => x.Status);
        });

        builder.Entity<DriverApplication>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "DriverApplications", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.FullName).IsRequired().HasMaxLength(DashboardConsts.MaxNameLength);
            b.Property(x => x.UniversityEmail).IsRequired().HasMaxLength(DashboardConsts.MaxEmailLength);
            b.Property(x => x.University).IsRequired().HasMaxLength(DashboardConsts.MaxNameLength);
            b.Property(x => x.Phone).HasMaxLength(DashboardConsts.MaxPhoneLength);
            b.Property(x => x.LicenseNumber).IsRequired().HasMaxLength(DashboardConsts.MaxCodeLength);
            b.Property(x => x.VehicleModel).IsRequired().HasMaxLength(DashboardConsts.MaxNameLength);
            b.Property(x => x.PlateNumber).IsRequired().HasMaxLength(DashboardConsts.MaxCodeLength);
            b.Property(x => x.LicenseFile).HasMaxLength(RideConsts.MaxFileReferenceLength);
            b.Property(x => x.CarPhotoFile).HasMaxLength(RideConsts.MaxFileReferenceLength);
            b.Property(x => x.RejectReason).HasMaxLength(DashboardConsts.MaxReasonLength);
            b.HasIndex(x => x.UserId);
            b.HasIndex(x => x.Status);
        });

        builder.Entity<RideRoute>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "RideRoutes", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(DashboardConsts.MaxNameLength);
            b.HasIndex(x => x.Status);
        });

        builder.Entity<University>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "Universities", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Name).IsRequired().HasMaxLength(DashboardConsts.MaxNameLength);
            b.Property(x => x.Code).IsRequired().HasMaxLength(RideConsts.MaxUniversityCodeLength);
            b.Property(x => x.EmailDomain).IsRequired().HasMaxLength(RideConsts.MaxEmailDomainLength);
            b.HasIndex(x => x.EmailDomain);
        });

        builder.Entity<Ride>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "Rides", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.PickupPoint).IsRequired().HasMaxLength(RideConsts.MaxPlaceLength);
            b.Property(x => x.Destination).IsRequired().HasMaxLength(RideConsts.MaxPlaceLength);
            b.Property(x => x.Currency).IsRequired().HasMaxLength(RideConsts.MaxCurrencyLength);
            b.Property(x => x.TotalTripCost).HasPrecision(18, 2);
            b.Ignore(x => x.SeatsLeft);
            b.HasMany(x => x.Days).WithOne().HasForeignKey(x => x.RideId).IsRequired();
            b.HasIndex(x => new { x.UniversityId, x.Status });
            b.HasIndex(x => x.DriverUserId);
            b.HasIndex(x => x.RouteId);
            b.HasOne<RideRoute>().WithMany().HasForeignKey(x => x.RouteId).IsRequired(false).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<RideDay>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "RideDays", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.HasIndex(x => new { x.RideId, x.Date }).IsUnique();
        });

        builder.Entity<RideJoinRequest>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "RideJoinRequests", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.HasIndex(x => new { x.RideId, x.Status });
            b.HasIndex(x => x.RiderUserId);
        });

        builder.Entity<Complaint>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "Complaints", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Subject).IsRequired().HasMaxLength(ComplaintConsts.MaxSubjectLength);
            b.Property(x => x.Description).HasMaxLength(ComplaintConsts.MaxDescriptionLength);
            b.Property(x => x.ResolutionNote).HasMaxLength(ComplaintConsts.MaxResolutionNoteLength);
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.FromUserId);
        });

        builder.Entity<Review>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "Reviews", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Comment).HasMaxLength(ReviewConsts.MaxCommentLength);
            b.HasIndex(x => x.TargetUserId);
            b.HasIndex(x => x.RideId);
            b.HasIndex(x => x.Stars);
        });

        builder.Entity<Notification>(b =>
        {
            b.ToTable(FeSektyConsts.DbTablePrefix + "Notifications", FeSektyConsts.DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.Title).IsRequired().HasMaxLength(NotificationConsts.MaxTitleLength);
            b.Property(x => x.Message).HasMaxLength(NotificationConsts.MaxMessageLength);
            b.Property(x => x.TargetUrl).HasMaxLength(NotificationConsts.MaxTargetUrlLength);
            b.HasIndex(x => new { x.UserId, x.IsRead });
        });

        ConfigureNumber<Ride>(builder, "RideNumbers", 1001);
        ConfigureNumber<RideJoinRequest>(builder, "RideRequestNumbers", 1001);
        ConfigureNumber<Complaint>(builder, "ComplaintNumbers", 101);
    }

    private void ConfigureNumber<TEntity>(ModelBuilder builder, string sequence, int start) where TEntity : class
    {
        var number = builder.Entity<TEntity>().Property<int>("Number").ValueGeneratedOnAdd();
        number.Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);

        if (Database.IsSqlServer())
        {
            var name = FeSektyConsts.DbTablePrefix + sequence;
            builder.HasSequence<int>(name).StartsAt(start);
            number.HasDefaultValueSql($"NEXT VALUE FOR [{name}]");
        }
        else
        {
            // The SQLite database used by the tests has no sequences.
            number.HasDefaultValue(0);
        }
    }
}
