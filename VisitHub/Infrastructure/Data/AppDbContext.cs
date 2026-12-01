using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using VisitHub.Infrastructure.Data.Entities;

namespace VisitHub.Infrastructure.Data;

public partial class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ApprovalLine> ApprovalLines { get; set; }

    public virtual DbSet<EmailOutbox> EmailOutboxes { get; set; }

    public virtual DbSet<EmailVerification> EmailVerifications { get; set; }

    public virtual DbSet<Grade> Grades { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserAuthProvider> UserAuthProviders { get; set; }

    public virtual DbSet<UserSession> UserSessions { get; set; }

    public virtual DbSet<VisitApproval> VisitApprovals { get; set; }

    public virtual DbSet<VisitReserve> VisitReserves { get; set; }

    public virtual DbSet<VisitReserveVisitor> VisitReserveVisitors { get; set; }

    public virtual DbSet<Visitor> Visitors { get; set; }

    public virtual DbSet<VisitorType> VisitorTypes { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ApprovalLine>(entity =>
        {
            entity.ToTable("ApprovalLine");

            entity.HasIndex(e => e.StepOrder, "UQ_ApprovalLine_StepOrder").IsUnique();

            entity.Property(e => e.ApprovalLineId).HasColumnName("ApprovalLineID");
            entity.Property(e => e.InsertDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_ApprovalLine_InsertDate");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_ApprovalLine_IsActive");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithMany(p => p.ApprovalLines)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ApprovalLine_User");
        });

        modelBuilder.Entity<EmailOutbox>(entity =>
        {
            entity.ToTable("EmailOutbox");

            entity.Property(e => e.EmailOutboxId).HasColumnName("EmailOutboxID");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_EmailOutbox_CreatedAt");
            entity.Property(e => e.ErrorMessage).HasMaxLength(500);
            entity.Property(e => e.ResendMessageId).HasMaxLength(100);
            entity.Property(e => e.RetryCount).HasDefaultValue(0, "DF_EmailOutbox_RetryCount");
            entity.Property(e => e.SentAt).HasPrecision(0);
            entity.Property(e => e.StatusCode)
                .HasMaxLength(20)
                .HasDefaultValue("QUEUED", "DF_EmailOutbox_StatusCode");
            entity.Property(e => e.Subject).HasMaxLength(200);
            entity.Property(e => e.TemplateCode).HasMaxLength(50);
            entity.Property(e => e.ToEmail).HasMaxLength(255);
        });

        modelBuilder.Entity<EmailVerification>(entity =>
        {
            entity.ToTable("EmailVerification");

            entity.HasIndex(e => new { e.Email, e.PurposeCode, e.ExpiresAt }, "IX_EmailVerification_Email_Purpose").HasFilter("([UsedAt] IS NULL)");

            entity.Property(e => e.EmailVerificationId).HasColumnName("EmailVerificationID");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.ExpiresAt).HasPrecision(0);
            entity.Property(e => e.PurposeCode).HasMaxLength(30);
            entity.Property(e => e.TokenHash).HasMaxLength(255);
            entity.Property(e => e.UsedAt).HasPrecision(0);
            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.VisitReserveId).HasColumnName("VisitReserveID");

            entity.HasOne(d => d.User).WithMany(p => p.EmailVerifications)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_EmailVerification_User");

            entity.HasOne(d => d.VisitReserve).WithMany(p => p.EmailVerifications)
                .HasForeignKey(d => d.VisitReserveId)
                .HasConstraintName("FK_EmailVerification_VisitReserve");
        });

        modelBuilder.Entity<Grade>(entity =>
        {
            entity.ToTable("Grade");

            entity.HasIndex(e => e.GradeCode, "UQ_Grade_GradeCode").IsUnique();

            entity.Property(e => e.GradeId)
                .ValueGeneratedNever()
                .HasColumnName("GradeID");
            entity.Property(e => e.GradeCode).HasMaxLength(20);
            entity.Property(e => e.GradeName).HasMaxLength(30);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("User");

            entity.HasIndex(e => e.Email, "UX_User_Email")
                .IsUnique()
                .HasFilter("([Email] IS NOT NULL)");

            entity.HasIndex(e => e.LoginId, "UX_User_LoginID")
                .IsUnique()
                .HasFilter("([LoginID] IS NOT NULL)");

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.GradeId).HasColumnName("GradeID");
            entity.Property(e => e.InsertDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_User_InsertDate");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_User_IsActive");
            entity.Property(e => e.LastLoginAt).HasPrecision(0);
            entity.Property(e => e.LastLoginIp)
                .HasMaxLength(45)
                .HasColumnName("LastLoginIP");
            entity.Property(e => e.LoginId)
                .HasMaxLength(50)
                .HasColumnName("LoginID");
            entity.Property(e => e.Mobile).HasMaxLength(20);
            entity.Property(e => e.Name).HasMaxLength(30);
            entity.Property(e => e.PasswordChangeDate).HasPrecision(0);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.UpdateDate).HasPrecision(0);
            entity.Property(e => e.UpdateIp)
                .HasMaxLength(45)
                .HasColumnName("UpdateIP");

            entity.HasOne(d => d.Grade).WithMany(p => p.Users)
                .HasForeignKey(d => d.GradeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_User_Grade");
        });

        modelBuilder.Entity<UserAuthProvider>(entity =>
        {
            entity.ToTable("UserAuthProvider");

            entity.HasIndex(e => new { e.ProviderCode, e.ProviderSubject }, "UQ_UserAuthProvider_Provider_Subject").IsUnique();

            entity.HasIndex(e => new { e.UserId, e.ProviderCode }, "UX_UserAuthProvider_User_Provider").IsUnique();

            entity.Property(e => e.UserAuthProviderId).HasColumnName("UserAuthProviderID");
            entity.Property(e => e.LinkedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_UserAuthProvider_LinkedAt");
            entity.Property(e => e.ProviderCode).HasMaxLength(20);
            entity.Property(e => e.ProviderEmail).HasMaxLength(255);
            entity.Property(e => e.ProviderSubject).HasMaxLength(255);
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithMany(p => p.UserAuthProviders)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_UserAuthProvider_User");
        });

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.HasKey(e => e.SessionId);

            entity.ToTable("UserSession");

            entity.HasIndex(e => new { e.UserId, e.ExpiresAt }, "IX_UserSession_User_Active").HasFilter("([RevokedAt] IS NULL)");

            entity.Property(e => e.SessionId)
                .HasDefaultValueSql("(newsequentialid())", "DF_UserSession_SessionID")
                .HasColumnName("SessionID");
            entity.Property(e => e.DeviceInfo).HasMaxLength(200);
            entity.Property(e => e.ExpiresAt).HasPrecision(0);
            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.IssuedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_UserSession_IssuedAt");
            entity.Property(e => e.RefreshTokenHash).HasMaxLength(255);
            entity.Property(e => e.RevokeReason).HasMaxLength(50);
            entity.Property(e => e.RevokedAt).HasPrecision(0);
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithMany(p => p.UserSessions)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK_UserSession_User");
        });

        modelBuilder.Entity<VisitApproval>(entity =>
        {
            entity.ToTable("VisitApproval");

            entity.HasIndex(e => new { e.VisitReserveId, e.StepOrder }, "IX_VisitApproval_Reserve_Pending").HasFilter("([DecisionCode]=N'PENDING')");

            entity.HasIndex(e => new { e.VisitReserveId, e.StepOrder }, "UQ_VisitApproval_Reserve_Step").IsUnique();

            entity.Property(e => e.VisitApprovalId).HasColumnName("VisitApprovalID");
            entity.Property(e => e.ApproverUserId).HasColumnName("ApproverUserID");
            entity.Property(e => e.Comment).HasMaxLength(500);
            entity.Property(e => e.DecidedAt).HasPrecision(0);
            entity.Property(e => e.DecisionCode)
                .HasMaxLength(20)
                .HasDefaultValue("PENDING", "DF_VisitApproval_DecisionCode");
            entity.Property(e => e.VisitReserveId).HasColumnName("VisitReserveID");

            entity.HasOne(d => d.ApproverUser).WithMany(p => p.VisitApprovals)
                .HasForeignKey(d => d.ApproverUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_VisitApproval_Approver");

            entity.HasOne(d => d.VisitReserve).WithMany(p => p.VisitApprovals)
                .HasForeignKey(d => d.VisitReserveId)
                .HasConstraintName("FK_VisitApproval_Reserve");
        });

        modelBuilder.Entity<VisitReserve>(entity =>
        {
            entity.ToTable("VisitReserve");

            entity.HasIndex(e => e.ApplicantUserId, "IX_VisitReserve_ApplicantUserID").HasFilter("([ApplicantUserID] IS NOT NULL)");

            entity.HasIndex(e => e.GuestEmail, "IX_VisitReserve_GuestEmail").HasFilter("([GuestEmail] IS NOT NULL)");

            entity.HasIndex(e => e.StatusCode, "IX_VisitReserve_StatusCode");

            entity.HasIndex(e => new { e.StartVisitDate, e.EndVisitDate }, "IX_VisitReserve_VisitPeriod");

            entity.Property(e => e.VisitReserveId).HasColumnName("VisitReserveID");
            entity.Property(e => e.ApplicantUserId).HasColumnName("ApplicantUserID");
            entity.Property(e => e.ApprovedAt).HasPrecision(0);
            entity.Property(e => e.CompletedAt).HasPrecision(0);
            entity.Property(e => e.EndVisitDate).HasPrecision(0);
            entity.Property(e => e.GuestAccessTokenHash).HasMaxLength(255);
            entity.Property(e => e.GuestEmail).HasMaxLength(255);
            entity.Property(e => e.GuestMobile).HasMaxLength(20);
            entity.Property(e => e.GuestName).HasMaxLength(30);
            entity.Property(e => e.GuestTokenExpiresAt).HasPrecision(0);
            entity.Property(e => e.InsertDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_VisitReserve_InsertDate");
            entity.Property(e => e.Purpose).HasMaxLength(200);
            entity.Property(e => e.RejectReason).HasMaxLength(500);
            entity.Property(e => e.RejectedAt).HasPrecision(0);
            entity.Property(e => e.RejectedByUserId).HasColumnName("RejectedByUserID");
            entity.Property(e => e.StartVisitDate).HasPrecision(0);
            entity.Property(e => e.StatusCode)
                .HasMaxLength(20)
                .HasDefaultValue("PENDING", "DF_VisitReserve_StatusCode");
            entity.Property(e => e.UpdateDate).HasPrecision(0);
            entity.Property(e => e.UpdateIp)
                .HasMaxLength(45)
                .HasColumnName("UpdateIP");
            entity.Property(e => e.VisitLocation).HasMaxLength(100);

            entity.HasOne(d => d.ApplicantUser).WithMany(p => p.VisitReserveApplicantUsers)
                .HasForeignKey(d => d.ApplicantUserId)
                .HasConstraintName("FK_VisitReserve_ApplicantUser");

            entity.HasOne(d => d.RejectedByUser).WithMany(p => p.VisitReserveRejectedByUsers)
                .HasForeignKey(d => d.RejectedByUserId)
                .HasConstraintName("FK_VisitReserve_RejectedByUser");
        });

        modelBuilder.Entity<VisitReserveVisitor>(entity =>
        {
            entity.ToTable("VisitReserveVisitor");

            entity.HasIndex(e => new { e.VisitReserveId, e.VisitorId }, "UQ_VisitReserveVisitor_Reserve_Visitor").IsUnique();

            entity.Property(e => e.VisitReserveVisitorId).HasColumnName("VisitReserveVisitorID");
            entity.Property(e => e.VisitReserveId).HasColumnName("VisitReserveID");
            entity.Property(e => e.VisitorId).HasColumnName("VisitorID");
            entity.Property(e => e.VisitorTypeId).HasColumnName("VisitorTypeID");

            entity.HasOne(d => d.VisitReserve).WithMany(p => p.VisitReserveVisitors)
                .HasForeignKey(d => d.VisitReserveId)
                .HasConstraintName("FK_VisitReserveVisitor_Reserve");

            entity.HasOne(d => d.Visitor).WithMany(p => p.VisitReserveVisitors)
                .HasForeignKey(d => d.VisitorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_VisitReserveVisitor_Visitor");

            entity.HasOne(d => d.VisitorType).WithMany(p => p.VisitReserveVisitors)
                .HasForeignKey(d => d.VisitorTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_VisitReserveVisitor_VisitorType");
        });

        modelBuilder.Entity<Visitor>(entity =>
        {
            entity.ToTable("Visitor");

            entity.HasIndex(e => e.UserId, "UX_Visitor_UserID")
                .IsUnique()
                .HasFilter("([UserID] IS NOT NULL)");

            entity.Property(e => e.VisitorId).HasColumnName("VisitorID");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.InsertDate)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())", "DF_Visitor_InsertDate");
            entity.Property(e => e.Mobile).HasMaxLength(20);
            entity.Property(e => e.Name).HasMaxLength(30);
            entity.Property(e => e.UpdateDate).HasPrecision(0);
            entity.Property(e => e.UpdateIp)
                .HasMaxLength(45)
                .HasColumnName("UpdateIP");
            entity.Property(e => e.UserId).HasColumnName("UserID");

            entity.HasOne(d => d.User).WithOne(p => p.Visitor)
                .HasForeignKey<Visitor>(d => d.UserId)
                .HasConstraintName("FK_Visitor_User");
        });

        modelBuilder.Entity<VisitorType>(entity =>
        {
            entity.ToTable("VisitorType");

            entity.Property(e => e.VisitorTypeId).HasColumnName("VisitorTypeID");
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_VisitorType_IsActive");
            entity.Property(e => e.VisitorTypeName).HasMaxLength(30);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
