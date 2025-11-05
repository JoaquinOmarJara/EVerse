using TechnicalTest.Application.DTOs;
using TechnicalTest.Application.Interfaces;
using TechnicalTest.Domain.Entities;

namespace TechnicalTest.Application.Services
{
    public class ProjectService : IProjectService
    {
        private readonly IProjectRepository _projectRepository;

        public ProjectService(IProjectRepository projectRepository)
        {
            _projectRepository = projectRepository;
        }

        public async Task<ProjectDTO?> GetProjectByIdAsync(Guid id)
        {
            var project = await _projectRepository.GetByIdAsync(id);
            if (project == null || project.IsDeleted) return null;
            return MapToDto(project);
        }

        public async Task<IEnumerable<ProjectDTO>> GetAllProjectsAsync(string? status, string? ownerId)
        {
            var projects = await _projectRepository.GetAllAsync(status, ownerId);
            return projects.Select(MapToDto);
        }

        public async Task<ProjectDTO> CreateProjectAsync(CreateProjectRequest createRequest)
        {
            var project = new Project
            {
                Id = Guid.NewGuid(),
                Name = createRequest.Name,
                Description = createRequest.Description,
                OwnerId = createRequest.OwnerId,
                Status = createRequest.Status,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            var createdProject = await _projectRepository.CreateAsync(project);
            return MapToDto(createdProject);
        }

        public async Task<bool> UpdateProjectAsync(Guid id, UpdateProjectRequest updateRequest)
        {
            var project = await _projectRepository.GetByIdAsync(id);
            if (project == null || project.IsDeleted) return false;

            project.Name = updateRequest.Name;
            project.Description = updateRequest.Description;
            project.OwnerId = updateRequest.OwnerId;
            project.Status = updateRequest.Status;
            project.UpdatedAt = DateTime.UtcNow;

            return await _projectRepository.UpdateAsync(project);
        }

        public async Task<bool> DeleteProjectAsync(Guid id)
        {
            return await _projectRepository.DeleteAsync(id);
        }

        public async Task<object?> GetProjectStatsAsync(Guid id)
        {
            var project = await _projectRepository.GetByIdAsync(id);
            if (project == null) return null;

            return new
            {
                DaysActive = (DateTime.UtcNow - project.CreatedAt).Days,
                LastUpdate = project.UpdatedAt
            };
        }

        private ProjectDTO MapToDto(Project project)
        {
            return new ProjectDTO
            {
                Id = project.Id,
                Name = project.Name,
                Description = project.Description,
                OwnerId = project.OwnerId,
                Status = project.Status
            };
        }
    }
}