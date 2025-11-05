using Pulumi;
using Pulumi.Aws.DynamoDB;
using Pulumi.Aws.Ecs;
using Pulumi.Aws.Iam;
using Pulumi.Aws.SecretsManager;
using Pulumi.Awsx.Awsx.Inputs;
using Pulumi.Aws.Ecr;      
using Pulumi.Docker;    
using Pulumi.Docker.Inputs;
using Pulumi.Awsx.Ecs;
using Pulumi.Awsx.Ec2;
using Pulumi.Awsx.Lb;
using System.Collections.Generic;
using Pulumi.Aws.DynamoDB.Inputs;
using Pulumi.Awsx.Ecs.Inputs;

class PulumiStack : Stack
{    
    [Output]
    public Output<string> ApiUrl { get; set; }

    [Output]
    public Output<string> DatabaseTableName { get; set; }


    public PulumiStack()
    {
        // --- 1. Configuration and Secrets ---

        // Read the stack configuration (from the Pulumi.dev.yaml file)
        var config = new Pulumi.Config();
        
        // Securely load the JWT key.
        var jwtKeySecret = config.RequireSecret("jwtKey");

        // --- 2. Network (VPC) ---

        // Create a completely new Virtual Private Cloud (VPC).
        // awsx automatically creates public and private subnets
        // in multiple availability zones.
        var vpc = new Vpc("api-vpc");

        // --- 3. Database (DynamoDB) ---

        // Define the Projects table
        var projectsTable = new Table("projects-table", new TableArgs
        {
            // We use 'Id' (Guid) as the partition key
            Attributes = new TableAttributeArgs
            {
                Name = "Id",
                Type = "S" // Stored as String
            },
            HashKey = "Id",
            // Serverless
            BillingMode = "PAY_PER_REQUEST" 
        });
        
        // --- 4. IAM Role (Container Permissions) ---

        // Define the role that the Fargate task will assume
        var taskRole = new Role("api-task-role", new RoleArgs
        {
            // This is the policy that allows ECS to assume the role.
            // We paste it directly as a JSON string.
            AssumeRolePolicy = @"{
                ""Version"": ""2012-10-17"",
                ""Statement"": [{
                    ""Action"": ""sts:AssumeRole"",
                    ""Effect"": ""Allow"",
                    ""Principal"": {
                        ""Service"": ""ecs-tasks.amazonaws.com""
                    }
                }]
            }"
        });

        // Create a policy that gives *specific* permissions to the DynamoDB table
        var taskPolicy = new Policy("api-task-policy", new PolicyArgs
        {
            PolicyDocument = projectsTable.Arn.Apply(tableArn => $@"{{
                ""Version"": ""2012-10-17"",
                ""Statement"": [{{
                    ""Effect"": ""Allow"",
                    ""Action"": [
                        ""dynamodb:GetItem"",
                        ""dynamodb:PutItem"",
                        ""dynamodb:UpdateItem"",
                        ""dynamodb:DeleteItem"",
                        ""dynamodb:Scan"",
                        ""dynamodb:Query""
                    ],
                    ""Resource"": ""{tableArn}""
                }}]
            }}")
        });

        // Attach the policy to the role
        new RolePolicyAttachment("api-task-policy-attachment", new RolePolicyAttachmentArgs
        {
            Role = taskRole.Name,
            PolicyArn = taskPolicy.Arn
        });

        // --- 5. Container (ECR) ---

        // 5a. Create an ECR repository (using Pulumi.Aws)
        var repo = new Pulumi.Aws.Ecr.Repository("api-repo", new RepositoryArgs
        {
            // Makes cleanup easier on 'pulumi destroy'
            ForceDelete = true,
        });

        // 5b. Get the ECR authorization token
        // This gives us temporary credentials so Docker can log in.
        var authToken = repo.RegistryId.Apply(id =>
        {
            return Pulumi.Aws.Ecr.GetAuthorizationToken.Invoke(new GetAuthorizationTokenInvokeArgs 
            {
                RegistryId = id
            });
        });

        // 5c. Build and publish the image
        var image = new Image("api-docker-image", new ImageArgs
        {
            ImageName = repo.RepositoryUrl,
            Build = new DockerBuildArgs
            {
                Context = "../src"
            },

            Registry = new RegistryArgs
            {
                Server = repo.RepositoryUrl,
                Username = authToken.Apply(t => t.UserName),
                Password = authToken.Apply(t => t.Password)
            }
        });

        // --- 6. Secret (AWS Secrets Manager) ---

        // Store the JWT key in AWS Secrets Manager
        var jwtSecret = new Pulumi.Aws.SecretsManager.Secret("api-jwt-secret");
        new SecretVersion("api-jwt-secret-version", new SecretVersionArgs
        {
            SecretId = jwtSecret.Id,
            SecretString = jwtKeySecret
        });

        // --- 7. Service (Fargate + ALB) ---

        // Create an ECS Cluster
        var cluster = new Cluster("api-cluster");

        // Create an Application Load Balancer (ALB)
        // It will be public (InternetFacing) and manage traffic
        var alb = new ApplicationLoadBalancer("api-lb", new ApplicationLoadBalancerArgs
        {
            SubnetIds = vpc.PublicSubnetIds
        });

        // Define the Fargate service
        var service = new FargateService("api-service", new FargateServiceArgs
        {
            Cluster = cluster.Arn,
            DesiredCount = 1, // Run 1 instance of the container
            TaskDefinitionArgs = new FargateServiceTaskDefinitionArgs
            {
                // Assign the IAM role with DynamoDB permissions
                TaskRole = new DefaultRoleWithPolicyArgs
                {
                    RoleArn = taskRole.Arn
                },
                Container = new TaskDefinitionContainerDefinitionArgs
                {
                    // Use the image we built and uploaded
                    Image = image.RepoDigest,
                    Cpu = 256, // 0.25 vCPU
                    Memory = 512, // 0.5 GB RAM
                    // Map the load balancer port to the container port
                    PortMappings = 
                    {
                        new TaskDefinitionPortMappingArgs
                        {
                            // The .NET base image listens on 8080 by default
                            ContainerPort = 8080, 
                            // The load balancer will listen on 80 (HTTP)
                            TargetGroup = alb.DefaultTargetGroup 
                        }
                    },
                    
                    // Inject secrets and environment variables
                    
                    // 1. Securely inject the JWT key
                    Secrets = 
                    {
                        new TaskDefinitionSecretArgs
                        {
                            Name = "Jwt__Key", // Maps to "Jwt:Key" in .NET
                            ValueFrom = jwtSecret.Arn
                        }
                    },
                    
                    // 2. Inject the DynamoDB table name
                    Environment = 
                    {
                        new TaskDefinitionKeyValuePairArgs
                        {
                            Name = "Database__TableName", // Maps to "Database:TableName"
                            Value = projectsTable.Name
                        }
                    },
                    
                    // Configure logs to go to CloudWatch
                    LogConfiguration = new TaskDefinitionLogConfigurationArgs
                    {
                        LogDriver = "awslogs",
                        Options = new Dictionary<string, string>
                        {
                            { "awslogs-group", "/ecs/api-service" },
                            { "awslogs-region", config.Require("aws:region") },
                            { "awslogs-stream-prefix", "ecs" }
                        }
                    }
                }
            }
        });

        // --- 8. Outputs ---

        // Export the public URL of the load balancer
        this.ApiUrl = alb.LoadBalancer.Apply(lb => $"http://{lb.DnsName}");
        this.DatabaseTableName = projectsTable.Name;
    }
}