using Microsoft.Playwright;

namespace Tests.Ui.Pages;

/// <summary>The pager under a list, shown only when the list has more than one page.</summary>
public sealed class PagerComponent(ILocator root)
{
    public ILocator PreviousButton => root.GetByTestId("page-prev");

    public ILocator NextButton => root.GetByTestId("page-next");

    /// <summary>The button for page <paramref name="number"/>; the current page's has <c>aria-current="page"</c>.</summary>
    public ILocator PageButton(int number) => root.GetByTestId($"page-{number}");
}
