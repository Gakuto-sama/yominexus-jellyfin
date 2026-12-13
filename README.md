# YomiNexus Connector

**Bring YomiNexus into Jellyfin Web** · [Français](README.fr.md) · [MIT](LICENSE)

The connector loads the web interface, forwards requests to [YomiNexus](https://github.com/Gakuto-sama/yominexus) and exposes its settings in the Jellyfin dashboard. Libraries, sources and downloads are managed in YomiNexus.

## New to YomiNexus?

Start with the [Docker installation guide](https://github.com/Gakuto-sama/yominexus/blob/main/docs/install.md). It includes a connector installer. This repository alone cannot run a library.

## Existing Jellyfin installation

Tested with Jellyfin Web **12.4**, File Transformation **3.0.3.0** and connector **0.2.1.0**. Native clients and other releases may behave differently.

Back up your Jellyfin configuration. Open **Dashboard → Plugins → Repositories**, click **+**, name the repository **YomiNexus**, paste this URL and save.

~~~text
https://raw.githubusercontent.com/Gakuto-sama/yominexus-jellyfin/catalog/manifest.json
~~~

1. If needed, add the **File Transformation** repository using `https://www.iamparadox.dev/jellyfin/plugins/manifest.json`.
2. Open **Catalog** and install **File Transformation**, then **YomiNexus Connector**. Restart Jellyfin during a break in playback.
3. Open **My Plugins → YomiNexus Connector**. Enter `http://yominexus:8080` for the supplied stack. On another network use an address reachable from the Jellyfin server. The optional admin URL must work in your browser.
4. Test the connection, enable and save. Restart Jellyfin after activation and reload Jellyfin Web. Look for the open book to the right of your profile.

Keep the repository for updates. If you already use the previous connector, update it through Jellyfin. Version 0.2.1.0 imports the old settings when the new configuration is absent. Check both addresses. Avoid installing a second copy of the DLL manually.

![Open book in Jellyfin Web](toolbar.png)

Do not expose the administration API publicly. Keep Jellyfin authentication enabled. No changes to native Jellyfin scripts are required.

## Who can request books?

In YomiNexus, open **Settings → User management** to select Jellyfin accounts and the Suwayomi sources they share. Jellyfin administrators can review requests in Jellyfin Web. Jellyfin library permissions still govern published books.

## Update or remove

Back up configuration. Disable the connector, restart Jellyfin, then update through the catalog or uninstall the plugin in the dashboard. Restart and reload clients. Keep File Transformation if other plugins depend on it.

## Build with .NET 10

~~~sh
dotnet build -c Release
python3 scripts/package_release.py --assembly bin/Release/net10.0/YomiNexusConnector.dll
~~~

The ZIP and SHA-256 file are in `dist/`. Packaging does not publish a release.
