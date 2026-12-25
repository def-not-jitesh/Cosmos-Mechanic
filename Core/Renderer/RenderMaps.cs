/* 
there are two types of tilesets, the objects and normal tilesets
normal tilesets have one image source 
but the object tilsets are a collection of images of different sizes
*/	

/* 
the normal tilesets are static,.and are defined in all the layers of the 
map tmx file.

the objects represent arbitrary geometry which the player can interact 
with and are defined in the geometry xml file of the map.
*/

/* 
the static part is rendered by just reading the static layers from the map
tmx file.

the dynamic part can change, and every object has a different size, which is why
a geometry xml file is defined for the map, using which the object size and 
state is kept track of, and using this information the dynamic part is rendered. 
*/

using System; 
using System.Collections.Generic;
using System.Xml; 
using System.Text.RegularExpressions; 
using System.Numerics; 
using System.IO; 
using Raylib_cs; 
using static Raylib_cs.Raylib; 

using Game.Utility; 
using Game.Core; 

namespace Game.Render; 

public class Renderer {

	struct Tileset {
		public int rows; 
		public int columns; 
		public int tileheight; 
		public int tilewidth; 
		public XmlNode root; 
		public Texture2D texture; 
	}; 

	// for Tilesets from which static part will be made 
	Dictionary<string, Tileset> sourceTilesetMap; 

	// changed after a new map is loaded
	// gids are stored because static part of the map can be made with multiple tilesets
	// gids refer to a unique tileset for a paritcular map
    Dictionary<int, string> curGIDSourceMap; 	
	List<int> curTilesetGIDs; 
	XmlNode curRootNode; // root node of the current map .tmx file 

	public Renderer() {

		sourceTilesetMap = new Dictionary<string, Tileset>(); 
		curGIDSourceMap = new Dictionary<int, string>(); 
		curTilesetGIDs = new List<int>(); 

		for (int sourceIndex = 0; sourceIndex < MapUtils.tilesetSourceFiles.Count; sourceIndex++) {
			XmlDocument curDoc = new XmlDocument(); 
			try { curDoc.Load(Path.Combine(Constants.basePath, "Assets", "Maps", MapUtils.tilesetSourceFiles[sourceIndex])); }
			catch (System.IO.FileNotFoundException) {
				Console.WriteLine(MapUtils.tilesetSourceFiles[sourceIndex] + ": file not found"); 
			}
			
			Tileset curTileset = new Tileset(); 
			XmlNode curRoot = curDoc.DocumentElement; 
			curTileset.root = curRoot; 
			string tilesetSource = curRoot.ChildNodes[0].Attributes[0].Value; 
			// only one tileset used for now, might need to iterate over childs later
			// the first attribute is the source png file of the tileset
			string trimmedSource = Regex.Replace(tilesetSource, @"^\.\./", ""); 
			string[] tile_parts = trimmedSource.Split('/');
			tile_parts = tile_parts.Prepend("Assets").ToArray(); 
			tile_parts = tile_parts.Prepend(Constants.basePath).ToArray();

			curTileset.texture = LoadTexture(Path.Combine(tile_parts)); 
			for (int attrIndex = 0; attrIndex < curRoot.Attributes.Count; attrIndex++) {
				switch (curRoot.Attributes[attrIndex].Name) {
					case "tilewidth":
						curTileset.tilewidth = int.Parse(curRoot.Attributes[attrIndex].Value);
						break; 
					case "tileheight":
						curTileset.tileheight = int.Parse(curRoot.Attributes[attrIndex].Value);
						break;
					case "tilecount":
						curTileset.rows = int.Parse(curRoot.Attributes[attrIndex].Value);
						break; 
					case "columns":
						curTileset.columns = int.Parse(curRoot.Attributes[attrIndex].Value);
						break; 
				}
			}

			sourceTilesetMap.Add(MapUtils.tilesetSourceFiles[sourceIndex], curTileset); 
		}

		Logger.Log(GameSystems.Renderer, "all tilesets are loaded"); 
	}

	public void LoadMap(Constants.Room map) {

		curGIDSourceMap.Clear(); 
		curTilesetGIDs.Clear(); 

		string path = Path.Combine(Constants.basePath, "Assets", "Maps", MapUtils.roomMapSourceFile[map]); 
		XmlDocument doc = new XmlDocument(); 
		try { doc.Load(path); }
		catch (System.IO.FileNotFoundException) {
			Console.WriteLine(MapUtils.roomMapSourceFile[map] + ": file not found"); 
		}
		
		curRootNode = doc.DocumentElement; 

		for (int childIndex = 0; childIndex < curRootNode.ChildNodes.Count; childIndex++) {
			if (curRootNode.ChildNodes[childIndex].Name == "tileset") {
				// first attribute is gid and second attribute is the tileset source file
				int gid = int.Parse(curRootNode.ChildNodes[childIndex].Attributes[0].Value);
				string source = curRootNode.ChildNodes[childIndex].Attributes[1].Value;
				curGIDSourceMap.Add(gid, source); 
				curTilesetGIDs.Add(gid); 
			}
		}

		Logger.Log(GameSystems.Renderer, $"{MapUtils.roomMapSourceFile[map]} is the current loaded map");
	}
	
	public void Update() {
		
		RenderStaticMap();
		RenderDynamicMap();

		if (Logger.CheckEnable(GameSystems.Renderer)) {
			RenderGeometry(); 
		} 
	}

	void RenderGeometry() {
		// renders all geometries defined in the geometry file
		// even if they are not active

		foreach (var sg in CollisionUtils.CurrentStaticGeometry) {
			for (int geometry = 0; geometry < sg.Value.Count; geometry++) {
				DrawRectangleLinesEx(CollisionUtils.CurrentStaticGeometry[sg.Key][geometry], 3.0f, Color.Red);
			}
		}

		foreach (var dg in CollisionUtils.CurrentDynamicGeometry) {
			for (int geometry = 0; geometry < dg.Value.Count; geometry++) {
				DrawRectangleLinesEx(CollisionUtils.CurrentDynamicGeometry[dg.Key][geometry], 3.0f, Color.Red);
			}
		}
	}

	void RenderStaticMap() {

		for (int i = 0; i < curRootNode.ChildNodes.Count; i++) {
			if (curRootNode.ChildNodes[i].Name == "layer") {
				// layer will have only one child node
				string layer = curRootNode.ChildNodes[i].ChildNodes[0].InnerText; 
				string cleanLayer = Regex.Replace(layer, @"\s+", ""); 

				int layerIndex = 0; 
				int cellCount = 0; 

				while (layerIndex < cleanLayer.Length) {
					string curCell = ""; 
					while (layerIndex < cleanLayer.Length && char.IsDigit(cleanLayer[layerIndex])) {
						curCell += cleanLayer[layerIndex];
						layerIndex++; 
					}
					
					int curCellNumber = int.Parse(curCell); 
					int curCellGID = -1;  
					for (int tsIndex = curTilesetGIDs.Count-1; tsIndex >= 0; tsIndex--) {
						if (curCellNumber >= curTilesetGIDs[tsIndex]) { 
							curCellGID = curTilesetGIDs[tsIndex];
							break; 
						}
					}

					if (curCellGID != -1) {
						int cell = curCellNumber - curCellGID; 
						int colScreen = cellCount % Constants.tileCountRow; 
						int rowScreen = cellCount / Constants.tileCountRow; 
						int colTileset = cell % sourceTilesetMap[curGIDSourceMap[curCellGID]].columns; 
						int rowTileset = cell / sourceTilesetMap[curGIDSourceMap[curCellGID]].columns; 
						
						// looks ugly 
						DrawTexturePro(sourceTilesetMap[curGIDSourceMap[curCellGID]].texture,
							new Rectangle(colTileset * sourceTilesetMap[curGIDSourceMap[curCellGID]].tilewidth, 
								rowTileset * sourceTilesetMap[curGIDSourceMap[curCellGID]].tileheight,
								sourceTilesetMap[curGIDSourceMap[curCellGID]].tilewidth, 
								sourceTilesetMap[curGIDSourceMap[curCellGID]].tileheight),
							new Rectangle(colScreen * MapUtils.ScreenWidth/Constants.tileCountRow, 
								rowScreen * MapUtils.ScreenHeight/Constants.tileCountColumn, 
								MapUtils.ScreenWidth/Constants.tileCountRow, 
								MapUtils.ScreenHeight/Constants.tileCountColumn), 
							new Vector2(0, 0), 
							0f, 
							Color.White
						);
					}

					cellCount++; 
					layerIndex++; 
				}
			}
		} 
	}

	void RenderDynamicMap() {
		foreach (var dg in CollisionUtils.CurrentDynamicGeometry) {
			CollisionUtils.DynamicGeometry tempgeo = dg.Key; // just to assign it 
			CollisionUtils.DynamicGeometry rectgeo = dg.Key;
			for (int geometry = 0; geometry < dg.Value.Count; geometry++) {
				// check if geoemtry is active
				if (CollisionUtils.CurrentDynamicGeometryState[dg.Key][geometry].active) {
					if (tempgeo == CollisionUtils.DynamicGeometry.Switch) {
						tempgeo = CollisionUtils.DynamicGeometry.SwitchOn;
						rectgeo = CollisionUtils.DynamicGeometry.Switch;
					}

					if (tempgeo == CollisionUtils.DynamicGeometry.Door) {
						tempgeo = CollisionUtils.DynamicGeometry.DoorOpen;
						rectgeo = CollisionUtils.DynamicGeometry.Door;
					}

					DrawTexturePro(
						CollisionUtils.DynamicGeometryInfo[tempgeo].texture,
						new Rectangle(0f, 0f, 
							CollisionUtils.DynamicGeometryInfo[tempgeo].length,
							CollisionUtils.DynamicGeometryInfo[tempgeo].height),

						CollisionUtils.CurrentDynamicGeometry[rectgeo][geometry],
						new Vector2(0f, 0f),
						0f,
						Color.White
					);

				} else {
					if (tempgeo == CollisionUtils.DynamicGeometry.Switch) { 
						tempgeo = CollisionUtils.DynamicGeometry.SwitchOff;
						rectgeo = CollisionUtils.DynamicGeometry.Switch;
					}

					if (tempgeo == CollisionUtils.DynamicGeometry.Door) {
						tempgeo = CollisionUtils.DynamicGeometry.DoorClosed;  
						rectgeo = CollisionUtils.DynamicGeometry.Door; 
					}

					DrawTexturePro(
						CollisionUtils.DynamicGeometryInfo[tempgeo].texture,
						new Rectangle(0f, 0f,
							CollisionUtils.DynamicGeometryInfo[tempgeo].length,
							CollisionUtils.DynamicGeometryInfo[tempgeo].height),

						CollisionUtils.CurrentDynamicGeometry[rectgeo][geometry],
						new Vector2(0f, 0f),
						0f,
						Color.White
					);
				}
			}
		}
	}
}; 