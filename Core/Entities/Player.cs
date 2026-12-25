using System;
using System.Numerics;
using System.Collections.Generic;
using System.IO;
using Raylib_cs;
using static Raylib_cs.Raylib;

using Game.Utility;
using Game.Core;

namespace Game.Character;

public interface IPlayerState {
    void Enter(Player p, Player.PlayerAction action);
    void HandleInput(Player p, Player.PlayerAction action);
    void Update(Player p, float deltaTime);
    void Exit();
}

public sealed class Idle : IPlayerState {
    public void Enter(Player p, Player.PlayerAction action) {
        Logger.Log(GameSystems.Player, "entered idle state");
        p.CurrentFrameCount = 0;
    }

    public void HandleInput(Player p, Player.PlayerAction action) {
        switch (action) {
            case Player.PlayerAction.FaceLeft:
            case Player.PlayerAction.FaceRight:
                p.VelocityHorizontal = p.SpeedHorizontal;
                p.ChangeState(new Run(), action);
                break;

            case Player.PlayerAction.Jump:
                p.ChangeState(new Jump(), action);
                break;

            case Player.PlayerAction.Idle:
            case Player.PlayerAction.SwitchGravity:
                break;
        }
    }

    public void Update(Player p, float deltaTime) {
        p.DrawCurrentFrame(Player.PlayerState.Idle);
    }

    public void Exit() {
        Logger.Log(GameSystems.Player, "leaving idle state");
    }
}

public sealed class Run : IPlayerState {
    public void Enter(Player p, Player.PlayerAction action) {
        p.CurrentFrameCount = 0;
        SetDirection(p, action);
        Logger.Log(GameSystems.Player,
            p.HorizontalDirection < 0 ? "entered running state, facing left" : "entered running state, facing right");
    }

    public void HandleInput(Player p, Player.PlayerAction action) {
        switch (action) {
            case Player.PlayerAction.FaceLeft:
            case Player.PlayerAction.FaceRight:
                p.VelocityHorizontal = p.SpeedHorizontal;
                SetDirection(p, action);
                break;

            case Player.PlayerAction.Jump:
                p.ChangeState(new Jump(), action);
                break;

            case Player.PlayerAction.Idle:
                p.ChangeState(new Idle(), action);
                break;

            case Player.PlayerAction.SwitchGravity:
                break;
        }
    }

    public void Update(Player p, float deltaTime) {
        if (p.OnGround) p.DrawCurrentFrame(Player.PlayerState.Run);
        else p.DrawCurrentFrame(Player.PlayerState.Idle);
    }

    public void Exit() {
        Logger.Log(GameSystems.Player, "leaving running state");
    }

    private static void SetDirection(Player p, Player.PlayerAction action) {
        if (action == Player.PlayerAction.FaceLeft)
            p.HorizontalDirection = -1;
        else if (action == Player.PlayerAction.FaceRight)
            p.HorizontalDirection = 1;
    }
}

public sealed class Jump : IPlayerState {
    public void Enter(Player p, Player.PlayerAction action) {
        p.CurrentFrameCount = 0;

        // launch opposite to the current gravity direction.
        p.VelocityVertical = -p.JumpSpeed * p.GravityDirection;
        p.OnGround = false;

        Logger.Log(GameSystems.Player, "entered jump state");
    }

    public void HandleInput(Player p, Player.PlayerAction action) {
        // allow horizontal direction changes while airborne.
        if (action == Player.PlayerAction.FaceLeft) {
            p.HorizontalDirection = -1;
            p.VelocityHorizontal = p.SpeedHorizontal;
        } else if (action == Player.PlayerAction.FaceRight) {
            p.HorizontalDirection = 1;
            p.VelocityHorizontal = p.SpeedHorizontal;
        }
    }

    public void Update(Player p, float deltaTime) {
        // Player.Update performs physics and collision before this state update.
        if (p.OnGround) {
            p.ChangeState(new Idle(), Player.PlayerAction.Idle);
            return;
        }

        p.DrawCurrentFrame(Player.PlayerState.Jump);
    }

    public void Exit() {
        Logger.Log(GameSystems.Player, "leaving jump state");
    }
}

public sealed class Player {
    public enum PlayerAction {
        Idle,
        Jump,
        FaceLeft,
        FaceRight,
        SwitchGravity,
        Interact
    }

    public enum PlayerState {
        Idle,
        Run,
        Jump,
        Death
    }

    private const float MaxVerticalVelocity = 2000f;
    private const float InteractCoolDown = 0.5f;
    private const float OffsetRightBB = 20.0f;
    private const float OffsetLeftBB = 70.0f;

    public PlayerState State { get; private set; }
    public IPlayerState StateObject { get; private set; }

    public bool IsDead { get; set; }
    public bool OnGround { get; set; }
    public int CurrentFrameCount { get; set; }
    
    public float SpeedHorizontal { get; set; } 
    public float VelocityHorizontal { get; set; } // can be either SpeedHorizontal or 0
    public float VelocityVertical { get; set; } // can be anything because player accelerates in Y direction
    public float JumpSpeed { get; private set; }

    public int HorizontalDirection { get; set; }
    public int GravityDirection { get; private set; }

    private float ScalePlayer { get; set; }
    private float FrameTimeCount { get; set; }
    private float InteractTimeCount { get; set; }

    public Vector2 Position { get; set; }
    private Vector2 Size { get; set; }

    private Dictionary<PlayerState, int> StateFrameCount { get; }
    private Dictionary<PlayerState, Texture2D> StateTexture { get; }

    public Rectangle PlayerBB { 
        get {
            if (HorizontalDirection > 0) 
                return new Rectangle(Position.X + OffsetRightBB, Position.Y,
                    Size.X * (ScalePlayer-2), Size.Y * ScalePlayer); 
            else 
                return new Rectangle(Position.X + OffsetLeftBB, Position.Y,
                    Size.X * (ScalePlayer-2), Size.Y * ScalePlayer); 
        }
    } 

    public Player() {
        StateObject = new Idle();
        State = PlayerState.Idle;

        SpeedHorizontal = 400f;
        VelocityHorizontal = 0f;
        VelocityVertical = 0f;
        JumpSpeed = 600f;

        HorizontalDirection = 1;
        GravityDirection = 1;

        Position = new Vector2(100f, 100f);
        Size = new Vector2(48f, 48f);
        ScalePlayer = 3f;

        OnGround = false;

        StateFrameCount = new Dictionary<PlayerState, int> {
            [PlayerState.Idle] = 4,
            [PlayerState.Run] = 6,
            [PlayerState.Jump] = 4,
            [PlayerState.Death] = 6
        };

        StateTexture = new Dictionary<PlayerState, Texture2D>();

        string characterPath = Path.Combine(Constants.basePath, "Assets", "characters", "cyborg");
        Logger.Log(GameSystems.Player, characterPath);

        StateTexture.Add(PlayerState.Idle, LoadTexture(Path.Combine(characterPath, "Cyborg_idle.png")));
        StateTexture.Add(PlayerState.Run, LoadTexture(Path.Combine(characterPath, "Cyborg_run.png")));
        StateTexture.Add(PlayerState.Jump, LoadTexture(Path.Combine(characterPath, "Cyborg_jump.png")));
        StateTexture.Add(PlayerState.Death, LoadTexture(Path.Combine(characterPath, "Cyborg_death.png")));

        Logger.Log(GameSystems.Player, "player is initialized");
    }

    public void ChangeState(IPlayerState nextState, PlayerAction action) {
        if (nextState == null)
            throw new ArgumentNullException(nameof(nextState));

        StateObject?.Exit();
        StateObject = nextState;
        if (action == PlayerAction.Idle) State = PlayerState.Idle;
        if (action == PlayerAction.FaceLeft || action == PlayerAction.FaceRight) State = PlayerState.Run;
        if (action == PlayerAction.Jump) State = PlayerState.Jump;
        StateObject.Enter(this, action);
    }

    public void OnInput(PlayerAction action) {
        if (action == PlayerAction.SwitchGravity) {
            if (OnGround) {
                GravityDirection *= -1;
                OnGround = false;

                Logger.Log(GameSystems.Player, GravityDirection > 0 ? "normal gravity state" : "anti-gravity state");
            }

            return;
        }

        if (action == PlayerAction.Interact && InteractTimeCount >= InteractCoolDown) {
            // right now, player can only interact with switches 
            /* maybe later we can ask the collision system which object is the 
            player colliding with, which would be the object the player wants 
            to interact with */

            (bool pressed, bool opened) ret = 
                CollisionSystem.DetectCollisionWithSwitches(this); 

            if (ret.pressed) {
                if (ret.opened) Logger.Log(GameSystems.Player, "player opened a door");
                else Logger.Log(GameSystems.Player, "player closed a door");
            }

            InteractTimeCount = 0f;
        }

        StateObject.HandleInput(this, action);
    }

    public void Update(float deltaTime, InputHandler inputHandler) {
        foreach (var command in inputHandler.Update()) {
            command.execute(this);
        }

        VelocityVertical += Constants.gravity * GravityDirection * deltaTime;
        VelocityVertical = Math.Clamp(VelocityVertical, -MaxVerticalVelocity, MaxVerticalVelocity);
        Position += new Vector2(VelocityHorizontal * HorizontalDirection * deltaTime, 
            VelocityVertical * deltaTime);

        OnGround = false;
        CollisionSystem.DetectCollisionWithWorldObjects(this);

        if (OnGround) VelocityVertical = 0f;

        FrameTimeCount += deltaTime;
        while (FrameTimeCount >= Constants.frameTime) {
            CurrentFrameCount++;
            FrameTimeCount -= Constants.frameTime;
        } // just being precise with FrameTimeCount and not setting it to 0 

        InteractTimeCount += deltaTime;

        StateObject.Update(this, deltaTime);

        VelocityHorizontal = 0f;
        // player pressing A or D, will automatically set VelocityHorizontal 
    }

    public void DrawCurrentFrame(PlayerState state) {
        int frameCount = StateFrameCount[state];
        int frame = frameCount > 0 ? CurrentFrameCount % frameCount : 0;

        Rectangle source = new Rectangle(frame * Size.X, 0f, HorizontalDirection * Size.X, GravityDirection * Size.Y);
        Rectangle destination = new Rectangle(Position.X, Position.Y, Size.X * ScalePlayer, Size.Y * ScalePlayer);

        DrawTexturePro(StateTexture[state], source, destination, new Vector2(0f, 0f), 0f, Color.White);
        if (Logger.CheckEnable(GameSystems.Player)) 
            DrawRectangleLinesEx(PlayerBB, 1.0f, Color.Red);
    }
}