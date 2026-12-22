using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace EmployeeManagementAPI;

/// <summary>Stable document metadata, so the committed contract does not depend on the host that served it.</summary>
internal sealed class ApiInfoTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "Employee Management API",
            Version = "1.0.0",
            Description = "Employees and projects of the Employee Management demo. All data is invented.",
        };
        document.Servers = [];
        return Task.CompletedTask;
    }
}
