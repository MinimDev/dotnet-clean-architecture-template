using CleanArchitecture.Domain.Entities;
using CleanArchitecture.Domain.Events;
using Shouldly;

namespace CleanArchitecture.Domain.UnitTests.Entities;

public class CoreEntityTests
{
    [Fact]
    public void AppSetting_UpdateValue_EnforcesReadOnlyAndEmitsEventOnlyOnChange()
    {
        var editable = AppSetting.Create("Feature.Beta", "false", "boolean", group: "Features", isReadOnly: false);
        editable.UpdateValue("false"); // unchanged
        editable.DomainEvents.ShouldBeEmpty();

        editable.UpdateValue("true");
        editable.Value.ShouldBe("true");
        editable.DomainEvents.ShouldHaveSingleItem().ShouldBeOfType<AppSettingChangedEvent>();

        var locked = AppSetting.Create("System.Version", "1.11.0", isReadOnly: true);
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
