using System;
using System.Collections.Generic;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace WaybackFin;

/// <summary>
/// WaybackFin Jellyfin Plugin – Archive.org interactive curation tool.
/// </summary>
public class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    /// <summary>Plugin display name.</summary>
    public override string Name => "WaybackFin";

    /// <summary>Unique plugin GUID.</summary>
    public override Guid Id => Guid.Parse("4a7b8c2d-1e3f-4a5b-9c6d-7e8f9a0b1c2d");

    /// <summary>
    /// Initializes a new instance of the <see cref="Plugin"/> class.
    /// </summary>
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;

        Data.WaybackFinDatabase.Initialize(applicationPaths.DataPath);
    }

    /// <summary>Singleton access to the plugin instance.</summary>
    public static Plugin? Instance { get; private set; }

    /// <inheritdoc/>
    public IEnumerable<PluginPageInfo> GetPages()
    {
        return new[]
        {
            new PluginPageInfo
            {
                Name = "WaybackFin",
                EmbeddedResourcePath = $"{GetType().Namespace}.Configuration.configurationpage.html",
                EnableInMainMenu = true,
                MenuSection = "server",
                MenuIcon = "archive"
            }
        };
    }
}
