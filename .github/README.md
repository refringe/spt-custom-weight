# Custom Weight

This is a mod for [Single Player Tarkov](https://www.sp-tarkov.com/).

Adjust how much items weigh, for every item at once, for whole categories of items, or for individual items.

## Features:

- Adjust all item weights by a relative percentage.
- Adjust weights of items that belong to a specific parent category by a relative percentage.
- Adjust individual item weights by setting their exact weight in KG.
- Blacklist items from being adjusted.
- Web-based configuration UI.

_\*All options are disabled by default._

## To Install:

1. Decompress the contents of the download into your root SPT directory.
2. Configure the mod using the web UI at `http://<server-address>/custom-weight` (requires the SPT server to be running), or edit `SPT_Runtime/user/mods/Refringe-CustomWeight/config.json` directly.

If you experience any problems, please [submit a detailed bug report](https://github.com/refringe/spt-custom-weight/issues).

## To Build Locally:

This project is built with the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

To build the project locally:

1. Clone the repository.
2. Run `dotnet build -c Release` in the project root.
3. The distributable zip will be created at `bin/Release/dist/Refringe-CustomWeight.zip`.
