namespace EmployeeManagement.DataAccess.Repository
{
    /// <summary>Thrown by <see cref="UnitOfWork.Save"/> when the unique index on Employee.Email rejects a row.</summary>
    public sealed class DuplicateEmailException(Exception inner)
        : Exception("Another employee already has this email.", inner);
}
