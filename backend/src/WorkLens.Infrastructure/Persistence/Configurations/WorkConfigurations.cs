#pragma warning disable MA0048 // One small mapping per daily-work entity.
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WorkLens.Domain.Common;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Configurations;

internal static class WorkMapping
{
    public static void Common<T>(this EntityTypeBuilder<T> builder, string table)
        where T : AuditableEntityBase
    {
        builder.ToTable(table);
        builder.HasKey(entity => entity.Id);
        builder.Property(entity => entity.Id).ValueGeneratedNever();
        builder.Property(entity => entity.CreatedUtc).HasPrecision(3);
        builder.Property(entity => entity.UpdatedUtc).HasPrecision(3);
        builder.Property(entity => entity.DeletedUtc).HasPrecision(3);
        builder.Property(entity => entity.RowVersion).IsConcurrencyStamp();
    }
}

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.Common("Notifications");
        builder.Property(entry => entry.Title).HasMaxLength(200);
        builder.Property(entry => entry.Link).HasMaxLength(200);
        builder.HasIndex(entry => new { entry.EmployeeId, entry.ReadUtc });
        builder.HasIndex(entry => entry.EmailedUtc);
    }
}

internal sealed class WorkTaskConfiguration : IEntityTypeConfiguration<WorkTask>
{
    public void Configure(EntityTypeBuilder<WorkTask> builder)
    {
        builder.Common("Tasks");
        builder.Property(task => task.Key).HasMaxLength(20);
        builder.Property(task => task.Title).HasMaxLength(200);
        builder.Property(task => task.Description).HasColumnType("text");
        builder.Property(task => task.Priority).HasMaxLength(10);
        builder.Property(task => task.Status).HasMaxLength(20);
        builder.Property(task => task.StatusBeforeBlock).HasMaxLength(20);
        builder.Property(task => task.EstimateHours).HasPrecision(6, 2);
        builder.HasIndex(task => task.Key).IsUnique();
        builder.HasIndex(task => new { task.ProjectId, task.Status });
        builder.HasIndex(task => task.AssigneeId);
    }
}

internal sealed class TaskCommentConfiguration : IEntityTypeConfiguration<TaskComment>
{
    public void Configure(EntityTypeBuilder<TaskComment> builder)
    {
        builder.Common("TaskComments");
        builder.Property(comment => comment.Text).HasMaxLength(2000);
        builder.HasIndex(comment => comment.TaskId);
    }
}

internal sealed class WorkLogConfiguration : IEntityTypeConfiguration<WorkLog>
{
    public void Configure(EntityTypeBuilder<WorkLog> builder)
    {
        builder.Common("WorkLogs");
        builder.Property(log => log.Note).HasMaxLength(1000);
        builder.Property(log => log.HolidayReason).HasMaxLength(500);
        builder.HasIndex(log => new { log.EmployeeId, log.WorkDate });
        builder.HasIndex(log => log.TaskId);
        builder.HasIndex(log => log.EventId);
    }
}

internal sealed class BlockerConfiguration : IEntityTypeConfiguration<Blocker>
{
    public void Configure(EntityTypeBuilder<Blocker> builder)
    {
        builder.Common("Blockers");
        builder.Property(blocker => blocker.Description).HasMaxLength(2000);
        builder.Property(blocker => blocker.Resolution).HasMaxLength(2000);
        builder.Property(blocker => blocker.Status).HasMaxLength(10);
        builder.Property(blocker => blocker.Severity).HasMaxLength(10);
        builder.HasIndex(blocker => blocker.TaskId);
    }
}

internal sealed class EmployeePhotoConfiguration : IEntityTypeConfiguration<EmployeePhoto>
{
    public void Configure(EntityTypeBuilder<EmployeePhoto> builder)
    {
        builder.Common("EmployeePhotos");
        builder.Property(photo => photo.Image).HasColumnType("mediumblob");
        builder.HasIndex(photo => photo.EmployeeId);
    }
}

internal sealed class LeaveRequestConfiguration : IEntityTypeConfiguration<LeaveRequest>
{
    public void Configure(EntityTypeBuilder<LeaveRequest> builder)
    {
        builder.Common("LeaveRequests");
        builder.Property(entry => entry.Days).HasPrecision(5, 1);
        builder.Property(entry => entry.Status).HasMaxLength(10);
        builder.Property(entry => entry.Reason).HasMaxLength(500);
        builder.Property(entry => entry.Comment).HasMaxLength(500);
        builder.HasIndex(entry => new { entry.EmployeeId, entry.FromDate });
    }
}

internal sealed class CompOffCreditConfiguration : IEntityTypeConfiguration<CompOffCredit>
{
    public void Configure(EntityTypeBuilder<CompOffCredit> builder)
    {
        builder.Common("CompOffCredits");
        builder.Property(entry => entry.Days).HasPrecision(3, 1);
        builder.Property(entry => entry.Status).HasMaxLength(10);
        builder.Property(entry => entry.Reason).HasMaxLength(500);
        builder.HasIndex(entry => entry.EmployeeId);
    }
}

internal sealed class TimesheetConfiguration : IEntityTypeConfiguration<Timesheet>
{
    public void Configure(EntityTypeBuilder<Timesheet> builder)
    {
        builder.Common("Timesheets");
        builder.Property(sheet => sheet.Status).HasMaxLength(10);
        builder.Property(sheet => sheet.Comment).HasMaxLength(500);
        builder.HasIndex(sheet => new { sheet.EmployeeId, sheet.WeekStart }).IsUnique();
    }
}

internal sealed class CompanyEventConfiguration : IEntityTypeConfiguration<CompanyEvent>
{
    public void Configure(EntityTypeBuilder<CompanyEvent> builder)
    {
        builder.Common("CompanyEvents");
        builder.Property(entry => entry.Title).HasMaxLength(150);
        builder.Property(entry => entry.Description).HasMaxLength(2000);
        builder.Property(entry => entry.Location).HasMaxLength(200);
        builder.Property(entry => entry.EventType).HasMaxLength(20);
        builder.Property(entry => entry.Status).HasMaxLength(10);
    }
}

internal sealed class EventRegistrationConfiguration : IEntityTypeConfiguration<EventRegistration>
{
    public void Configure(EntityTypeBuilder<EventRegistration> builder)
    {
        builder.Common("EventRegistrations");
        builder.HasIndex(entry => new { entry.EventId, entry.EmployeeId });
    }
}

internal sealed class EmailMessageConfiguration : IEntityTypeConfiguration<EmailMessage>
{
    public void Configure(EntityTypeBuilder<EmailMessage> builder)
    {
        builder.ToTable("EmailMessages");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.ToAddress).HasMaxLength(254);
        builder.Property(entry => entry.Subject).HasMaxLength(250);
        builder.Property(entry => entry.Body).HasColumnType("text");
        builder.Property(entry => entry.LastError).HasMaxLength(500);
        builder.HasIndex(entry => new { entry.SentUtc, entry.NextAttemptUtc });
    }
}

internal sealed class PasswordResetTokenConfiguration : IEntityTypeConfiguration<PasswordResetToken>
{
    public void Configure(EntityTypeBuilder<PasswordResetToken> builder)
    {
        builder.ToTable("PasswordResetTokens");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.TokenHash).HasMaxLength(128);
        builder.HasIndex(entry => entry.TokenHash).IsUnique();
        builder.HasIndex(entry => entry.EmployeeId);
    }
}

internal sealed class PreviousPasswordConfiguration : IEntityTypeConfiguration<PreviousPassword>
{
    public void Configure(EntityTypeBuilder<PreviousPassword> builder)
    {
        builder.ToTable("PreviousPasswords");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.PasswordHash).HasMaxLength(512);
        builder.HasIndex(entry => entry.EmployeeId);
    }
}

internal sealed class TimesheetCorrectionConfiguration : IEntityTypeConfiguration<TimesheetCorrection>
{
    public void Configure(EntityTypeBuilder<TimesheetCorrection> builder)
    {
        builder.Common("TimesheetCorrections");
        builder.Property(entry => entry.Reason).HasMaxLength(500);
        builder.Property(entry => entry.Changes).HasMaxLength(1000);
        builder.Property(entry => entry.Comment).HasMaxLength(500);
        builder.Property(entry => entry.Status).HasMaxLength(10);
        builder.HasIndex(entry => entry.TimesheetId);
        builder.HasIndex(entry => entry.RequestedById);
    }
}
