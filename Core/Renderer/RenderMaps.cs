/* there are two types of tilesets, the objects and normal tilesets
 * normal tilesets have one image source 
 * but the object tilsets are a collection of images of different sizes */	

/* the cell will be rendered according to which tileset it belongs
 * the normal tileset has a single image child, while the object tileset does not */

/* every geometry is basically a rectangle which has some starting point.
	maybe what kind of tileset or asset it uses has some significance in the future, 
	which is why every geometry has a GeometryType field. */

/* TODO: 
1) seperate out static rendering and dynamic rendering
2) swap out textures for the switch and its door when the player
	interacts with the switch 
3) loadMapGeometry() should also populate the object state map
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
		public Texture2D texture; // for normal tilesets 
		public List<Texture2D> objectImageTextures; // for object tilesets
		public List<(int imageWidth, int imageHeight)> objectImageSizes; // size for every image in object tilesets
	}; 

	// needed at the start of the game 
	Dictionary<string, Tileset> sourceTilesetMap; 

	// changed after a new map is loaded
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
			if (curRoot.ChildNodes[0].Name != "image") {
				curTileset.objectImageTextures = new List<Texture2D>(); 
				curTileset.objectImageSizes = new List<(int imageWidth, int imageHeight)>(); 

				// starting from 1 because first child is "grid" in object tilesets 
				for (int childIndex = 1; childIndex < curRoot.ChildNodes.Count; childIndex++) {
					string tilesetSource = curRoot.ChildNodes[childIndex].ChildNodes[0].Attributes[0].Value;
					string trimmedSource = Regex.Replace(tilesetSource, @"^\.\./", ""); 
					string[] object_parts = trimmedSource.Split('/');
					object_parts = object_parts.Prepend("Assets").ToArray(); 
					object_parts = object_parts.Prepend(Constants.basePath).ToArray(); 

					curTileset.objectImageTextures.Add(LoadTexture(Path.Combine(object_parts))); 
					curTileset.objectImageSizes.Add((int.Parse(curRoot.ChildNodes[childIndex].ChildNodes[0].Attributes[1].Value), 
							int.Parse(curRoot.ChildNodes[childIndex].ChildNodes[0].Attributes[2].Value))); 
				}
				
			} else {
				
				string tilesetSource = curRoot.ChildNodes[0].Attributes[0].Value; 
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
			}

			sourceTilesetMap.Add(MapUtils.tilesetSourceFiles[sourceIndex], curTileset); 
		}

		Logger.Log(GameSystems.Renderer, "all tilesets are loaded"); 
	}

	public void LoadMap(Constants.Room map) {
		curGIDSourceMap.Clear(); 
		curTilesetGIDs.Clear(); 
		CollisionUtils.ClearObjectBB(); 

		string path = Path.Combine(Constants.basePath, "Assets", "Maps", MapUtils.roomMapSourceFile[map]); 
		XmlDocument doc = new XmlDocument(); 
		try { doc.Load(path); }
		catch (System.IO.FileNotFoundException) {
			Console.WriteLine(MapUtils.roomMapSourceFile[map] + ": file not found"); 
		}
		
		curRootNode = doc.DocumentElement; 

		for (int childIndex = 0; childIndex < curRootNode.ChildNodes.Count; childIndex++) {
			if (curRootNode.ChildNodes[childIndex].Name == "tileset") {
				string source = curRootNode.ChildNodes[childIndex].Attributes[1].Value;
				curGIDSourceMap.Add(int.Parse(curRootNode.ChildNodes[childIndex].Attributes[0].Value), source); 
				curTilesetGIDs.Add(int.Parse(curRootNode.ChildNodes[childIndex].Attributes[0].Value)); 
			}
		}

		Logger.Log(GameSystems.Renderer, $"{MapUtils.roomMapSourceFile[map]} is the current loaded map");

		loadMapGeometry(); 
	}
	
	void loadMapGeometry() {
		string source = "";
		for (int childIndex = 0; childIndex < curRootNode.ChildNodes.Count; childIndex++) {
			if (curRootNode.ChildNodes[childIndex].Name == "geometry") {
				source = curRootNode.ChildNodes[childIndex].Attributes[0].Value; 
				break; 
			}
		}

		XmlDocument geometryDoc = new XmlDocument(); 
		try { geometryDoc.Load(Path.Combine(Constants.basePath, "Assets", "MapGeometry", source)); } 
		catch (System.IO.FileNotFoundException) {
			Console.WriteLine(source + ": file not found"); 
		}

		XmlNode rootNode = geometryDoc.DocumentElement; 

		for (int childIndex = 0; childIndex < rootNode.ChildNodes.Count; childIndex++) {
            // the attributes are always in the same order for a geometry 
			// each geometry will be assigned a bounding box
			string geometryType = rootNode.ChildNodes[childIndex].Attributes[0].Value;
			int tileNumber = int.Parse(rootNode.ChildNodes[childIndex].Attributes[1].Value); 
			float x = (tileNumber % Constants.tileCountRow) * MapUtils.ScreenWidth/Constants.tileCountRow; 
			float y = (tileNumber / Constants.tileCountRow) * MapUtils.ScreenHeight/Constants.tileCountColumn; 
			int length = int.Parse(rootNode.ChildNodes[childIndex].Attributes[2].Value); 
			int height = int.Parse(rootNode.ChildNodes[childIndex].Attributes[3].Value); 

			switch (geometryType) {
				// access objectBB
				case "Platform":
					CollisionUtils.ObjectBB[CollisionUtils.CollisionObjects.Platform].Add(
						new Rectangle(x, y, length * MapUtils.ScreenWidth/Constants.tileCountRow,
							height * MapUtils.ScreenHeight/Constants.tileCountColumn)
					);
					break;
				case "Switch":
					CollisionUtils.ObjectBB[CollisionUtils.CollisionObjects.Switch].Add(
						new Rectangle(x, y + MapUtils.ScreenHeight/Constants.tileCountColumn - height,
						length, height)
					);
					break; 
				case "Door":
					CollisionUtils.ObjectBB[CollisionUtils.CollisionObjects.Switch].Add(
						new Rectangle(x, y + MapUtils.ScreenHeight/Constants.tileCountColumn - height,
						length, height)
					);
					break; 
				case "Spike":
					CollisionUtils.ObjectBB[CollisionUtils.CollisionObjects.Switch].Add(
						new Rectangle(x, y + MapUtils.ScreenHeight/Constants.tileCountColumn - height,
						length, height)
					);
					break; 
				case "Lava":
					CollisionUtils.ObjectBB[CollisionUtils.CollisionObjects.Switch].Add(
						new Rectangle(x, y + MapUtils.ScreenHeight/Constants.tileCountColumn - height,
						length, height)
					);
					break; 
			}
		}

		Logger.Log(GameSystems.Renderer, $"geometry for {source} is loaded"); 
	}

	void renderGeometry() {
		foreach (var geometryType in CollisionUtils.ObjectBB) {
			for (int geometry = 0; geometry < geometryType.Value.Count; geometry++) {
				DrawRectangle((int)CollisionUtils.ObjectBB[geometryType.Key][geometry].X, 
				(int)CollisionUtils.ObjectBB[geometryType.Key][geometry].Y, 
				(int)CollisionUtils.ObjectBB[geometryType.Key][geometry].Width, 
				(int)CollisionUtils.ObjectBB[geometryType.Key][geometry].Height, Color.Red); 
			}
		}
	}

	public void update() {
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
						if (sourceTilesetMap[curGIDSourceMap[curCellGID]].root.ChildNodes[0].Name == "image") {
							int colTileset = cell % sourceTilesetMap[curGIDSourceMap[curCellGID]].columns; 
							int rowTileset = cell / sourceTilesetMap[curGIDSourceMap[curCellGID]].columns; 
							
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
									Color.White);
							
						} else {
							
							float destX = colScreen * MapUtils.ScreenWidth/Constants.tileCountRow; 
							float destY = (rowScreen * MapUtils.ScreenHeight/Constants.tileCountColumn) + MapUtils.ScreenHeight/Constants.tileCountColumn - sourceTilesetMap[curGIDSourceMap[curCellGID]].objectImageSizes[cell].imageHeight; 

							DrawTexturePro(sourceTilesetMap[curGIDSourceMap[curCellGID]].objectImageTextures[cell], 
								new Rectangle(0f, 0f,
								       	sourceTilesetMap[curGIDSourceMap[curCellGID]].objectImageSizes[cell].imageWidth, 
									sourceTilesetMap[curGIDSourceMap[curCellGID]].objectImageSizes[cell].imageHeight), 
								new Rectangle(destX, destY, 
									sourceTilesetMap[curGIDSourceMap[curCellGID]].objectImageSizes[cell].imageWidth, 
									sourceTilesetMap[curGIDSourceMap[curCellGID]].objectImageSizes[cell].imageHeight), 
								new Vector2(0, 0), 
								0f, 
								Color.White);  
						}
					}

					cellCount++; 
					layerIndex++; 
				}
			}
		} 

		if (Logger.CheckEnable(GameSystems.Renderer)) {
			renderGeometry(); 
		} 
	}
}; 