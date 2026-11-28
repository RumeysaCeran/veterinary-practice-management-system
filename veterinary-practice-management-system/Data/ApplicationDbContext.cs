using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinaryPracticeManagementSystem.Models;

namespace VeterinaryPracticeManagementSystem.Data;

/// <summary>
/// Uygulamanın Entity Framework Core veritabanı bağlamı.
/// ASP.NET Core Identity tabloları ile klinik, hekim, evcil hayvan ve randevu varlıklarını yönetir.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<ServiceType> ServiceTypes => Set<ServiceType>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ExaminationNote> ExaminationNotes => Set<ExaminationNote>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ClinicWorkingHour>(entity =>
        {
            entity.HasIndex(w => new { w.ClinicId, w.DayOfWeek }).IsUnique();
            entity.HasOne(w => w.Clinic)
                .WithMany(c => c.WorkingHours)
                .HasForeignKey(w => w.ClinicId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ServiceType>(entity =>
        {
            entity.Property(s => s.Price).HasPrecision(18, 2);
            entity.HasOne(s => s.Clinic)
                .WithMany(c => c.ServiceTypes)
                .HasForeignKey(s => s.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Specialty>(entity =>
        {
            entity.HasIndex(s => s.Name).IsUnique();
        });

        builder.Entity<Veterinarian>(entity =>
        {
            entity.HasOne(v => v.Clinic)
                .WithMany(c => c.Veterinarians)
                .HasForeignKey(v => v.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(v => v.User)
                .WithOne()
                .HasForeignKey<Veterinarian>(v => v.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasIndex(v => v.UserId).IsUnique();

            entity.HasMany(v => v.Specialties)
                .WithMany(s => s.Veterinarians)
                .UsingEntity(j => j.ToTable("VeterinarianSpecialties"));

            entity.HasMany(v => v.ServiceTypes)
                .WithMany(s => s.Veterinarians)
                .UsingEntity(j => j.ToTable("VeterinarianServiceTypes"));
        });

        builder.Entity<VeterinarianAvailability>(entity =>
        {
            entity.HasIndex(a => new { a.VeterinarianId, a.DayOfWeek });
            entity.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Pet>(entity =>
        {
            entity.Property(p => p.Weight).HasPrecision(8, 2);
            entity.HasIndex(p => p.OwnerId);
            entity.HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Vaccination>(entity =>
        {
            entity.HasIndex(v => new { v.PetId, v.NextDueDate });
            entity.HasOne(v => v.Pet)
                .WithMany(p => p.Vaccinations)
                .HasForeignKey(v => v.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(v => v.Veterinarian)
                .WithMany()
                .HasForeignKey(v => v.VeterinarianId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.Price).HasPrecision(18, 2);
            // Randevular kliniğin yerel saat diliminde tutulur.
            entity.Property(a => a.StartTime).HasColumnType("timestamp without time zone");
            entity.Property(a => a.EndTime).HasColumnType("timestamp without time zone");

            entity.HasIndex(a => new { a.VeterinarianId, a.StartTime, a.EndTime });

            entity.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.ServiceType)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ExaminationNote>(entity =>
        {
            entity.Property(e => e.MeasuredWeight).HasPrecision(8, 2);
            entity.HasIndex(e => e.AppointmentId).IsUnique();
            entity.HasOne(e => e.Appointment)
                .WithOne(a => a.ExaminationNote)
                .HasForeignKey<ExaminationNote>(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
