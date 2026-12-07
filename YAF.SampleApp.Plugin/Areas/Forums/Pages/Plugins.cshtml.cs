namespace YAF.SampleApp.Plugin.Pages;

using Microsoft.AspNetCore.Mvc;

using YAF.Core.BasePages;
using YAF.Core.Extensions;

/// <summary>
/// An admin page of the plugin: the loaded plugins. Admin pages of plugins are for host admins only.
/// </summary>
public class PluginsModel : ForumPage
{
    public PluginsModel()
    {
        this.PageTitle = "Plugins";
        this.IsAdminPage = true;
    }

    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink("Plugins");
    }

    public IActionResult OnGet()
    {
        return this.Page();
    }
}
