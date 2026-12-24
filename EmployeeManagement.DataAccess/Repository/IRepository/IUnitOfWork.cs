namespace EmployeeManagement.DataAccess.Repository.IRepository
{
    public interface IUnitOfWork
    {
        IEmployeeRepository Employees { get; }
        IProjectRepository Projects { get; }

        /// <summary>Saves all changes in one transaction.</summary>
        /// <exception cref="DuplicateEmailException">Another employee already has the email (unique index).</exception>
        void Save();
    }
}
