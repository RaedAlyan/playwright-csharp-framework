using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>One order's page, where the checkout lands (with <c>?placed=true</c>) once the order is placed.</summary>
public sealed class OrderDetailsPage
{
    private readonly ILocator root;

    public OrderDetailsPage(IPage page)
    {
        root = page.GetByTestId("order-details");
        Header = new HeaderComponent(page);
    }

    public HeaderComponent Header { get; }

    /// <summary>The thank-you message, shown only right after checkout.</summary>
    public ILocator PlacedMessage => root.GetByTestId("order-success");

    /// <summary>The heading, such as <c>Order #12</c>.</summary>
    public ILocator Title => root.GetByTestId("order-title");

    public ILocator Status => root.GetByTestId("order-status");

    public ILocator Total => root.GetByTestId("order-total");
}
