using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;
using WaybackFin.Services;

namespace WaybackFin;

/// <summary>
/// Registers services for WaybackFin with the Jellyfin Dependency Injection container.
/// Jellyfin automatically detects classes implementing IPluginServiceRegistrator at startup.
/// </summary>
public class PluginServiceRegistrator : IPluginServiceRegistrator
{
    /// <inheritdoc />
    public void RegisterServices(IServiceCollection serviceCollection, MediaBrowser.Controller.IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton<ArchiveService>();
        serviceCollection.AddSingleton<FileManagementService>();
        serviceCollection.AddSingleton<LibraryRefreshService>();

        serviceCollection.AddHttpClient("WaybackFin", client =>
        {
            client.DefaultRequestHeaders.Add("User-Agent", "WaybackFin-Jellyfin-Plugin/1.0.0 (https://github.com/WaybackFin/WaybackFin)");
        });
    }
}
