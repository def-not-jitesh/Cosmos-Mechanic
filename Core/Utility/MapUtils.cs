using System; 
using System.Collections.Generic; 

namespace Game.Utility; 

// stuff related to maps 
public static class MapUtils {

	public static Dictionary<Constants.Room, string> roomMapSourceFile = new Dictionary<Constants.Room, string>(); 
	public static List<string> tilesetSourceFiles = new List<string>(); 
	// tilesets from which static part of the map will be made

	public static int ScreenWidth = 1920;
	public static int ScreenHeight = 1080; 	
	
	public static void Init() {
		roomMapSourceFile.Add(Constants.Room.cockpit, "cockpit.tmx"); 

		tilesetSourceFiles.Add("tiles_cosmos_mechanic.tsx");
	}
}	