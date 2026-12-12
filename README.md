# YomiNexus Connector

**Bring YomiNexus into Jellyfin Web** · [Français](README.fr.md) · [MIT](LICENSE)

The connector loads the web interface, forwards requests to [YomiNexus](https://github.com/Gakuto-sama/yominexus) and exposes its settings in the Jellyfin dashboard. Libraries, sources and downloads are managed in YomiNexus.

## New to YomiNexus?

Start with the [Docker installation guide](https://github.com/Gakuto-sama/yominexus/blob/main/docs/install.md). It includes a connector installer. This repository alone cannot run a library.

## Existing Jellyfin installation

Tested with Jellyfin Web **12.4**, File Transformation **3.0.3.0** and connector **0.2.0.0**. Native clients and other releases may behave differently.

1. Back up Jellyfin configuration. Add the [File Transformation catalog](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation) using `https://www.iamparadox.dev/jellyfin/plugins/manifest.json`. Install the compatible version.
2. In GitHub Actions, open a successful **Validation** run on the trusted main branch and download the connector artifact when available. Extract the artifact and check the package against its SHA-256 file. Alternatively, build from source below.
3. Extract the inner ZIP. Place `YomiNexusConnector.dll` in a dedicated `YomiNexusConnector` directory under the Jellyfin plugins folder. Restart Jellyfin during a playback break.
4. Open **Dashboard → Plugins → YomiNexus Connector**. Enter the URL reachable from Jellyfin, usually `http://yominexus:8080` on a shared Docker network. The optional administration address must be reachable from your browser.
5. Test, enable and save. Restart Jellyfin and reload Jellyfin Web. Check that the YomiNexus entry appears after sign-in. If it is missing, verify both plugins are active and Jellyfin can reach YomiNexus.

Do not expose the administration API publicly. Keep Jellyfin authentication enabled. No changes to native Jellyfin scripts are required.

## Update or remove

Back up configuration. Disable the connector, restart Jellyfin, then replace the DLL or uninstall the plugin in the dashboard. Restart and reload clients. Keep File Transformation if other plugins depend on it.

## Build with .NET 10

~~~sh
dotnet build -c Release
python3 scripts/package_release.py --assembly bin/Release/net10.0/YomiNexusConnector.dll
~~~

The ZIP and SHA-256 file are in `dist/`. Packaging does not publish a release.
