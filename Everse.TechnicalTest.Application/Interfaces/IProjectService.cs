using TechnicalTest.Application.DTOs;

namespace TechnicalTest.Application.Interfaces
{
    public interface IProjectService
    {
        Task<ProjectDTO?> GetProjectByIdAsync(Guid id);
        Task<IEnumerable<ProjectDTO>> GetAllProjectsAsync(string? status, string? ownerId);
        Task<ProjectDTO> CreateProjectAsync(CreateProjectRequest createRequest);
        Task<bool> UpdateProjectAsync(Guid id, UpdateProjectRequest updateRequest);
        Task<bool> DeleteProjectAsync(Guid id);
        Task<object?> GetProjectStatsAsync(Guid id);
    }
}