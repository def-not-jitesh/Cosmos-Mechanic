using System; 
using System.Numerics;
using Raylib_cs; 
using static Raylib_cs.Raylib;

using Game.Utility;
using Game.Render; 
using Game.Character; 

/* TODO: 
1) notify the renderer if player collides with a switch,
*/

namespace Game.Core; 

public static class CollisionSystem {
// some sort of GameEntity base object should be given to the collision system
// to account for any kind of entity asking for collision resolves 
// but for now Player is fine, since we do not have any other entities 

    public static void detectCollisionWithWorldObjects(Player p) {
        // check AABB overlap of the player with every object in the world 
        foreach (var geometryType in CollisionUtils.ObjectBB) {
            for (int geometry = 0; geometry < geometryType.Value.Count; geometry++) {
                if (CheckCollisionRecs(p.PlayerBB, geometryType.Value[geometry])) {
                    switch (geometryType.Key) {
                        case CollisionUtils.CollisionObjects.Lava:
                        case CollisionUtils.CollisionObjects.Spike:
                        case CollisionUtils.CollisionObjects.Fire:
                            Logger.Log(GameSystems.CollisionSystem, $"player collided with {geometryType.Key}");
                            p.IsDead = true;
                            break;
                        case CollisionUtils.CollisionObjects.Platform:
                        case CollisionUtils.CollisionObjects.Door:
                        case CollisionUtils.CollisionObjects.Switch:
                        case CollisionUtils.CollisionObjects.Wall:
                            Logger.Log(GameSystems.CollisionSystem, $"player collided with {geometryType.Key}");
                            break;
                    }

                    // resolving collision
                    Rectangle overlap = GetCollisionRec(p.PlayerBB, geometryType.Value[geometry]); 
                    if (overlap.Width > overlap.Height) {
                        // coming down or going up
                        bool playerAbove = p.PlayerBB.Y < geometryType.Value[geometry].Y;
                        float push = playerAbove ? -overlap.Height : overlap.Height;
                        p.Position += new Vector2(0f, push);
                        if (push * p.GravityDirection < 0f) p.OnGround = true;
                        // p.VelocityVertical = 0f;
                    } else {
                        // going left or right 
                        bool playerLeft = p.PlayerBB.X < geometryType.Value[geometry].X;
                        float push = playerLeft ? -overlap.Width : overlap.Width;
                        p.Position += new Vector2(push, 0f);
                    }
                    // i hope this resolves the collision 
                }
            }
        }
    }
}