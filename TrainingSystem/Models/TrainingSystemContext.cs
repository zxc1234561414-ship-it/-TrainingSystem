using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace TrainingSystem.Models;

public partial class TrainingSystemContext : DbContext
{
    public TrainingSystemContext()
    {
    }

    public TrainingSystemContext(DbContextOptions<TrainingSystemContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AccountLevel> AccountLevels { get; set; }

    public virtual DbSet<Department> Departments { get; set; }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<TrainingCourse> TrainingCourses { get; set; }

    public virtual DbSet<TrainingCourseDepartment> TrainingCourseDepartments { get; set; }

    public virtual DbSet<TrainingRecord> TrainingRecords { get; set; }

    public virtual DbSet<TrainingRegistration> TrainingRegistrations { get; set; }

    //這裡先註解會和docker搶連線設定
//    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
//#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
//        => optionsBuilder.UseSqlServer("Data Source=.\\SQLEXPRESS;Integrated Security=True;Database=TrainingSystem;TrustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AccountLevel>(entity =>
        {
            entity.HasKey(e => e.AccountLevelId).HasName("PK__AccountL__CF031C0152A430C8");

            entity.ToTable("AccountLevel");

            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LevelName).HasMaxLength(50);
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.DepartmentId).HasName("PK__Departme__B2079BED8021C1A6");

            entity.ToTable("Department");

            entity.Property(e => e.DepartmentName).HasMaxLength(50);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.EmployeeId).HasName("PK__Employee__7AD04F1133116DE1");

            entity.ToTable("Employee");

            entity.HasIndex(e => e.EmployeeNo, "UQ_Employee_EmployeeNo").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.EmployeeName).HasMaxLength(50);
            entity.Property(e => e.EmployeeNo).HasMaxLength(20);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);

            entity.HasOne(d => d.AccountLevel).WithMany(p => p.Employees)
                .HasForeignKey(d => d.AccountLevelId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Employee_AccountLevel");

            entity.HasOne(d => d.Department).WithMany(p => p.Employees)
                .HasForeignKey(d => d.DepartmentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Employee_Department");
        });

        modelBuilder.Entity<TrainingCourse>(entity =>
        {
            entity.HasKey(e => e.CourseId).HasName("PK__Training__C92D71A783C28D1A");

            entity.ToTable("TrainingCourse");

            entity.Property(e => e.CourseName).HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Location).HasMaxLength(100);
        });

        modelBuilder.Entity<TrainingCourseDepartment>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.ToTable("TrainingCourseDepartment");

            entity.HasIndex(
                e => new { e.CourseId, e.SsoDepartmentId },
                "UQ_TrainingCourseDepartment");

            entity.HasOne<TrainingCourse>()
                .WithMany()
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<TrainingRecord>(entity =>
        {
            entity.HasKey(e => e.RecordId).HasName("PK__Training__FBDF78E946A113D4");

            entity.ToTable("TrainingRecord");

            entity.HasIndex(e => new { e.EmployeeId, e.CourseId }, "UQ_TrainingRecord_Employee_Course").IsUnique();

            entity.Property(e => e.AttendanceStatus)
                .HasMaxLength(20)
                .HasDefaultValue("出席");
            entity.Property(e => e.CheckInTime).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.RecognizedHours).HasColumnType("decimal(4, 2)");

            entity.HasOne(d => d.Course).WithMany(p => p.TrainingRecords)
                .HasForeignKey(d => d.CourseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TrainingRecord_Course");

            entity.HasOne(d => d.Employee).WithMany(p => p.TrainingRecords)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TrainingRecord_Employee");
        });

        modelBuilder.Entity<TrainingRegistration>(entity =>
        {
            entity.HasKey(e => e.RegistrationId).HasName("PK__Training__6EF58810D44B3149");

            entity.ToTable("TrainingRegistration");

            entity.HasIndex(e => new { e.EmployeeId, e.CourseId }, "UQ_TrainingRegistration_Employee_Course").IsUnique();

            entity.Property(e => e.RegisteredAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("已報名");

            entity.HasOne(d => d.Course).WithMany(p => p.TrainingRegistrations)
                .HasForeignKey(d => d.CourseId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TrainingRegistration_Course");

            entity.HasOne(d => d.Employee).WithMany(p => p.TrainingRegistrations)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TrainingRegistration_Employee");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
