using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using Neptuo.Recollections.Accounts;
using Neptuo.Recollections.Accounts.Components;
using Neptuo.Recollections.Commons.Components;
using Neptuo.Recollections.Components;
using Neptuo.Recollections.Entries.Pages;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Neptuo.Recollections.Commons.Layouts;

public partial class HeadLayout : IDisposable
{
    [Inject]
    internal Navigator Navigator { get; set; }

    [Inject]
    internal PropertyCollection Properties { get; set; }

    [Inject]
    internal NotificationSubscriptionSynchronizer NotificationSynchronizer { get; set; }

    [Inject]
    internal PwaInstallInterop PwaInstallInterop { get; set; }

    [CascadingParameter]
    protected UserState UserState { get; set; }

    protected MenuList Menu { get; private set; }
    protected ExceptionPanel ExceptionPanel { get; set; }
    protected ChangePasswordModal ChangePasswordModal { get; set; }
    protected Toast ThemeToast { get; set; }
    protected ElementReference PageContainer { get; set; }

    protected override void OnInitialized()
    {
        Menu = new MenuList(Navigator, UserState, OnChangePassword, OnChangeTheme, OnCheckForUpdate);
        base.OnInitialized();

        Navigator.LocationChanged += OnLocationChanged;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender && UserState?.IsAuthenticated == true)
            await NotificationSynchronizer.EnsureCurrentBrowserAsync();
    }

    public void Dispose()
    {
        Navigator.LocationChanged -= OnLocationChanged;
    }

    protected void OnChangePassword()
        => ChangePasswordModal.Show();

    protected async void OnChangeTheme()
    {
        var current = await Properties.ThemeAsync();
        var next = current switch
        {
            ThemeType.Light => ThemeType.Dark,
            ThemeType.Dark => ThemeType.Auto,
            ThemeType.Auto => ThemeType.Light,
            _ => throw Ensure.Exception.NotSupported(current)
        };
        await Properties.ThemeAsync(next);
        ThemeToast.Show($"Theme changed to {next}");
    }

    protected async void OnCheckForUpdate()
    {
        ThemeToast.Show("Checking for updates...", duration: 3000);

        try
        {
            bool hasUpdate = await PwaInstallInterop.CheckForUpdateAsync();
            if (!hasUpdate)
                ThemeToast.Show("You are using the latest version.");
        }
        catch (JSException)
        {
            ThemeToast.Show("Unable to check for updates. Please try again.");
        }
    }

    private void OnLocationChanged(string url)
    {
        ExceptionPanel.Hide();
    }

    protected async Task OnReadOnlyClickAsync()
    {
        await UserState.LogoutAsync();
        Navigator.OpenRegister();
    }
}

public class MenuList
{
    public List<MenuItem> Bottom { get; } = [];
    public List<MenuItem> Main { get; } = [];
    public List<MenuItem> User { get; } = [];

    public MenuList(Navigator navigator, UserState userState, Action changePassword, Action changeTheme, Action checkForUpdate)
    {
        Add(new MenuItem("Main menu", "bars"), Bottom);
        Add(new MenuItem("Timeline", "timeline", CssClass: "fa-rotate-270", Url: navigator.UrlTimeline(), PageType: typeof(TimelineList), Match: NavLinkMatch.All), Main, Bottom);
        Add(new MenuItem("Map", "map-marked-alt", Url: navigator.UrlMap()), Main);
        Add(new MenuItem("Altitude", "arrow-up-short-wide", Url: navigator.UrlHighestAltitude()), Main);
        Add(new MenuItem("Calendar", "calendar-alt", Url: navigator.UrlCalendar()), Main);
        Add(new MenuItem("Search", "search", Url: navigator.UrlSearch()), Main, Bottom);
        Add(new MenuItem("Stories", "book", Url: navigator.UrlStories()), Main, Bottom);
        Add(new MenuItem("Beings", "user-friends", Url: navigator.UrlBeings()), Main);
        Add(new MenuItem("About", "info-circle", Url: navigator.UrlAbout()), Main);

        Add(new MenuItem("Profile", "address-card", OnClick: () => navigator.OpenProfile(userState.UserId)), User);
        Add(new MenuItem("Connections", "link", Url: navigator.UrlConnections()), User);
        Add(new MenuItem("Notifications", "bell", Url: navigator.UrlNotifications()), User);
        Add(new MenuItem("Password", "key", OnClick: changePassword), User);
        Add(new MenuItem("Theme", "moon", OnClick: changeTheme), User);
        Add(new MenuItem("Check for updates", "sync-alt", OnClick: checkForUpdate), User);
        Add(new MenuItem("Logout", "sign-out-alt", OnClick: () => _ = userState.LogoutAsync()), User);
    }

    private void Add(MenuItem item, params List<MenuItem>[] groups)
    {
        foreach (var group in groups)
            group.Add(item);
    }
}
