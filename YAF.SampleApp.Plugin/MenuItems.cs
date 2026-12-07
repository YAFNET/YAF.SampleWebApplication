namespace YAF.SampleApp.Plugin;

using YAF.Core.Context;
using YAF.Core.Plugins;

/// <summary>
/// The links of the plugin in the menus of the forum. The forum finds the class itself and asks it on every page,
/// so it decides who sees a link.
/// </summary>
public class MenuItems : IForumMenuItemProvider
{
    public IEnumerable<ForumMenuItem> GetMenuItems(BoardContext context)
    {
        // the main menu, for everyone
        yield return new ForumMenuItem
        {
            Menu = ForumMenu.Main,
            Text = "Resources",
            Title = "Documentation and support",
            Page = "/Resources",
            Icon = "book-open"
        };

        // the user menu (members)
        if (!context.IsGuest)
        {
            yield return new ForumMenuItem
            {
                Menu = ForumMenu.User,
                Text = "Support forum",
                Url = "https://yetanotherforum.net/Forums",
                Icon = "life-ring",
                NewWindow = true
            };
        }

        // the host menu (host admins)
        yield return new ForumMenuItem { Menu = ForumMenu.Host, Text = "Plugins", Page = "/Plugins", Icon = "puzzle-piece" };
    }
}
