using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EmployeeManagement.Models
{
    public class Project
    {
        public int Id { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public int ProjectVersion { get; set; }
        public string ProjectDescription { get; set; } = string.Empty;
        public string ProjectStatus { get; set; } = string.Empty;
        public string ProjectManager { get; set; } = string.Empty;
        public ICollection<Employee> Employees { get; set; } = new List<Employee>();

    }

}
