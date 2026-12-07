using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>One order's page, where the checkout lands (with <c>?placed=true</c>) once the order is placed.</summary>
public sealed partial class OrderDetailsPage
{
    private readonly IPage page;
    private readonly ILocator root;

    public OrderDetailsPage(IPage page)
    {
        this.page = page;
        root = page.GetByTestId("order-details");
        Header = new HeaderComponent(page);
    }

    public HeaderComponent Header { get; }

    /// <summary>The address of a just-placed order's page, such as <c>/orders/12?placed=true</c>.</summary>
    public static Regex PlacedUrl { get; } = PlacedUrlRegex();

    /// <summary>The thank-you message, shown only right after checkout.</summary>
    public ILocator PlacedMessage => root.GetByTestId("order-success");

    /// <summary>The id of the order shown, read from the URL. Wait for <see cref="PlacedUrl"/> first.</summary>
    public int OrderId => int.Parse(PlacedUrl.Match(page.Url).Groups["id"].Value, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"/orders/(?<id>\d+)\?placed=true$")]
    private static partial Regex PlacedUrlRegex();
}
