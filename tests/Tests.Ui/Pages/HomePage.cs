using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>The Test Shop's home page.</summary>
public sealed class HomePage
{
    private HomePage(IPage page) => Header = new HeaderComponent(page);

    public HeaderComponent Header { get; }

    public static async Task<HomePage> OpenAsync(IPage page)
    {
        await page.GotoAsync("/");
        return new HomePage(page);
    }
}
