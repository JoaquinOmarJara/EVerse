using Moq;
using Xunit;
using FluentAssertions;
using TechnicalTest.Application.Interfaces;
using TechnicalTest.Application.Services;
using TechnicalTest.Domain.Entities;
using TechnicalTest.Application.DTOs;

namespace TechnicalTest.Application.Tests
{
    public class ProjectServiceTests
    {
        private readonly Mock<IProjectRepository> _mockRepo;
        private readonly ProjectService _service;

        public ProjectServiceTests()
        {
            _mockRepo = new Mock<IProjectRepository>();
            _service = new ProjectService(_mockRepo.Object);
        }

        [Fact]
        public async Task GetProjectByIdAsync_ShouldReturnProject_WhenProjectExistsAndNotDeleted()
        {
            // Arrange
            var projectId = Guid.NewGuid();
            var project = new Project { Id = projectId, Name = "Test", IsDeleted = false };
            _mockRepo.Setup(r => r.GetByIdAsync(projectId)).ReturnsAsync(project);

            // Act
            var result = await _service.GetProjectByIdAsync(projectId);

            // Assert
            result.Should().NotBeNull();
            result.Id.Should().Be(projectId);
            result.Name.Should().Be("Test");
        }

        [Fact]
        public async Task GetProjectByIdAsync_ShouldReturnNull_WhenProjectIsDeleted()
        {
            // Arrange
            var projectId = Guid.NewGuid();
            var project = new Project { Id = projectId, Name = "Deleted Project", IsDeleted = true };
            _mockRepo.Setup(r => r.GetByIdAsync(projectId)).ReturnsAsync(project);

            // Act
            var result = await _service.GetProjectByIdAsync(projectId);


            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetAllProjectsAsync_ShouldOnlyReturnNonDeletedProjects()
        {
            // Arrange
            var projects = new List<Project>
            {
                new Project { Id = Guid.NewGuid(), Name = "Active", IsDeleted = false, Status = "active" },
                new Project { Id = Guid.NewGuid(), Name = "Deleted", IsDeleted = true, Status = "active" }
            };

            // Simulate the filtering the repository would perform
            _mockRepo.Setup(r => r.GetAllAsync("active", null))
                     .ReturnsAsync(projects.Where(p => !p.IsDeleted && p.Status == "active"));

            // Act
            var result = await _service.GetAllProjectsAsync("active", null);

            // Assert
            result.Should().HaveCount(1);
            result.First().Name.Should().Be("Active");
        }
        
        [Fact]
        public async Task CreateProjectAsync_ShouldCallRepository_AndReturnMappedDto()
        {
            // Arrange
            var createRequest = new CreateProjectRequest
            {
                Name = "New Project",
                Description = "Test Desc",
                OwnerId = "owner-1",
                Status = "pending"
            };

            // When CreateAsync is called, we capture the 'Project' object passed to it
            // and return that same object (simulating the DB saved it).

            Project? capturedProject = null;
            _mockRepo.Setup(r => r.CreateAsync(It.IsAny<Project>()))
                     .Callback<Project>(p => capturedProject = p)                                                                  
                     .ReturnsAsync((Project p) => p);

            // Act
            var result = await _service.CreateProjectAsync(createRequest);

            // Assert
            // 1. Verify that the repository was called
            _mockRepo.Verify(r => r.CreateAsync(It.IsAny<Project>()), Times.Once());

            // 2. Verify that the result (DTO) matches what was created
            result.Should().NotBeNull();
            result.Name.Should().Be(createRequest.Name);
            result.Description.Should().Be(createRequest.Description);
            result.OwnerId.Should().Be(createRequest.OwnerId);
            result.Status.Should().Be(createRequest.Status);
            result.Id.Should().Be(capturedProject!.Id);

            // 3. Verify that the default properties were assigned
            capturedProject.IsDeleted.Should().BeFalse();
            capturedProject.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        }

        [Fact]
        public async Task UpdateProjectAsync_ShouldReturnTrue_WhenProjectExists()
        {
            // Arrange
            var projectId = Guid.NewGuid();
            var updateRequest = new UpdateProjectRequest
            {
                Name = "Updated Name",
                Description = "Updated Desc",
                OwnerId = "owner-2",
                Status = "active"
            };

            var existingProject = new Project
            {
                Id = projectId,
                Name = "Old Name",
                UpdatedAt = DateTime.UtcNow.AddMinutes(-10) // An older timestamp
            };

            _mockRepo.Setup(r => r.GetByIdAsync(projectId)).ReturnsAsync(existingProject);
            _mockRepo.Setup(r => r.UpdateAsync(It.IsAny<Project>())).ReturnsAsync(true);

            // Act
            var result = await _service.UpdateProjectAsync(projectId, updateRequest);

            // Assert
            result.Should().BeTrue();

            // Verify that UpdateAsync was called with the updated 'Project' object
            _mockRepo.Verify(r => r.UpdateAsync(It.Is<Project>(p =>
                p.Id == projectId &&
                p.Name == "Updated Name" &&
                p.Description == "Updated Desc" &&
                p.OwnerId == "owner-2" &&
                p.Status == "active" &&
                p.UpdatedAt > existingProject.UpdatedAt // Verify that the timestamp was updated
            )), Times.Once());
        }

        [Fact]
        public async Task UpdateProjectAsync_ShouldReturnFalse_WhenProjectDoesNotExist()
        {
            // Arrange
            var projectId = Guid.NewGuid();
            var updateRequest = new UpdateProjectRequest();

            // Simulate that GetByIdAsync finds nothing (returns null)
            _mockRepo.Setup(r => r.GetByIdAsync(projectId)).ReturnsAsync((Project)null);

            // Act
            var result = await _service.UpdateProjectAsync(projectId, updateRequest);

            // Assert
            result.Should().BeFalse();

            // Verify that UpdateAsync was NEVER called if the project was not found
            _mockRepo.Verify(r => r.UpdateAsync(It.IsAny<Project>()), Times.Never());
        }

        [Fact]
        public async Task DeleteProjectAsync_ShouldReturnTrue_WhenSoftDeleteSucceeds()
        {
            // Arrange
            var projectId = Guid.NewGuid();
            _mockRepo.Setup(r => r.DeleteAsync(projectId)).ReturnsAsync(true);

            // Act
            var result = await _service.DeleteProjectAsync(projectId);

            // Assert
            result.Should().BeTrue();
            _mockRepo.Verify(r => r.DeleteAsync(projectId), Times.Once());
        }

        [Fact]
        public async Task GetProjectStatsAsync_ShouldReturnStats_WhenProjectExists()
        {
            // Arrange
            var projectId = Guid.NewGuid();
            var creationDate = DateTime.UtcNow.AddDays(-10).AddHours(-5);
            var lastUpdate = DateTime.UtcNow.AddDays(-1);

            var project = new Project
            {
                Id = projectId,
                CreatedAt = creationDate,
                UpdatedAt = lastUpdate
            };

            _mockRepo.Setup(r => r.GetByIdAsync(projectId)).ReturnsAsync(project);
            
            var expectedStats = new
            {
                DaysActive = 10, // The service should round the days
                LastUpdate = lastUpdate
            };

            // Act
            var result = await _service.GetProjectStatsAsync(projectId);

            // Assert
            result.Should().NotBeNull();
            result.Should().BeEquivalentTo(expectedStats);
        }
    }
}