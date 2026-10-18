using System; 
using Raylib_cs; 
using static Raylib_cs.Raylib;

using Game.Render; 
using Game.Player; 

namespace Game.Core; 

public class CollisionSystem {

    public int iterations = 3; 
    bool contactX; 
    bool contactYTop; 
    bool contactYBottom; 

    public void detectCollisionWithWorldObjects(float playerX, float playerY, (int, int)[] collisionPoints,
    float entitySpeedX, float entitySpeedY, float deltaTime) {
        for (int iter = 0; iter < iterations && (contactX || contactYTop || contactYBottom); iter++) {
            contactX, contactYTop, contactYBottom = false; 
            float nextMoveX = entitySpeedX * deltaTime; 
            float nextMoveY = entitySpeedY * deltaTime; 

            float originalMoveX, originalMoveY, projectedMoveX, projectedMoveY; 
            originalMoveX = nextMoveX; 
            originalMoveY = nextMoveY; 

            for (int obj = 0; obj < Map.curGeometry.Count && !contactX && !contactYTop && !contactYBottom; obj++) {
                // dir: top=0, bottom=1, left=2, right=3
                for (int dir = 0; dir < 4; dir++) {
                    if (dir == 0 && nextMoveY > 0) continue; 
                    if (dir == 1 && nextMoveY < 0) continue; 
                    if (dir == 2 && nextMoveX > 0) continue; 
                    if (dir == 3 && nextMoveX < 0) continue; 

                    projectedMoveX = (dir >= 2? nextMoveX : 0); 
                    projectedMoveY = (dir < 2? nextMoveY : 0); 

                    Rectangle rect = new Rectangle(Map.curGeometry[obj].row, Map.curGeometry[obj].column, Map.curGeometry[obj].length, Map.curGeometry[obj].height);
                    while (CheckCollisionPointRec(new Vector2(playerX + collisionPoints[dir*2].X + projectedMoveX, 
                    playerY + collisionPoints[dir*2].Y + projectedMoveY), rect) || CheckCollisionPointRec(new Vector2(playerX + collisionPoints[dir*2 + 1].X + projectedMoveX, 
                    playerY + collisionPoints[dir*2 + 1].Y + projectedMoveY), rect)) {
                        
                    }                  
                }
            }
        }
    }

    public void detectCollisionWithSingleObject() {

    }
}