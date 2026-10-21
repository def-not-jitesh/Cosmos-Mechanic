/* every entity which needs to check for collision detection must have a list of collision points.
    it should have 2 collision points on each face, making that a total of 8 collision points.
    we are implementing 8 collision points because of accurate collision detection. */

using System; 
using Raylib_cs; 
using static Raylib_cs.Raylib;

using Game.Render; 
using Game.Player; 

namespace Game.Core; 

public class CollisionSystem {

    public int iterations = 3; 

    public void detectCollisionWithWorldObjects(float entityX, float entityY, (int, int)[] collisionPoints,
    float entitySpeedX, float entitySpeedY, float deltaTime) {
        bool contactX; 
        bool contactYTop; 
        bool contactYBottom; 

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

                    Rectangle rect = new Rectangle(Utils.screenHeight/Constants.tileCountColumn * Map.curGeometry[obj].row,
                        Utils.screenWidth/Constants.tileCountRow * Map.curGeometry[obj].column,
                        Map.curGeometry[obj].length, Map.curGeometry[obj].height);

                    while (CheckCollisionPointRec(new Vector2(entityX + collisionPoints[dir*2].X + projectedMoveX, 
                    entityY + collisionPoints[dir*2].Y + projectedMoveY), rect) || CheckCollisionPointRec(new Vector2(entityX + collisionPoints[dir*2 + 1].X + projectedMoveX, 
                    entityY + collisionPoints[dir*2 + 1].Y + projectedMoveY), rect)) {
                        // adjusting movement based on which face is colliding 
                        if (dir == 0) projectedMoveY--; 
                        if (dir == 1) projectedMoveY++; 
                        if (dir == 2) projectedMoveX--; 
                        if (dir == 3) projectedMoveX++; 
                    } 

                    if (dir == 0 || dir == 1) nextMoveX = projectedMoveX;
                    if (dir == 2 || dir == 3) nextMoveY = projectedMoveY;
                }
            }

            if (nextMoveY > originalMoveY && originalMoveY < 0) contactYTop = true; 
            else if (nextMoveY < originalMoveY && originalMoveY > 0) contactYBottom = true; 
            else if (Maths.Abs(nextMoveX - originalMoveX) > 0.01f) contactX = true; 
        }
    }

    // in future, we might have a lot of colliding objects. such that they are stored in different arrays
    // the entity might want to check collision with a paritcular kind of object.
    public void detectCollisionWithSingleObject(); 
}