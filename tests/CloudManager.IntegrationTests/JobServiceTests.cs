namespace CloudManager;

using CloudManager.Models.Jobs;
using CloudManager.Services;

using Microsoft.Extensions.DependencyInjection;

public sealed class JobServiceTests : IClassFixture<TestApplicationFactory>
{
    private readonly TestApplicationFactory factory;

    public JobServiceTests(TestApplicationFactory factory)
    {
        this.factory = factory;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task JobExecutionFailuresAreRecordedWithoutCloudAccess(bool invalidOperation)
    {
        var service = factory.Services.GetRequiredService<JobService>();
        var logs = factory.Services.GetRequiredService<JobLogService>();
        var execution = factory.Services.GetRequiredService<JobExecutionService>();
        var cancel = TestContext.Current.CancellationToken;
        var definition = CreateJob("test-execution") with { ProfileName = "test-" + Guid.NewGuid().ToString("N") };
        var id = await service.InsertAsync(definition, cancel);
        definition = definition with { Id = id };
        if (invalidOperation)
        {
            definition = definition with { Operation = (JobOperation)Int32.MaxValue };
        }

        var status = await execution.ExecuteAsync(definition, cancel);
        var result = Assert.Single(await logs.QueryByJobAsync(id, 10, cancel));
        Assert.Equal(JobExecutionStatus.Failure, status);
        Assert.Equal(JobExecutionStatus.Failure, result.Status);
        Assert.NotNull(result.FinishedAt);
        Assert.NotNull(result.ErrorDetail);
        Assert.NotEmpty(result.ErrorDetail);
        await service.DeleteAsync(id, cancel);
    }

    [Fact]
    public async Task JobManagerRegistersUpdatesAndRemovesScheduledJobs()
    {
        var manager = factory.Services.GetRequiredService<CloudManager.Host.Infrastructure.Jobs.JobManager>();
        var service = factory.Services.GetRequiredService<JobService>();
        var cancel = TestContext.Current.CancellationToken;
        var definition = CreateJob("test-scheduled") with { CronExpression = "0 0 1 6 *", IsEnabled = true };
        var id = await manager.AddAsync(definition, cancel);
        definition = definition with { Id = id };
        Assert.NotNull(manager.GetNextExecutionTime(definition));
        Assert.True(await manager.UpdateAsync(definition with { IsEnabled = false }, cancel));
        Assert.Null(manager.GetNextExecutionTime(definition));
        Assert.True(await manager.DeleteAsync(id, cancel));
        Assert.Null(await service.QueryAsync(id, cancel));
    }

    private static JobDefinition CreateJob(string name) => new(
        0,
        name,
        "description",
        "DEFAULT",
        "ap-tokyo-1",
        JobServiceType.Compute,
        JobOperation.ComputeStop,
        new ComputeInstanceParameters("ocid1.instance.oc1.ap-tokyo-1.example"),
        "0 21 * * 1-5",
        JobCronTimeZone.Local,
        false,
        default,
        default);

    public static TheoryData<JobServiceType, JobOperation, JobParameters> Parameters =>
    [
        (JobServiceType.Compute, JobOperation.ComputeStart, new ComputeInstanceParameters("ocid1.instance.oc1.ap-tokyo-1.example")),
        (JobServiceType.AutonomousDatabase, JobOperation.AdbStop, new AutonomousDatabaseParameters("ocid1.autonomousdatabase.oc1.ap-tokyo-1.example")),
        (JobServiceType.ContainerInstance, JobOperation.ContainerInstanceStart, new ContainerInstanceParameters("ocid1.containerinstance.oc1.ap-tokyo-1.example")),
        (JobServiceType.Functions, JobOperation.FunctionsInvoke, new FunctionsInvokeParameters("ocid1.fnfunc.oc1.ap-tokyo-1.example", "{\"key\":\"value\"}", "Sync")),
        (JobServiceType.Functions, JobOperation.FunctionsInvoke, new FunctionsInvokeParameters("ocid1.fnfunc.oc1.ap-tokyo-1.example", null, "Detached"))
    ];

    // Operation parameters round-trip through JSON
    [Theory]
    [MemberData(nameof(Parameters))]
    public async Task ParametersRoundTrip(JobServiceType serviceType, JobOperation operation, JobParameters parameters)
    {
        // Arrange
        _ = factory.CreateClient();
        var service = factory.Services.GetRequiredService<JobService>();
        var cancellationToken = TestContext.Current.CancellationToken;
        var job = CreateJob("parameters") with { ServiceType = serviceType, Operation = operation, Parameters = parameters };

        // Act
        var id = await service.InsertAsync(job, cancellationToken);
        var restored = await service.QueryAsync(id, cancellationToken);
        await service.DeleteAsync(id, cancellationToken);

        // Assert
        Assert.NotNull(restored);
        Assert.Equal(serviceType, restored.ServiceType);
        Assert.Equal(operation, restored.Operation);
        Assert.Equal(parameters, restored.Parameters);
    }

    // Definitions round-trip through SQLite including date, JSON and enum conversion
    [Fact]
    public async Task JobDefinitionRoundTrip()
    {
        // Arrange
        _ = factory.CreateClient();
        var service = factory.Services.GetRequiredService<JobService>();
        var cancellationToken = TestContext.Current.CancellationToken;

        // Act
        var id = await service.InsertAsync(CreateJob("round-trip"), cancellationToken);
        var inserted = await service.QueryAsync(id, cancellationToken);
        var updated = await service.UpdateAsync(inserted! with { Name = "updated", IsEnabled = true }, cancellationToken);
        var queried = await service.QueryAsync(id, cancellationToken);
        var all = await service.QueryAllAsync(cancellationToken);
        var deleted = await service.DeleteAsync(id, cancellationToken);
        var afterDelete = await service.QueryAsync(id, cancellationToken);

        // Assert
        Assert.NotNull(inserted);
        Assert.Equal("round-trip", inserted.Name);
        Assert.Equal(new ComputeInstanceParameters("ocid1.instance.oc1.ap-tokyo-1.example"), inserted.Parameters);
        Assert.Equal(JobCronTimeZone.Local, inserted.CronTimeZone);
        Assert.NotEqual(default, inserted.CreatedAt);
        Assert.True(updated);
        Assert.Equal("updated", queried!.Name);
        Assert.True(queried.IsEnabled);
        Assert.True(queried.UpdatedAt >= inserted.UpdatedAt);
        Assert.Contains(all, static x => x.Name == "updated");
        Assert.True(deleted);
        Assert.Null(afterDelete);
    }

    [Fact]
    public async Task DeletingJobRemovesItsHistory()
    {
        _ = factory.CreateClient();
        var service = factory.Services.GetRequiredService<JobService>();
        var logs = factory.Services.GetRequiredService<JobLogService>();
        var cancellationToken = TestContext.Current.CancellationToken;
        var id = await service.InsertAsync(CreateJob("deleted-history"), cancellationToken);
        await logs.StartAsync(id, "deleted-history", cancellationToken);
        Assert.True(await service.DeleteAsync(id, cancellationToken));
        Assert.Empty(await logs.QueryByJobAsync(id, 10, cancellationToken));
        Assert.Null(await service.QueryAsync(id, cancellationToken));
    }

    [Fact]
    public async Task JobLogTrimKeepsLatestEntries()
    {
        // Arrange
        _ = factory.CreateClient();
        var jobService = factory.Services.GetRequiredService<JobService>();
        var logService = factory.Services.GetRequiredService<JobLogService>();
        var cancellationToken = TestContext.Current.CancellationToken;
        var jobId = await jobService.InsertAsync(CreateJob("log"), cancellationToken);

        // Act
        for (var i = 0; i < 5; i++)
        {
            var logId = await logService.StartAsync(jobId, "log", cancellationToken);
            await logService.FinishAsync(logId, JobExecutionStatus.Success, $"message-{i}", null, cancellationToken);
        }

        await logService.TrimAsync(jobId, 3, cancellationToken);
        var logs = await logService.QueryByJobAsync(jobId, 10, cancellationToken);
        var recent = await logService.QueryRecentAsync(1, cancellationToken);

        // Assert
        Assert.Equal(3, logs.Count);
        Assert.All(logs, static x => Assert.Equal(JobExecutionStatus.Success, x.Status));
        Assert.All(logs, static x => Assert.NotNull(x.FinishedAt));
        Assert.Equal("message-4", logs[0].Message);
        Assert.Single(recent);

        await jobService.DeleteAsync(jobId, cancellationToken);
    }
}
