# Compiling BATTLETECH Archipelago

## Building
* Install [ModTek](https://github.com/BattletechModders/ModTek) v4.5.0+
* Copy Directory.Build.props.CHANGEME to Directory.Build.props
	* Modify Directory.Build.props so that BattleTechGameDir points at your installation of BattleTech (e.g. `C:\Steam\steamapps\common\BATTLETECH\`)
* Open BattleTechArchipelago.sln in Visual Studio 2026
* Install dependencies
	* Visual Studio should prompt you to download everything that is required.
	* Note that a custom version of Archipelago.MultiClient.Net is included in the lib folder. This was built from this [git repo](https://github.com/YoshiMCF/Archipelago.MultiClient.Net/) along with a custom version of Newtonsoft.Json. Newtonsoft.Json has been renamed to Archipelago.Newtonsoft.Json to avoid conflicts with the older version of Newtonsoft.Json that is included in BattleTech.
* Create an empty directory at $(BattleTechGameDir)\Mods\BattleTechArchipelago
* Compile the mod in Visual Studio. Check that it copied mod.json, BattleTechArchipelago.dll, and other files to $(BattleTechGameDir)\Mods\BattleTechArchipelago.
* Run BATTLETECH. Ensure the mod is enabled in the mods menu.

## Developing
* Install [dnSpyEx](https://github.com/dnSpyEx/dnSpy/releases)
    * Follow [ModTek's directions](https://github.com/BattletechModders/ModTek/blob/master/doc/DEVELOPMENT_GUIDE.md) on using dnSpyEx to decompile and set breakpoints. Ignore dnSpyEx's own instructions.
    * Export all of Assembly-CSharp.dll. dnSpyEx's search function only finds definitions, not call sites.
* Install [BTDebug](https://github.com/CWolfs/BTDebug)
    * BTDebug is a great tool for learning BattleTech's UI hierarchy.
* Enable BATTLETECH's built-in debugging tools. In BATTLETECH/BattleTech_Data/StreamingAssets/data/debug/settings.json
    * add "testToolsEnable": "true"
    * set "disableSplashScreens": true
    * set "disableIntroMove": true
* From Visual Studio, use the Debug configuration (as opposed to Release). When you create new Archipelago games, they will start with the debug window open rather than going through character creation.
    * From the debug window, select Add Company Tag, type in `quickstart_argo`, and hit the `+` button. This will progress the campaign to right after you receive the Argo.
	* Use Ctrl-Shift-Minus to bring up this menu later.
    * More info about this built-in debug menu [here](https://forumcontent.paradoxplaza.com/public/455608/Battletech%20Cheat-Debug%20Guide%20-%20Google%20Docs.pdf)
