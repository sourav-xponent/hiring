using JobFlow.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace JobFlow.Web.Data;

public sealed class JobFlowDbContext(DbContextOptions<JobFlowDbContext> options) : DbContext(options)
{
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();
    public DbSet<JobApplication> Applications => Set<JobApplication>();
    public DbSet<AdminUser> Admins => Set<AdminUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Job>().Property(x => x.Title).HasMaxLength(180).IsRequired();
        modelBuilder.Entity<Job>().Property(x => x.Location).HasMaxLength(180).IsRequired();
        modelBuilder.Entity<BlogPost>().HasIndex(x => x.Slug).IsUnique();
        modelBuilder.Entity<BlogPost>().Property(x => x.Slug).HasMaxLength(220).IsRequired();
        modelBuilder.Entity<AdminUser>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<JobApplication>().HasOne(x => x.Job).WithMany(x => x.Applications).HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade);
    }
}
