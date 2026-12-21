namespace EmployeeManagement.Models.DTO
{
    public class ProjectDto
    {
        public int Id { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public int ProjectVersion { get; set; }
        public string ProjectDescription { get; set; } = string.Empty;
        public string ProjectStatus { get; set; } = string.Empty;
        public string ProjectManager { get; set; } = string.Empty;
    }

}
