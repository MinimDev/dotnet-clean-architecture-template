using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Domain.Enums;
using CleanArchitecture.Domain.Events;
using CleanArchitecture.Domain.Exceptions;
using Shouldly;

namespace CleanArchitecture.Domain.UnitTests.Entities;

public class ProductTests
{
    [Fact]
    public void Create_WithValidArguments_InitializesDraftProductAndEmitsCreatedEvent()
    {
        var product = Product.Create("Mechanical Keyboard", "Hot-swappable 75%", 129.99m, 25);

        product.Id.ShouldNotBe(Guid.Empty);
        product.Name.ShouldBe("Mechanical Keyboard");
        product.Description.ShouldBe("Hot-swappable 75%");
        product.Price.ShouldBe(129.99m);
        product.Stock.ShouldBe(25);
        product.Status.ShouldBe(ProductStatus.Draft);

        var domainEvent = product.DomainEvents.ShouldHaveSingleItem();
        var createdEvent = domainEvent.ShouldBeOfType<ProductCreatedEvent>();
        createdEvent.ProductId.ShouldBe(product.Id);
        createdEvent.ProductName.ShouldBe("Mechanical Keyboard");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyName_ThrowsDomainException(string invalidName)
    {
        Should.Throw<DomainException>(() => Product.Create(invalidName, "Desc", 10m, 1));
    }

    [Fact]
    public void Create_WithNegativePrice_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Product.Create("Valid", "Desc", -0.01m, 1));
    }

    [Fact]
    public void Create_WithNegativeStock_ThrowsDomainException()
    {
        Should.Throw<DomainException>(() => Product.Create("Valid", "Desc", 10m, -1));
    }

    [Fact]
    public void UpdatePrice_WithValidAndNegativeValues_EnforcesNonNegativeInvariant()
    {
        var product = Product.Create("Item", null, 50m, 5);

        product.UpdatePrice(0m);
        product.Price.ShouldBe(0m);

        Should.Throw<DomainException>(() => product.UpdatePrice(-10m));
    }

    [Fact]
    public void UpdateStock_WithValidAndNegativeValues_EnforcesNonNegativeInvariant()
    {
        var product = Product.Create("Item", null, 50m, 5);

        product.UpdateStock(0);
        product.Stock.ShouldBe(0);

        Should.Throw<DomainException>(() => product.UpdateStock(-5));
    }

    [Fact]
    public void UpdateDetails_UpdatesFieldsAndRejectsBlankName()
    {
        var product = Product.Create("Old", "Old Desc", 10m, 2);

        product.UpdateDetails("New Name", "New Desc");
        product.Name.ShouldBe("New Name");
        product.Description.ShouldBe("New Desc");

        Should.Throw<DomainException>(() => product.UpdateDetails(" ", "Desc"));
    }

    [Fact]
    public void StatusTransitions_ActivateDeactivateDiscontinue_EnforceStateRules()
    {
        var product = Product.Create("Item", null, 10m, 1);

        product.Activate();
        product.Status.ShouldBe(ProductStatus.Active);
        Should.Throw<DomainException>(() => product.Activate());

        product.Deactivate();
        product.Status.ShouldBe(ProductStatus.Inactive);
        Should.Throw<DomainException>(() => product.Deactivate());

        product.Discontinue();
        product.Status.ShouldBe(ProductStatus.Discontinued);
    }

    [Fact]
    public void ClearDomainEvents_RemovesAllQueuedEvents()
    {
        var product = Product.Create("Item", null, 10m, 1);
        product.DomainEvents.Count.ShouldBe(1);

        product.ClearDomainEvents();
        product.DomainEvents.ShouldBeEmpty();
    }

    [Fact]
    public void AppSetting_UpdateValue_EnforcesReadOnlyAndEmitsEventOnlyOnChange()
    {
        var editable = AppSetting.Create("Feature.Beta", "false", "boolean", group: "Features", isReadOnly: false);
        editable.UpdateValue("false"); // unchanged
        editable.DomainEvents.ShouldBeEmpty();

        editable.UpdateValue("true");
        editable.Value.ShouldBe("true");
        editable.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<AppSettingChangedEvent>();

        var locked = AppSetting.Create("System.Version", "1.10.0", isReadOnly: true);
        Should.Throw<InvalidOperationException>(() => locked.UpdateValue("2.0.0"));
    }

    [Fact]
    public void Notification_CreateAndMarkAsRead_PreservesOriginalReadTimestamp()
    {
        var notification = Notification.Create("user-1", " Order Shipped ", " Package on the way ");
        notification.Title.ShouldBe("Order Shipped");
        notification.IsRead.ShouldBeFalse();
        notification.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<NotificationCreatedEvent>();

        var firstReadAt = new DateTime(2026, 12, 28, 8, 0, 0, DateTimeKind.Utc);
        notification.MarkAsRead(firstReadAt);
        notification.IsRead.ShouldBeTrue();
        notification.ReadAt.ShouldBe(firstReadAt);

        // Calling MarkAsRead again must be idempotent and keep original timestamp
        notification.MarkAsRead(firstReadAt.AddHours(1));
        notification.ReadAt.ShouldBe(firstReadAt);
    }
}
