using EmployeeManagement.DataAccess.Configurations;
using EmployeeManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.DataAccess.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {

        }

        public DbSet<Employee> Employee => Set<Employee>();
        public DbSet<Project> Project => Set<Project>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Apply configurations for Employee and Project
            modelBuilder.ApplyConfiguration(new EmployeeConfiguration());
            modelBuilder.ApplyConfiguration(new ProjectConfiguration());

            base.OnModelCreating(modelBuilder);
        }
    }
}
