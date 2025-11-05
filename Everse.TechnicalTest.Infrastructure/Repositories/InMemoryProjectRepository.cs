using TechnicalTest.Application.Interfaces;
using TechnicalTest.Domain.Entities;
using System.Collections.Concurrent;

namespace TechnicalTest.Infrastructure.Repositories
{
    public class InMemoryProjectRepository : IProjectRepository
    {
        private static readonly ConcurrentDictionary<Guid, Project> _projects = new();

        public Task<Project> CreateAsync(Project project)
        {
            _projects[project.Id] = project;
            return Task.FromResult(project);
        }

        public Task<bool> DeleteAsync(Guid id)
        {
            if (!_projects.TryGetValue(id, out var project))
                return Task.FromResult(false);

            project.IsDeleted = true;
            project.UpdatedAt = DateTime.UtcNow;
            _projects[id] = project;
            return Task.FromResult(true);
        }

        public Task<IEnumerable<Project>> GetAllAsync(string? status, string? ownerId)
        {
            var query = _projects.Values.Where(p => !p.IsDeleted);

            if (!string.IsNullOrEmpty(status))
                query = query.Where(p => p.Status.Equals(status, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrEmpty(ownerId))
                query = query.Where(p => p.OwnerId.Equals(ownerId, StringComparison.OrdinalIgnoreCase));

            return Task.FromResult(query.AsEnumerable());
        }

        public Task<Project?> GetByIdAsync(Guid id)
        {
            _projects.TryGetValue(id, out var project);
            if (project != null && project.IsDeleted)
                return Task.FromResult<Project?>(null);
                
            return Task.FromResult(project);
        }

        public Task<bool> UpdateAsync(Project project)
        {
            if (!_projects.ContainsKey(project.Id))
                return Task.FromResult(false);

            _projects[project.Id] = project;
            return Task.FromResult(true);
        }
    }
}