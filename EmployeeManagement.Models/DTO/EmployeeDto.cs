namespace EmployeeManagement.Models.DTO
{
    public class EmployeeDto
    {
        public required int Id { get; set; }
        public required string Name { get; set; }
        public required string Email { get; set; }
        public required string Position { get; set; }
        public required string Department { get; set; }
        public required string Phone { get; set; }
        public required List<ProjectDto> Projects { get; set; }

        public static EmployeeDto From(Employee e) => new()
        {
            Id = e.Id,
            Name = e.Name,
            Email = e.Email,
            Position = e.Position,
            Department = e.Department,
            Phone = e.Phone,
            Projects = e.Projects.OrderBy(p => p.Id).Select(ProjectDto.From).ToList(),
        };
    }
}
