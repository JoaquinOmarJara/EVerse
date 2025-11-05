using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Amazon.DynamoDBv2.DocumentModel;
using Microsoft.Extensions.Configuration;
using TechnicalTest.Application.Interfaces;
using TechnicalTest.Domain.Entities;

namespace TechnicalTest.Infrastructure.Repositories
{
    public class DynamoDbProjectRepository : IProjectRepository
    {
        private readonly DynamoDBContext _context;

        private readonly string _tableName;

        private static readonly DynamoDBContextConfig _contextConfig = new DynamoDBContextConfig
        {
            ConsistentRead = true,
            IgnoreNullValues = true
        };

        public DynamoDbProjectRepository(IAmazonDynamoDB dynamoDbClient, IConfiguration configuration)
        {
            var builder = new DynamoDBContextBuilder();
            builder.WithDynamoDBClient(() => dynamoDbClient);
            builder.ConfigureContext(cfg =>
            {
                cfg.ConsistentRead = _contextConfig.ConsistentRead;
                cfg.IgnoreNullValues = _contextConfig.IgnoreNullValues;
            });

            _context = builder.Build();

            _tableName = configuration["Database:TableName"] 
                         ?? throw new ArgumentNullException("Database:TableName is not configured.");
        }

        public async Task<Project> CreateAsync(Project project)
        {
            await _context.SaveAsync(project, new SaveConfig
            {
                OverrideTableName = _tableName
            });
            return project;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var project = await GetByIdAsync(id); 
            if (project == null || project.IsDeleted) return false;

            project.IsDeleted = true;
            project.UpdatedAt = DateTime.UtcNow;

            await _context.SaveAsync(project, new SaveConfig
            {
                OverrideTableName = _tableName
            });
            return true;
        }

        public async Task<IEnumerable<Project>> GetAllAsync(string? status, string? ownerId)
        {
            var conditions = new List<ScanCondition>
            {
                new ScanCondition("IsDeleted", ScanOperator.Equal, false)
            };

            if (!string.IsNullOrEmpty(status))
            {
                conditions.Add(new ScanCondition("Status", ScanOperator.Equal, status));
            }

            if (!string.IsNullOrEmpty(ownerId))
            {
                conditions.Add(new ScanCondition("OwnerId", ScanOperator.Equal, ownerId));
            }

            var scanConfig = new ScanConfig
            {
                OverrideTableName = _tableName
            };

            return await _context.ScanAsync<Project>(conditions, scanConfig).GetRemainingAsync();
        }

        public async Task<Project?> GetByIdAsync(Guid id)
        {
            var project = await _context.LoadAsync<Project>(id.ToString(), new LoadConfig
            {
                OverrideTableName = _tableName
            });

            if (project != null && project.IsDeleted)
            {
                return null;
            }
            return project;
        }

        public async Task<bool> UpdateAsync(Project project)
        {
            await _context.SaveAsync(project, new SaveConfig
            {
                OverrideTableName = _tableName
            });
            return true;
        }
    }
}