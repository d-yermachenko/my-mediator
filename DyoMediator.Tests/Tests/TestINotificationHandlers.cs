using DyoMediator.Notifications;
using DyoMediator.Tests.Abstractions.MockImplementation;
using Microsoft.Extensions.DependencyInjection;

namespace DyoMediator.Tests.Notifications;


public class TestINotificationHandlers
{
    private CancellationToken _cancellationToken = TestContext.Current.CancellationToken;

    [Fact(DisplayName = "Dependency container has publisher")]
    public async Task TestDependencyContainerHasPublisher()
    {
        // Arrange
        ServiceCollection services = new();
        services
            .AddMyPublisher<IDummyDomainEvent>(assembly: this.GetType().Assembly);
        IServiceProvider serviceProvider = services.BuildServiceProvider();
        // Act
        var myPublisher = serviceProvider.GetService<IMyPublisher<IDummyDomainEvent>>();
        // Assert
        Assert.NotNull(myPublisher);
    }


    [Fact(DisplayName = "Test Base Notification Handler")]
    public async Task TestBaseNotificationHandler()
    {
        // Arrange
        ServiceCollection services = new();
        SideEffectsHolder sideEffectsHolder = new();
        services.AddSingleton<SideEffectsHolder>(sideEffectsHolder);
        services
            .AddMyPublisher<IDummyDomainEvent>(types: [typeof(DummyEventHandler), typeof(object), typeof(TestINotificationHandlers)]);

        IServiceProvider serviceProvider = services.BuildServiceProvider();

        DummyDomainEvent dummyDomainEvent = new(Guid.NewGuid(), DateTime.UtcNow, "TestEvent");
        var myPublisher = serviceProvider.GetRequiredService<IMyPublisher<IDummyDomainEvent>>();
        // Act
        await myPublisher.PublishAsync(dummyDomainEvent, _cancellationToken);
        // Assert
        List<IDummyDomainEvent> raisedEvents = sideEffectsHolder.RaisedEvents;
        Assert.Single(raisedEvents);
        Assert.Contains<IDummyDomainEvent>(dummyDomainEvent, raisedEvents);
    }

    [Fact(DisplayName = "Test Two Notification Handlers")]
    public async Task TestTwoNotificationHandlers()
    {
        // Arrange
        ServiceCollection services = new();
        SideEffectsHolder sideEffectsHolder = new();
        services.AddSingleton<SideEffectsHolder>(sideEffectsHolder);
        services
            .AddMyPublisher<IDummyDomainEvent>(assembly: this.GetType().Assembly);

        IServiceProvider serviceProvider = services.BuildServiceProvider();

        DummyDomainEvent dummyDomainEvent = new(Guid.NewGuid(), DateTime.UtcNow, "TestEvent");
        var myPublisher = serviceProvider.GetRequiredService<IMyPublisher<IDummyDomainEvent>>();
        // Act
        await myPublisher.PublishAsync(dummyDomainEvent, _cancellationToken);
        // Assert
        List<IDummyDomainEvent> raisedEvents = sideEffectsHolder.RaisedEvents;
        Assert.True(raisedEvents.Count == 2);
        Assert.Contains(dummyDomainEvent, raisedEvents);
        Assert.True(raisedEvents.FindAll(e => e.Description.Contains(nameof(AnotherDummyEventHandler))).Count == 1);
    }

    [Fact(DisplayName = "Test Domain and Integration separation")]
    public async Task IntegrationAndDomainEvents()
    {
        // Arrange
        ServiceCollection services = new();
        IntegrationSideEffectsHolder intgrationEventsHolder = new();
        SideEffectsHolder sideEffectsHolder = new();
        services.AddSingleton<SideEffectsHolder>(sideEffectsHolder);
        services.AddSingleton<IntegrationSideEffectsHolder>(intgrationEventsHolder);

        services.AddMyPublisher<IDummyDomainEvent>(assembly: this.GetType().Assembly);
        services.AddMyPublisher<IDummyIntegrationEvent>(assembly: this.GetType().Assembly);

        IServiceProvider serviceProvider = services.BuildServiceProvider();

        DummyDomainEvent dummyDomainEvent = new(Guid.NewGuid(), DateTime.UtcNow, "TestEvent");
        DummyIntegrationEvent dummyIntegrationEvent = new(Guid.NewGuid(), DateTime.UtcNow, "TestIntegrationEvent");

        IMyPublisher<IDummyDomainEvent> myPublisher = serviceProvider.GetRequiredService<IMyPublisher<IDummyDomainEvent>>();
        IMyPublisher<IDummyIntegrationEvent> myIntegrationPublisher = serviceProvider.GetRequiredService<IMyPublisher<IDummyIntegrationEvent>>();
        // Act
        await myPublisher.PublishAsync(dummyDomainEvent, _cancellationToken);
        await myIntegrationPublisher.PublishAsync(dummyIntegrationEvent, _cancellationToken);

        // Assert
        List<IDummyDomainEvent> raisedEvents = sideEffectsHolder.RaisedEvents;
        Assert.True(raisedEvents.Count == 2);
        Assert.Contains(dummyDomainEvent, raisedEvents);
        Assert.True(raisedEvents.FindAll(e => e.Description.Contains(nameof(AnotherDummyEventHandler))).Count == 1);

        List<IDummyIntegrationEvent> processedEvents = intgrationEventsHolder.ProcessedEvents;
        Assert.Single(processedEvents);
        Assert.Contains(dummyIntegrationEvent, processedEvents);
        Assert.True(processedEvents[0].ProcessedAt.HasValue);
        Assert.Equal(nameof(DummyIntegrationEventHandler), processedEvents[0].ProcessorName);
    }
}
