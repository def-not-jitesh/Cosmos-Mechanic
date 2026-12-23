using System; 
using Raylib_cs; 
using static Raylib_cs.Raylib; 

using Game.Core; 
using Game.Render; 
using Game.Utility; 
using Game.Character; 

public class CosmosMechanic {

	public static void Main() {
		InitWindow(MapUtils.ScreenWidth, MapUtils.ScreenHeight, "cosmos mechanic"); 
		SetTargetFPS(60); 
		// Logger.Enable(GameSystems.Player); 
		// Logger.Enable(GameSystems.Renderer);
		Logger.Enable(GameSystems.CollisionSystem); 
		// Logger.Enable(GameSystems.InputHandler); 

		// initialize objects 
		MapUtils.Init();
		CollisionUtils.Init();
		InputHandler PlayerInputHandler = new InputHandler(); 
		Player player = new Player(); 
		Renderer map = new Renderer(); 
		map.LoadMap(Constants.Room.cockpit);
		CollisionSystem.LoadMapGeometry(Constants.Room.cockpit);

		ToggleFullscreen(); 

		while (!WindowShouldClose() && !player.IsDead) {
			float deltaTime = GetFrameTime();
			BeginDrawing(); 
			ClearBackground(Color.Black); 
			
			map.Update(); 
			player.Update(deltaTime, PlayerInputHandler); 

			EndDrawing(); 
		}

		CloseWindow(); 
	}
}