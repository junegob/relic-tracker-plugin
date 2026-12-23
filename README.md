# Relic Tracker plugin

A Dalamud plugin that keeps the [Relic Tracker](https://junegob.github.io/relic-tracker/) web page up to date with the relic weapons and materials you own.

This is an early version. Please report wrong or missing relics as an issue.

> Square Enix's terms do not allow third-party tools, and that includes Dalamud plugins. Use it at your own risk.

## Install

1. In game, type `/xlsettings` and open **Experimental**.
2. Add this address under **Custom Plugin Repositories**, then save:

       https://junegob.eu/dalamud/repo.json

3. Type `/xlplugins`, search for **Relic Tracker** and install it.
4. Type `/relictracker` and press **Copy pairing code**.
5. On the web page press **Connect plugin** and paste the code. Allow local network access if the browser asks.

If the game runs on another computer, use **Copy sync data** and paste that into the page instead.

## What it reads

- Bags, armoury chest and equipped weapon, always.
- Saddlebag, glamour dresser and retainers, from the game's own item search cache. Open each one once so the game knows its contents.
- Achievements, after you open the Achievements window. These also prove relics you no longer have.

## Privacy

The plugin listens on 127.0.0.1 only and answers only requests that carry your pairing code. It shares your character name and world, relics, achievements for those relics, and material counts with the page. It sends nothing to the game server or the internet.

## Development

Needs the .NET 10 SDK and a Dalamud install, or `DALAMUD_HOME` pointing at the Dalamud libraries.

    dotnet build -c Release RelicTracker

`RelicTracker/data.js` is a copy of `web/data.js` from the [relic-tracker](https://github.com/junegob/relic-tracker) repository.

To release, set the version in `RelicTracker/RelicTracker.csproj`, commit, and push a matching tag such as `v0.1.0`. When the release is published, update `AssemblyVersion` and `LastUpdate` for this plugin in `apps/dalamud-repo/configmap.yaml` of the k8s-gitops repository, which serves the plugin list.

## License

[AGPL-3.0](LICENSE). Unofficial fan project, not affiliated with or endorsed by Square Enix. FINAL FANTASY XIV © SQUARE ENIX.
