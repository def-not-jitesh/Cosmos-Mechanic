/* 
the Renderer will define the object sizes and states for the current 
loaded map.
*/

/*
collision objects in the static part(platforms and walls), have their width 
and height defined in rows and columns.

collision objects in the dynamic part have their width and height defined 
in pixels, and their position defined in the geometry xml file represents 
the bottom left corner of their bounding box.
*/

/*
the state and rectangle for a particular type of object, will kept on the 
same index in the array which maps to their CollisionObject type.
*/

using System; 
using System.IO;
using System.Numerics;
using System.Collections.Generic; 
using Raylib_cs;
using static Raylib_cs.Raylib;

namespace Game.Utility; 

public static class CollisionUtils {

	public enum StaticGeometry {
		Platform, 
		Wall
	} 

	// maybe im better off just treating these geometries as objects
	public enum DynamicGeometry {
		Door,
		Switch,

		// used only when a switch or door needs to be rendered
		DoorOpen,
		DoorClosed,
		SwitchOn,
		SwitchOff,

		Spike,
		Saw
	}

	public struct DynamicGeometryGeneral { // weird name i know, but i cant think of anything better at the moment
		public Texture2D texture;
		public int length;
		public int height;
	};

	public struct DynamicGeometryState {
		// maybe posiiton later for saws and spikesCollisionUtils.CurrentDynamicGeometryState[s][sw].active 
		public bool active; 
		public Vector2 scale;
		public int doorIndex; //door controlled by the switches 
	};

	public static Dictionary<StaticGeometry, List<Rectangle>> CurrentStaticGeometry = 
		new Dictionary<StaticGeometry, List<Rectangle>>(); 
	
	public static Dictionary<DynamicGeometry, List<Rectangle>> CurrentDynamicGeometry = 
		new Dictionary<DynamicGeometry, List<Rectangle>>();

	// textures and states will be defined only for dynamic objects 
	public static Dictionary<DynamicGeometry, List<DynamicGeometryState>> CurrentDynamicGeometryState = 
		new Dictionary<DynamicGeometry, List<DynamicGeometryState>>();
		
	public static Dictionary<DynamicGeometry, DynamicGeometryGeneral> DynamicGeometryInfo = 
		new Dictionary<DynamicGeometry, DynamicGeometryGeneral>();

	public static void Init() {
		foreach (StaticGeometry type in Enum.GetValues<StaticGeometry>()) {
			CurrentStaticGeometry[type] = new List<Rectangle>();
		}

		foreach (DynamicGeometry type in Enum.GetValues<DynamicGeometry>()) {
			/* Lists of SwitchOn, SwitchOfff, DoorClosed, DoorOpen will never have
				an element */
			// so hitting the dictionaries with those keys would never hurt us

			CurrentDynamicGeometry[type] = new List<Rectangle>();
			CurrentDynamicGeometryState[type] = new List<DynamicGeometryState>();
		}

		LoadDynamicTextures();
	}

	static void LoadDynamicTextures() {
		// we should add length and height for the Switch and Door
		// because they are hit when we load geometry
		// the texture is never hit, so we can leave it uninitialized

		DynamicGeometryInfo.Add(DynamicGeometry.Switch, 
			new DynamicGeometryGeneral {
				length = 72, height = 257
			}
		);

		DynamicGeometryInfo.Add(DynamicGeometry.Door, 
			new DynamicGeometryGeneral {
				length = 280, height = 464
			}
		);

		DynamicGeometryInfo.Add(DynamicGeometry.SwitchOn, 
			new DynamicGeometryGeneral {
				texture = LoadTexture(Path.Combine(Constants.basePath, "Assets", "tiles", "png", "Objects", "SwitchOn.png")),
				length = 72, height = 257
			}
		);

		DynamicGeometryInfo.Add(DynamicGeometry.Saw, 
			new DynamicGeometryGeneral {
				texture = LoadTexture(Path.Combine(Constants.basePath, "Assets", "tiles", "png", "Objects", "Saw.png")),
				length = 357, height = 361
			}
		);

		DynamicGeometryInfo.Add(DynamicGeometry.SwitchOff, 
			new DynamicGeometryGeneral {
				texture = LoadTexture(Path.Combine(Constants.basePath, "Assets", "tiles", "png", "Objects", "SwitchOff.png")),
				length = 72, height = 257
			}
		);

		DynamicGeometryInfo.Add(DynamicGeometry.DoorOpen, 
			new DynamicGeometryGeneral {
				texture = LoadTexture(Path.Combine(Constants.basePath, "Assets", "tiles", "png", "Objects", "DoorOpen.png")),
				length = 280, height = 464
			}
		);

		DynamicGeometryInfo.Add(DynamicGeometry.DoorClosed, 
			new DynamicGeometryGeneral {
				texture = LoadTexture(Path.Combine(Constants.basePath, "Assets", "tiles", "png", "Objects", "DoorUnlocked.png")),
				length = 280, height = 464
			}
		);

		DynamicGeometryInfo.Add(DynamicGeometry.Spike,
			new DynamicGeometryGeneral {
				texture = LoadTexture(Path.Combine(Constants.basePath, "Assets", "tiles", "png", "Objects", "Spike.png")),
				length = 256, height = 256
			}
		);
	}

	public static void ClearCurrentGeometries() {
		foreach (StaticGeometry type in Enum.GetValues<StaticGeometry>()) {
			CurrentStaticGeometry[type].Clear();
		}

		foreach (DynamicGeometry type in Enum.GetValues<DynamicGeometry>()) {
			CurrentDynamicGeometry[type].Clear();
			CurrentDynamicGeometryState[type].Clear();
		}
	}
}