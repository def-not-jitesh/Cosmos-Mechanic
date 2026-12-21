/* the Renderer will define the curGeometry on the screen 
the Collision System will use the current geometry to check for collisions */

using System; 
using System.Collections.Generic; 
using Raylib_cs;

/* TODO:
1) introduce a map which stores the state of every object on the map, 
except platforms.
2) the state should be stored in a struct, and kept in the exact order how 
objects are kept in ObjectBB
*/

namespace Game.Utility; 

public static class CollisionUtils {

	// all rectangles grouped by collision objects
	public enum CollisionObjects {
		Platform,
		Door,
		Switch,
		Wall,
		Fire,
		Lava,
		Spike
	} // all the objects elligible for collision
	// player will have its own rectangle

	public static Dictionary<CollisionObjects, List<Rectangle>> ObjectBB = new(); 
	// object bounding boxes
	// platform width and height are stored as rows and columns
	// any collision object other than platform stores their width and height in pixels 
	/* the topleft y coordinate needs to be calculated for collision objects other than y,
	because of how Tiled(map editor software) places arbitrary images or objects on a map */

	public static void Init() {
		foreach (CollisionObjects type in Enum.GetValues<CollisionObjects>()) {
			ObjectBB[type] = new List<Rectangle>();
		}
	}

	public static void ClearObjectBB() {
		foreach (var obj in ObjectBB) {
			obj.Value.Clear();
		}
	}
}