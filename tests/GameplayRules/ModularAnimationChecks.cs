using System;
using System.Collections.Generic;

public class MockSprite
{
    public string Name { get; set; }
    public MockSprite(string name) { Name = name; }
}

public class MockAnimationState
{
    public string StateName { get; set; }
    public MockSprite[] Frames { get; set; }
    public float FPS { get; set; }
    public bool Loop { get; set; }
    public int TriggerFrame { get; set; }
    public string EventTag { get; set; }

    public int FrameCount
    {
        get { return Frames != null ? Frames.Length : 0; }
    }

    public float Duration
    {
        get { return (Frames != null && Frames.Length > 0 && FPS > 0f) ? Frames.Length / FPS : 0f; }
    }

    public MockAnimationState(string name, int frameCount, float fps, bool loop, int triggerFrame, string tag)
    {
        StateName = name;
        FPS = fps;
        Loop = loop;
        TriggerFrame = triggerFrame;
        EventTag = tag;
        Frames = new MockSprite[frameCount];
        for (int i = 0; i < frameCount; i++)
        {
            Frames[i] = new MockSprite(string.Format("{0}_f{1}", name, i));
        }
    }

    public MockAnimationState(string name, int frameCount)
        : this(name, frameCount, 10f, true, -1, "")
    {
    }
}

public class MockSpriteAnimator
{
    public Dictionary<string, MockAnimationState> States = new Dictionary<string, MockAnimationState>(StringComparer.OrdinalIgnoreCase);
    public MockAnimationState CurrentState;
    public int CurrentFrameIndex;
    public float FrameTimer;
    public bool IsPlaying;
    public bool IsPaused;
    public bool FlipX;
    public bool InvertFacing;
    public int FacingDirection = 1;
    public float PlaybackSpeed = 1f;

    public Action<string> OnAnimationStarted;
    public Action<string> OnAnimationCompleted;
    public Action<string, int> OnFrameTriggered;
    private Action _oneShotCallback;
    private bool _hasTriggeredThisCycle;

    public void AddState(MockAnimationState state)
    {
        States[state.StateName] = state;
    }

    public bool HasState(string name)
    {
        return States.ContainsKey(name);
    }

    public bool Play(string stateName, bool forceRestart)
    {
        MockAnimationState state;
        if (!States.TryGetValue(stateName, out state)) return false;
        if (CurrentState == state && IsPlaying && !forceRestart) return true;

        CurrentState = state;
        CurrentFrameIndex = 0;
        FrameTimer = 0f;
        IsPlaying = true;
        IsPaused = false;
        _hasTriggeredThisCycle = false;
        _oneShotCallback = null;

        CheckTrigger();
        if (OnAnimationStarted != null) OnAnimationStarted(stateName);
        return true;
    }

    public bool Play(string stateName)
    {
        return Play(stateName, false);
    }

    public bool PlayOnce(string stateName, Action onComplete)
    {
        if (!Play(stateName, true)) return false;
        CurrentState.Loop = false;
        _oneShotCallback = onComplete;
        return true;
    }

    public void UpdateTime(float dt)
    {
        if (!IsPlaying || IsPaused || CurrentState == null || CurrentState.FrameCount == 0) return;

        float interval = 1f / Math.Max(1f, CurrentState.FPS);
        FrameTimer += dt * Math.Max(0.01f, PlaybackSpeed);

        while (FrameTimer >= interval)
        {
            FrameTimer -= interval;
            int next = CurrentFrameIndex + 1;
            if (next >= CurrentState.FrameCount)
            {
                if (CurrentState.Loop)
                {
                    CurrentFrameIndex = 0;
                    _hasTriggeredThisCycle = false;
                }
                else
                {
                    CurrentFrameIndex = CurrentState.FrameCount - 1;
                    IsPlaying = false;
                    if (OnAnimationCompleted != null) OnAnimationCompleted(CurrentState.StateName);
                    Action cb = _oneShotCallback;
                    _oneShotCallback = null;
                    if (cb != null) cb();
                    return;
                }
            }
            else
            {
                CurrentFrameIndex = next;
            }
            CheckTrigger();
        }
    }

    private void CheckTrigger()
    {
        if (CurrentState != null && CurrentState.TriggerFrame >= 0 && CurrentFrameIndex == CurrentState.TriggerFrame)
        {
            if (!_hasTriggeredThisCycle)
            {
                _hasTriggeredThisCycle = true;
                string tag = !string.IsNullOrEmpty(CurrentState.EventTag) ? CurrentState.EventTag : CurrentState.StateName;
                if (OnFrameTriggered != null) OnFrameTriggered(tag, CurrentFrameIndex);
            }
        }
    }

    public void SetFacing(int dir)
    {
        if (dir == 0) return;
        FacingDirection = dir > 0 ? 1 : -1;
        bool flip = FacingDirection < 0;
        if (InvertFacing) flip = !flip;
        FlipX = flip;
    }
}

public class MockBossBridge
{
    public MockSpriteAnimator Animator;

    public MockBossBridge(MockSpriteAnimator anim)
    {
        Animator = anim;
    }

    public string MapState(string bossState)
    {
        switch (bossState)
        {
            case "Stalk": return "Walk";
            case "WindupCleave": return ResolveSmart("Windup", "Attack");
            case "AttackCleave": return "Attack";
            case "WindupDash":
            case "AttackDash": return ResolveSmart("Dash", "Walk");
            case "JumpUp": return ResolveSmart("Jump", "Walk");
            case "SlamFall": return ResolveSmart("Slam", "Attack");
            case "PhaseShift": return ResolveSmart("PhaseShift", "Special", "Attack");
            case "Stunned":
            case "Exhausted": return ResolveSmart("Hurt", "Idle");
            case "Dead": return "Death";
            default: return "Idle";
        }
    }

    private string ResolveSmart(params string[] preferences)
    {
        foreach (string p in preferences)
        {
            if (Animator.HasState(p)) return p;
        }
        return "Idle";
    }

    public bool PlayBossState(string bossState)
    {
        string mapped = MapState(bossState);
        return Animator.Play(mapped);
    }
}

public class MockEnemyBridge
{
    public MockSpriteAnimator Animator;

    public MockEnemyBridge(MockSpriteAnimator anim)
    {
        Animator = anim;
    }

    public string MapState(string enemyState)
    {
        switch (enemyState)
        {
            case "Patrol": return "Walk";
            case "Chase": return ResolveSmart("Chase", "Walk");
            case "Windup": return ResolveSmart("Windup", "Attack");
            case "Attack": return "Attack";
            case "Recovery": return ResolveSmart("Recovery", "Idle");
            case "Stunned": return ResolveSmart("Hurt", "Idle");
            case "Dead": return "Death";
            default: return "Idle";
        }
    }

    private string ResolveSmart(params string[] preferences)
    {
        foreach (string p in preferences)
        {
            if (Animator.HasState(p)) return p;
        }
        return "Idle";
    }

    public bool PlayEnemyState(string enemyState)
    {
        string mapped = MapState(enemyState);
        return Animator.Play(mapped);
    }
}

public class ModularAnimationChecks
{
    public static int Main()
    {
        int passed = 0;

        // 1. Animation State Metadata & Timing
        MockAnimationState idleState = new MockAnimationState("Idle", 4, 8f, true, -1, "");
        Assert(idleState.FrameCount == 4, "Idle state has 4 frames");
        Assert(Math.Abs(idleState.Duration - 0.5f) < 0.001f, "Idle duration is 4 / 8 = 0.5s");
        Assert(idleState.Loop, "Idle state is configured to loop");
        passed += 3;

        // 2. Playback & Step Advancement
        MockSpriteAnimator anim = new MockSpriteAnimator();
        anim.AddState(idleState);
        anim.Play("Idle");
        Assert(anim.IsPlaying, "Animator is playing Idle");
        Assert(anim.CurrentFrameIndex == 0, "Initial frame index is 0");

        // Advance 0.125s (1 frame at 8 FPS)
        anim.UpdateTime(0.125f);
        Assert(anim.CurrentFrameIndex == 1, "Frame advances to 1 after 1/8s");

        // Advance 3 more frames -> wraps around to 0
        anim.UpdateTime(0.375f);
        Assert(anim.CurrentFrameIndex == 0, "Looping animation wraps from frame 3 back to 0");
        passed += 4;

        // 3. One-Shot Animation & Completion Callback
        MockAnimationState attackState = new MockAnimationState("Attack", 3, 10f, false, 1, "slash_hit");
        anim.AddState(attackState);

        bool completedFired = false;
        anim.PlayOnce("Attack", delegate { completedFired = true; });

        Assert(anim.CurrentFrameIndex == 0, "Attack begins at frame 0");
        anim.UpdateTime(0.1f);
        Assert(anim.CurrentFrameIndex == 1, "Attack advances to frame 1");

        // Finish remaining frames (0.25s)
        anim.UpdateTime(0.25f);
        Assert(anim.CurrentFrameIndex == 2, "Attack halts on final frame (clamped)");
        Assert(!anim.IsPlaying, "One-shot animation stops playing at the end");
        Assert(completedFired, "One-shot onComplete callback was invoked");
        passed += 5;

        // 4. Frame Trigger Event System
        string triggeredTag = null;
        int triggeredFrame = -1;
        anim.OnFrameTriggered = delegate(string tag, int frame)
        {
            triggeredTag = tag;
            triggeredFrame = frame;
        };

        anim.Play("Attack", true);
        Assert(triggeredTag == null, "Trigger has not fired yet at frame 0");
        anim.UpdateTime(0.1f); // Reaches frame 1
        Assert(triggeredTag == "slash_hit", "Trigger fired with correct event tag 'slash_hit'");
        Assert(triggeredFrame == 1, "Trigger fired at frame index 1");

        // Advance to next frame - should not re-trigger in same cycle
        triggeredTag = null;
        anim.UpdateTime(0.1f);
        Assert(triggeredTag == null, "Trigger does not fire again on later frames");
        passed += 4;

        // 5. Facing and Flip Logic
        anim.SetFacing(1);
        Assert(!anim.FlipX, "Facing Right (+1) sets FlipX to false");
        anim.SetFacing(-1);
        Assert(anim.FlipX, "Facing Left (-1) sets FlipX to true");

        anim.InvertFacing = true;
        anim.SetFacing(1);
        Assert(anim.FlipX, "Inverted facing: Right (+1) sets FlipX to true");
        anim.SetFacing(-1);
        Assert(!anim.FlipX, "Inverted facing: Left (-1) sets FlipX to false");
        passed += 4;

        // 6. Playback Speed Multiplier
        anim.PlaybackSpeed = 2.0f; // Double speed
        anim.Play("Idle", true);
        anim.UpdateTime(0.0625f); // Half the normal frame duration
        Assert(anim.CurrentFrameIndex == 1, "At 2x speed, frame advances in half duration (0.0625s)");
        anim.PlaybackSpeed = 1.0f;
        passed += 1;

        // 7. BossAnimationBridge State Mapping & Smart Fallbacks
        MockSpriteAnimator bossAnim = new MockSpriteAnimator();
        bossAnim.AddState(new MockAnimationState("Idle", 4));
        bossAnim.AddState(new MockAnimationState("Walk", 4));
        bossAnim.AddState(new MockAnimationState("Attack", 4));
        bossAnim.AddState(new MockAnimationState("Death", 4));

        MockBossBridge bossBridge = new MockBossBridge(bossAnim);

        // Core states exist directly
        Assert(bossBridge.MapState("Stalk") == "Walk", "Stalk maps to Walk");
        Assert(bossBridge.MapState("AttackCleave") == "Attack", "AttackCleave maps to Attack");
        Assert(bossBridge.MapState("Dead") == "Death", "Dead maps to Death");

        // Fallback states when friend only provided 4 basic animations:
        Assert(bossBridge.MapState("WindupCleave") == "Attack", "WindupCleave falls back to Attack when Windup is absent");
        Assert(bossBridge.MapState("JumpUp") == "Walk", "JumpUp falls back to Walk when Jump is absent");
        Assert(bossBridge.MapState("SlamFall") == "Attack", "SlamFall falls back to Attack when Slam is absent");
        Assert(bossBridge.MapState("PhaseShift") == "Attack", "PhaseShift falls back to Attack when PhaseShift is absent");
        Assert(bossBridge.MapState("Stunned") == "Idle", "Stunned falls back to Idle when Hurt is absent");
        passed += 8;

        // 8. EnemyAnimationBridge State Mapping & Smart Fallbacks
        MockSpriteAnimator enemyAnim = new MockSpriteAnimator();
        enemyAnim.AddState(new MockAnimationState("Walk", 4));
        enemyAnim.AddState(new MockAnimationState("Attack", 3));
        enemyAnim.AddState(new MockAnimationState("Death", 2));

        MockEnemyBridge enemyBridge = new MockEnemyBridge(enemyAnim);
        Assert(enemyBridge.MapState("Patrol") == "Walk", "Patrol maps to Walk");
        Assert(enemyBridge.MapState("Chase") == "Walk", "Chase falls back to Walk when Chase animation is absent");
        Assert(enemyBridge.MapState("Windup") == "Attack", "Windup falls back to Attack when Windup is absent");
        Assert(enemyBridge.MapState("Attack") == "Attack", "Attack maps to Attack");
        Assert(enemyBridge.MapState("Dead") == "Death", "Dead maps to Death");
        passed += 5;

        Console.WriteLine(string.Format("PASS: {0} modular sprite animation and bridge contract checks", passed));
        return 0;
    }

    private static void Assert(bool cond, string msg)
    {
        if (!cond) throw new Exception("FAIL: " + msg);
        Console.WriteLine("PASS: " + msg);
    }
}
