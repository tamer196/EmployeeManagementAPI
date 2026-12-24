using EmployeeManagement.DataAccess.Data;
using EmployeeManagement.DataAccess.Repository.IRepository;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagement.DataAccess.Repository
{
    public class UnitOfWork : IUnitOfWork
    {
        // SQL Server error numbers for a unique index (2601) and a unique constraint (2627) violation.
        private const int UniqueIndexViolation = 2601;
        private const int UniqueConstraintViolation = 2627;

        private readonly ApplicationDbContext _db;

        public UnitOfWork(ApplicationDbContext db)
        {
            _db = db;
            Employees = new EmployeeRepository(_db);
            Projects = new ProjectRepository(_db);
        }

        public IEmployeeRepository Employees { get; private set; }
        public IProjectRepository Projects { get; private set; }

        public void Save()
        {
            try
            {
                _db.SaveChanges();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
            {
                throw new DuplicateEmailException(ex);
            }
        }
    }
}
