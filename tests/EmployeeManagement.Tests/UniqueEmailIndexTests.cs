using EmployeeManagement.DataAccess.Data;
using EmployeeManagement.DataAccess.Repository;
using EmployeeManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.Tests;

[Collection("sql")]
public sealed class UniqueEmailIndexTests(SqlServerFixture sql)
{
    [Fact]
    public async Task The_unique_index_rejects_a_duplicate_email_ignoring_case_and_Save_reports_it()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(sql.NewDatabaseConnectionString(), o => o.CommandTimeout(300)).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.MigrateAsync(TestContext.Current.CancellationToken);
        var uow = new UnitOfWork(db);
        uow.Employees.AddEmployee(new Employee { Name = "Grace", Email = "grace@example.test" });
        uow.Save();

        uow.Employees.AddEmployee(new Employee { Name = "Other", Email = "GRACE@example.test" });

        Assert.Throws<DuplicateEmailException>(uow.Save);
    }
}
