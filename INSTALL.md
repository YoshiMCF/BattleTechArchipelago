# Installing BATTLETECH Archipelago

## WARNING
If the Battletech Archipelago mod is active, you start playing a non-Archipelago save file, and save, then you will be stuck with the mod active on that save file. That means you will lose all of your pilot skills, Argo upgrades, etc. and you will not be able to load that save file again without the Archipelago mod active.
To fix this. use the [BattleTech Save Editor](https://discourse.modsinexile.com/t/battletech-save-editor/710) and remove BattleTech Archipelago from your save file's mod list.
This problem will be fixed in a future release.

## Client
* Install [ModTek](https://github.com/BattletechModders/ModTek) v4.5.0+
	* Run BattleTech. Ensure that ModTek appears in the list of mods: click the `Mods` button in the bottom left corner of the main menu.
* Download the [latest release](https://github.com/YoshiMCF/BattleTechArchipelago/releases) of battletech-archipelago.zip.
* Unzip that file and move the contents into BATTLETECH's Mods folder:
```
steamapps
|- common
	|- BATTLETECH
		|- BattleTech_Data
		|- CrashReporter
		|- ...
		|- Mods
			|- .modtek
			|- BattleTechArchipelago <- This folder is from battletech-archipelago.zip
				|- emblem
				|- sprite
				|- svg
				|- Archipelago.MultiClient.Net.dll
				|- Archipelago.Newtonsoft.Json.dll
				|- BattleTechArchipelago.dll
				|- mod.json
				|- websocket-sharp.dll
			|- ModTek
		|- BattleTech.exe
		|- BattleTechLauncher.exe
```

## Server
* Install the newest version of the [Archipelago](https://github.com/ArchipelagoMW/Archipelago/releases) Launcher.
* Download the [latest release](https://github.com/YoshiMCF/BattleTechArchipelago/releases) of battletech.apworld.
* Double-click battletech.apworld to install it as an Archipelago "custom world".


## Starting a new game
* Run the Archipelago Launcher
* Open the Options Creator
	* Select BATTLETECH
	* Modify options as desired
	* Click Export Options and save the yaml file it generates to the Players folder under your Archipelago installation:
```
Archipelago
|- custom_worlds
	|- battletech.apworld
|- data
|- Enemizer CLI
|- lib
|- logs <- Look in here if anything goes wrong
|- output <- Generated AP_*.zip files from the next step will appear here
|- Players
	|- Templates
	|- Kerensky.yaml <- Save your generated yaml file(s) here
|- share
|- SNI
|- ArchipelagoAdventureClient.exe
|- ...
|- ArchipelagoLauncer.exe
```
* If you're playing with friends, create yaml files for other games as desired and put them in the Players folder, too
* From the Archipelago Launcher, click Generate

### Option 1: Hosting the game on archipelago.gg (preferred)
* Go to Archipelago's [Host Game](https://archipelago.gg/uploads) page
	* Upload your Archipelago/output/AP_*.zip file
	* Click Create New Room

### Option 2: Hosting the game locally
* From the Archipelago Launcher, click Host
	* Select the AP_*.zip file you generated in Archipelago/output/
	* Leave this window open while you play

* Start BattleTech
* Use the Archipelago Login window to start a new game
	* If you're hosting the game on archipelago.gg, use server url `wss://archipelago.gg`
	* If you're hosting the game locally, use server url `ws://localhost`
	* If someone else is hosting the game, use their IP, e.g. `ws://1.2.3.4`

## Resuming a saved game
### Option 1: Hosting the game of archipelago.gg
* Go to Archipelago's [User Content](https://archipelago.gg/user-content) page
	* Click on the link to the room you created previously
	* Load your saved BattleTech game

### Option 2: Hosting the game locally
* From the Archipelago Launcher, click Host
	* Select the same AP_*.zip file from Archipelago/output/
	* Leave this window open while you play
	* Load your saved BattleTech game
