namespace EmployeeManagement.Models.DTO
{
    public class ProjectDto
    {
        public required int Id { get; set; }
        public required string ProjectName { get; set; }
        public required int ProjectVersion { get; set; }
        public required string ProjectDescription { get; set; }
        public required string ProjectStatus { get; set; }
        public required string ProjectManager { get; set; }

        public static ProjectDto From(Project p) => new()
        {
            Id = p.Id,
            ProjectName = p.ProjectName,
            ProjectVersion = p.ProjectVersion,
            ProjectDescription = p.ProjectDescription,
            ProjectStatus = p.ProjectStatus,
            ProjectManager = p.ProjectManager,
        };
    }
}
