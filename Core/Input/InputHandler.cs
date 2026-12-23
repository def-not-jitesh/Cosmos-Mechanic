/* instead of the player, there must be a base game entity class
the base entity object should be passed to Command derived classes
due to this the user is able to control not just the player, but any game entity */

using System; 
using System.Collections.Generic;
using Raylib_cs; 
using static Raylib_cs.Raylib; 

using Game.Utility; 
using Game.Character; 

namespace Game.Core; 

public class Command {
	public virtual void execute(Player p) {
		p.OnInput(Player.PlayerAction.Idle);
	}
}

public class JumpCommand : Command {
	public override void execute(Player p) {
		p.OnInput(Player.PlayerAction.Jump);
	}
}

public class RunCommand : Command {
	public bool RunRight = true;
	public override void execute(Player p) {
		if (RunRight) p.OnInput(Player.PlayerAction.FaceRight);
		else p.OnInput(Player.PlayerAction.FaceLeft);
	}
}

public class SwitchGravityCommand : Command {
	public override void execute(Player p) {
		p.OnInput(Player.PlayerAction.SwitchGravity);
	}
}

public class IdleCommand : Command {
	public override void execute(Player p) {
		p.OnInput(Player.PlayerAction.Idle);
	}
}

public class InteractCommand : Command {
	public override void execute(Player p) {
		p.OnInput(Player.PlayerAction.Interact);
	}
}

public class InputHandler {
	
	struct InputButtons {
		public KeyboardKey JumpButton;
		public KeyboardKey RunLeftButton;
		public KeyboardKey RunRightButton; 
		public KeyboardKey SwitchGravityButton;
		public KeyboardKey InteractButton;
	}; // player is able to map different maps to these inputs 

	InputButtons Buttons;
	JumpCommand CJump;
	RunCommand CRun; 
	SwitchGravityCommand CSwitchGravity;
	IdleCommand CIdle;
	InteractCommand CInteract;

	List<Command> commands;

	public InputHandler() {
		Buttons = new InputButtons(); 
		Buttons.JumpButton = KeyboardKey.W;
		Buttons.SwitchGravityButton = KeyboardKey.Q;
		Buttons.RunLeftButton = KeyboardKey.A;
		Buttons.RunRightButton = KeyboardKey.D;
		Buttons.InteractButton = KeyboardKey.I;

		CJump = new JumpCommand();  
		CRun = new RunCommand();  
		CSwitchGravity = new SwitchGravityCommand();  
		CIdle = new IdleCommand();
		CInteract = new InteractCommand();

		commands = new List<Command>();

		Logger.Log(GameSystems.InputHandler, "input handler initialized");
	}

	public List<Command> Update() {
		commands.Clear();

		if (IsKeyDown(Buttons.RunLeftButton)) {
			Logger.Log(GameSystems.InputHandler, "RunLeft Button pressed");
			CRun.RunRight = false;
			commands.Add(CRun);
		}

		if (IsKeyDown(Buttons.RunRightButton)) {
			Logger.Log(GameSystems.InputHandler, "RunRight Button pressed");
			CRun.RunRight = true;
			commands.Add(CRun);
		}
		
		if (IsKeyDown(Buttons.JumpButton)) {
			Logger.Log(GameSystems.InputHandler, "Jump Button pressed");
			commands.Add(CJump);
		}

		if (IsKeyDown(Buttons.SwitchGravityButton)) {
			Logger.Log(GameSystems.InputHandler, "SwitchGravity Button pressed");
			commands.Add(CSwitchGravity);
		}

		if (IsKeyDown(Buttons.InteractButton)) {
			Logger.Log(GameSystems.InputHandler, "Interact Button pressed");
			commands.Add(CInteract);
		}

		if (commands.Count == 0) {
			commands.Add(CIdle);
		}

		return commands;
	}
}