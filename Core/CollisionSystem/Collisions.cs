using System; 
using System.Numerics;
using System.Xml;
using Raylib_cs; 
using static Raylib_cs.Raylib;

using Game.Utility;
using Game.Render; 
using Game.Character; 

namespace Game.Core; 

public static class CollisionSystem {
	// some sort of GameEntity base object should be given to the collision system
	// to account for any kind of entity asking for collision resolves 
	// but for now Player is fine, since we do not have any other entities 

    public static void DetectCollisionWithWorldObjects(Player p) {
		DetectCollisionWithStaticGeometry(p);
		CollisionUtils.DynamicGeometry? geometry = 
			DetectCollisionWithDynamicGeometry(p);

		if (geometry != null) {
			Logger.Log(GameSystems.CollisionSystem, 
				$"player died due to collision with {geometry}");
		}
    }

	public static (bool pressed, bool opened) DetectCollisionWithSwitches(Player p) {
		CollisionUtils.DynamicGeometry s = CollisionUtils.DynamicGeometry.Switch;
		CollisionUtils.DynamicGeometry d = CollisionUtils.DynamicGeometry.Door;
		(bool pressed, bool opened) ret = (false, false);
		for (int sw = 0; sw < CollisionUtils.CurrentDynamicGeometry[s].Count; sw++) {
			if (CheckCollisionRecs(p.PlayerBB, CollisionUtils.CurrentDynamicGeometry[s][sw])) {
				ret.pressed = true;
				if (CollisionUtils.CurrentDynamicGeometryState[s][sw].active) ret.opened = false;
				else ret.opened = true;

				var switchStates = CollisionUtils.CurrentDynamicGeometryState[s];
				var st = switchStates[sw];
				int dIndex = st.doorIndex;
				st.active = !st.active;
				switchStates[sw] = st;

				var doorStates = CollisionUtils.CurrentDynamicGeometryState[d];
				var dt = doorStates[dIndex];
				dt.active = !dt.active;
				doorStates[dIndex] = dt;

				return ret;
			}
		}

		return ret;
	}

	static void DetectCollisionWithStaticGeometry(Player p) {
		foreach (var sg in CollisionUtils.CurrentStaticGeometry) {
            for (int geometry = 0; geometry < sg.Value.Count; geometry++) {
                if (CheckCollisionRecs(p.PlayerBB, sg.Value[geometry])) {
                    Logger.Log(GameSystems.CollisionSystem, $"player collided with {sg.Key}");
                }

				ResolveCollision(p, p.PlayerBB, sg.Value[geometry]);
            }
        }
	}

	static CollisionUtils.DynamicGeometry? DetectCollisionWithDynamicGeometry(Player p) {
		// detecting collision with dynamic geometries that can kill the player
		// which are spikes and saws

		CollisionUtils.DynamicGeometry sw = CollisionUtils.DynamicGeometry.Saw;
		CollisionUtils.DynamicGeometry sp = CollisionUtils.DynamicGeometry.Spike;

		for (int saw = 0; saw < CollisionUtils.CurrentDynamicGeometry[sw].Count; saw++) {
			if (CheckCollisionRecs(p.PlayerBB, CollisionUtils.CurrentDynamicGeometry[sw][saw])) {
				p.IsDead = true;
				return CollisionUtils.DynamicGeometry.Saw;
			}
		}

		for (int spike = 0; spike < CollisionUtils.CurrentDynamicGeometry[sp].Count; spike++) {
			if (CheckCollisionRecs(p.PlayerBB, CollisionUtils.CurrentDynamicGeometry[sp][spike])) {
				p.IsDead = true;
				return CollisionUtils.DynamicGeometry.Spike;
			}
		}

		return null;
	}

	static void ResolveCollision(Player p, Rectangle playerRect, Rectangle geometry) {
		Rectangle overlap = GetCollisionRec(playerRect, geometry); 
		if (overlap.Width > overlap.Height) {
			// coming down or going up
			bool playerAbove = playerRect.Y < geometry.Y;
			float push = playerAbove ? -overlap.Height : overlap.Height;
			p.Position += new Vector2(0f, push);
			if (push * p.GravityDirection < 0f) p.OnGround = true;

		} else {
			// going left or right 
			bool playerLeft = p.PlayerBB.X < geometry.X;
			float push = playerLeft ? -overlap.Width : overlap.Width;
			p.Position += new Vector2(push, 0f);
		}
	}

	public static void LoadMapGeometry(Constants.Room map) {

		CollisionUtils.ClearCurrentGeometries(); 

		string path = Path.Combine(Constants.basePath, "Assets", "Maps", MapUtils.roomMapSourceFile[map]); 
		XmlDocument doc = new XmlDocument(); 
		try { doc.Load(path); }
		catch (System.IO.FileNotFoundException) {
			Console.WriteLine(MapUtils.roomMapSourceFile[map] + ": file not found"); 
		}

		XmlNode curRootNode = doc.DocumentElement; 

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
		// root node of the map's geometry file

		for (int childIndex = 0; childIndex < rootNode.ChildNodes.Count; childIndex++) {
			// the order in which the attributes should be defined in the geometry file are 
			// geometryType, tileNumber, length, height (dont need length and height for dynamic objects)
			string geometryType = rootNode.ChildNodes[childIndex].Attributes[0].Value;
			int tileNumber = int.Parse(rootNode.ChildNodes[childIndex].Attributes[1].Value); 
			float x = (tileNumber % Constants.tileCountRow) * MapUtils.ScreenWidth/Constants.tileCountRow; 
			float y = (tileNumber / Constants.tileCountRow) * MapUtils.ScreenHeight/Constants.tileCountColumn; 

			switch (geometryType) {
				case "Platform":
					AddStaticGeometry(rootNode, childIndex, 
						CollisionUtils.StaticGeometry.Platform, x, y);
					break;

				case "Wall":
					AddStaticGeometry(rootNode, childIndex, 
						CollisionUtils.StaticGeometry.Wall, x, y);
					break;

				case "Switch":
					AddDynamicGeometry(rootNode, childIndex, 
						CollisionUtils.DynamicGeometry.Switch, x, y, 1f, 1f, true);
					break; 

				case "Spike":
					AddDynamicGeometry(rootNode, childIndex,
						CollisionUtils.DynamicGeometry.Spike, x, y, 0.9f, 0.6f, true);
					break; 

				case "Saw":
					AddDynamicGeometry(rootNode, childIndex, 
						CollisionUtils.DynamicGeometry.Saw, x, y, 0.9f, 0.9f, true);
					break; 

				case "Door":
					AddDynamicGeometry(rootNode, childIndex,
						CollisionUtils.DynamicGeometry.Door, x, y, 0.9f, 0.9f, false);
					break; 
			}
		}

		Logger.Log(GameSystems.CollisionSystem, $"geometry for {source} is loaded"); 
	}

	static void AddStaticGeometry(XmlNode rootNode, int childIndex,
		CollisionUtils.StaticGeometry geometry, float xpos, float ypos) {

		int length_tiles = int.Parse(rootNode.ChildNodes[childIndex].Attributes[2].Value); 
		int height_tiles = int.Parse(rootNode.ChildNodes[childIndex].Attributes[3].Value); 

		// subtracting 10px from length of platforms to make the collision seem more realistic 
		float length = length_tiles * MapUtils.ScreenWidth/Constants.tileCountRow - 10f;
		float height = height_tiles * MapUtils.ScreenHeight/Constants.tileCountColumn;

		CollisionUtils.CurrentStaticGeometry[geometry].Add(new Rectangle(xpos, ypos, length, height));
		Logger.Log(GameSystems.CollisionSystem, 
			$"static geometry {geometry} added");
	}

	static void AddDynamicGeometry(XmlNode rootNode, int childIndex, CollisionUtils.DynamicGeometry geometry, 
		float xpos, float ypos, float xscale, float yscale, bool isActive) {

		int length = CollisionUtils.DynamicGeometryInfo[geometry].length;
		int height = CollisionUtils.DynamicGeometryInfo[geometry].height;

		// store the rectangle 
		CollisionUtils.CurrentDynamicGeometry[geometry].Add(
			new Rectangle(xpos, ypos + MapUtils.ScreenHeight/Constants.tileCountColumn - height,
			length * xscale, height * yscale)
		);

		// store the state 
		int index = 0;
		if (geometry == CollisionUtils.DynamicGeometry.Switch || 
			geometry == CollisionUtils.DynamicGeometry.Door) {

			string state = rootNode.ChildNodes[childIndex].Attributes[2].Value; 
			isActive = state == "On" ? true : false;

			if (geometry == CollisionUtils.DynamicGeometry.Switch) {
				CollisionUtils.DynamicGeometry sw = CollisionUtils.DynamicGeometry.Switch;
				index = CollisionUtils.CurrentDynamicGeometry[sw].Count - 1;
			}
		}

		CollisionUtils.CurrentDynamicGeometryState[geometry].Add(
		new CollisionUtils.DynamicGeometryState {
			active = isActive,
			scale = new Vector2(xscale, yscale), 
			doorIndex = index // other geometries will have index value of 0
			// this is dangerous i should fix this later
		});

		Logger.Log(GameSystems.CollisionSystem, 
			$"dynamic geometry {geometry} added");
	}
}