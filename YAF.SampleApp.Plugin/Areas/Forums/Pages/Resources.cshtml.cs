namespace YAF.SampleApp.Plugin.Pages;

using Microsoft.AspNetCore.Mvc;

using YAF.Core.BasePages;
using YAF.Core.Extensions;

/// <summary>
/// A page of the plugin: a page of the forum (layout, breadcrumb, access checks), at /Forums/Resources.
/// </summary>
public class ResourcesModel : ForumPage
{
    public ResourcesModel()
    {
        // a plugin page has no title text in the language files of the forum
        this.PageTitle = "Resources";
    }

    public IReadOnlyList<Resource> Resources { get; } =
    [
        new("Documentation", "The wiki of YAF.NET: installation, configuration and development.", "https://github.com/YAFNET/YAFNET/wiki", "book"),
        new("Support forum", "Questions and answers in the community forum.", "https://yetanotherforum.net/Forums", "life-ring"),
        new("Source code", "YAF.NET on GitHub, issues and pull requests are welcome.", "https://github.com/YAFNET/YAFNET", "github")
    ];

    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink("Resources");
    }

    public IActionResult OnGet()
    {
        return this.Page();
    }

    public record Resource(string Title, string Description, string Url, string Icon);
}
