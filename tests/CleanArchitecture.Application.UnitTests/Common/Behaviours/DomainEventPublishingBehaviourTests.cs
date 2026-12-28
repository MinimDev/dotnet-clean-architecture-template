using CleanArchitecture.Application.Common.Behaviours;
using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Models;
using CleanArchitecture.Application.Features.Products.Commands.CreateProduct;
using CleanArchitecture.Domain.Common;
using CleanArchitecture.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Shouldly;

namespace CleanArchitecture.Application.UnitTests.Common.Behaviours;

public class DomainEventPublishingBehaviourTests
{
    [Fact]
    public async Task CreateProductThroughPipeline_WhenSaveChangesThrows_DoesNotPublishGhostDomainEvents()
    {
        // Regression test for REL-01:
        // Previously CreateProductCommandHandler caught generic Exception and returned Failure,
        // while Product remained tracked with ProductCreatedEvent — causing DomainEventPublishingBehaviour
        // to publish an event for a product that failed to save.
        Product? addedProduct = null;

        var mockRepo = new Mock<IRepository<Product>>();
        mockRepo.Setup(r => r.Add(It.IsAny<Product>()))
            .Callback<Product>(p => addedProduct = p);

        var mockUow = new Mock<IUnitOfWork>();
        mockUow.Setup(u => u.Repository<Product>()).Returns(mockRepo.Object);
        mockUow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Simulated SQL constraint / connection failure"));
        mockUow.Setup(u => u.GetAndClearDomainEvents())
            .Returns(() => addedProduct?.DomainEvents.ToList() ?? new List<IDomainEvent>());

        var mockEventBus = new Mock<IEventBus>();

        var handler = new CreateProductCommandHandler(mockUow.Object);
        var behaviour = new DomainEventPublishingBehaviour<CreateProductCommand, Result<Guid>>(
            NullLogger<DomainEventPublishingBehaviour<CreateProductCommand, Result<Guid>>>.Instance,
            mockUow.Object,
            mockEventBus.Object);

        var command = new CreateProductCommand
        {
            Name = "Ghost Product",
            Description = "Should never emit event on failed save",
            Price = 99m,
            Stock = 5
        };

        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await behaviour.Handle(
                command,
                (msg, ct) => handler.Handle(msg, ct),
                CancellationToken.None));

        mockEventBus.Verify(
            b => b.PublishAsync(It.IsAny<IDomainEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
