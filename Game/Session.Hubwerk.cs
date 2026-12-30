using Microsoft.Xna.Framework;

namespace VoidRelay;

internal sealed partial class Session
{
    private readonly float[] powerProgress = new float[HubwerkLayout.PowerPads.Length];
    private readonly bool[] powerLatched = new bool[HubwerkLayout.PowerPads.Length];
    private bool powerAmbushStarted;
    private bool powerCut;

    public bool IsHubwerk { get; }
    public HubwerkStage HubwerkPhase { get; private set; }
    public bool SequentialPowerPads => Players.Count(player => player.Alive) <= 1;
    public float PowerPadProgress(int pad) => powerCut || powerLatched[pad] ? 1 : powerProgress[pad];
    public ScoreCue MusicForHubwerk => HubwerkPhase == HubwerkStage.Boss ? ScoreCue.Boss :
        Aliens.Count != 0 || Arrivals.Count != 0 ? ScoreCue.Combat : ScoreCue.Exploration;
    public string HubwerkObjective => HubwerkPhase switch
    {
        HubwerkStage.Approach => "FAHRENDE SCHOTTS PASSIEREN",
        HubwerkStage.Power when powerCut => "RESTLICHE ALIENS AUSSCHALTEN",
        HubwerkStage.Power when SequentialPowerPads => "BEIDE FELDER NACHEINANDER HALTEN",
        HubwerkStage.Power => "BEIDE FELDER GLEICHZEITIG HALTEN",
        HubwerkStage.Access => "ZUSAMMEN IN DIE MASCHINENHALLE",
        HubwerkStage.Boss => "SCHOTTS ALS DECKUNG NUTZEN",
        _ => "HUBWERK GESICHERT"
    };

    private void UpdateHubwerk(float dt)
    {
        switch (HubwerkPhase)
        {
            case HubwerkStage.Approach:
                if (Players.Any(player => player.Alive && player.Position.X >= HubwerkLayout.TrainingEnd))
                {
                    Level.OpenNextGate();
                    HubwerkPhase = HubwerkStage.Power;
                    Notify("STROMVERSORGUNG TRENNEN", 2.8f);
                    Fx.Sound(Cue.Gate);
                }
                break;

            case HubwerkStage.Power:
                if (!powerAmbushStarted && Players.Any(player => player.Alive && player.Position.X >= HubwerkLayout.FightStart))
                {
                    powerAmbushStarted = true;
                    SchedulePowerAmbush();
                }
                if (powerAmbushStarted && !powerCut)
                    UpdatePowerPads(dt);
                if (powerCut && Aliens.Count == 0 && Arrivals.Count == 0)
                {
                    Level.OpenNextGate();
                    HubwerkPhase = HubwerkStage.Access;
                    foreach (var player in Players.Where(player => player.Alive))
                        player.Health = Math.Min(player.MaxHealth, player.Health + 24);
                    Notify("MASCHINENHALLE OFFEN", 2.8f);
                    Fx.Sound(Cue.Gate);
                }
                break;

            case HubwerkStage.Access:
                if (Players.Any(player => player.Alive) && Players.All(player =>
                        !player.Alive || player.Position.X >= HubwerkLayout.BossRoomStart + 105))
                {
                    HubwerkPhase = HubwerkStage.Boss;
                    Arrivals.Add(new Arrival(HubwerkLayout.BossSpawn, AlienKind.Titan, 1.3f));
                    Notify("TITAN UEBERNIMMT DIE SCHOTTS", 3);
                    Fx.Sound(Cue.Alarm, HubwerkLayout.BossSpawn);
                }
                break;

            case HubwerkStage.Boss:
                if (bossDefeatTime > 0)
                    return;
                if (Boss is { Alive: false })
                {
                    SetBossBarriers(-1, false);
                    HubwerkPhase = HubwerkStage.Complete;
                    Result = Result.Cleared;
                }
                break;
        }
    }

    private void SchedulePowerAmbush()
    {
        int count = 4 + (Players.Count - 1) * 2;
        for (int i = 0; i < count; i++)
        {
            var at = new Vector2(1480 - (i % 3) * 54, i % 2 == 0 ? 305 - i * 12 : 462 + i * 12);
            AlienKind kind = (i % 4) switch
            {
                1 => AlienKind.Skitter,
                3 => AlienKind.Spitter,
                _ => AlienKind.Drone
            };
            Arrivals.Add(new Arrival(FindFreeNear(at), kind, .65f + .30f * i));
        }
        Fx.Sound(Cue.Alarm);
    }

    private void UpdatePowerPads(float dt)
    {
        bool sequential = SequentialPowerPads;
        for (int i = 0; i < powerProgress.Length; i++)
        {
            if (powerLatched[i])
                continue;
            Vector2 pad = HubwerkLayout.PowerPads[i];
            bool held = Players.Any(player => player.Alive &&
                Vector2.DistanceSquared(player.Position, pad) <= HubwerkLayout.PadRadius * HubwerkLayout.PadRadius);
            powerProgress[i] = held ? Math.Min(1, powerProgress[i] + dt / HubwerkLayout.PadHold) : 0;
            if (sequential && powerProgress[i] >= 1)
            {
                powerLatched[i] = true;
                Fx.Sound(Cue.Pickup, pad);
            }
        }
        powerCut = PowerPadProgress(0) >= 1 && PowerPadProgress(1) >= 1;
        if (powerCut)
            Fx.Sound(Cue.Gate);
    }

    private int titanPendingGroup = -1;
    private bool titanWaitingToFire;

    private void UpdateTitan(Alien titan, Fighter target, float distance, float dt)
    {
        bool enraged = titan.Health <= titan.MaxHealth * .42f;
        if (titan.Telegraph > 0)
        {
            titan.Telegraph -= dt;
            if (titan.Telegraph <= 0)
            {
                SetBossBarriers(titanPendingGroup, true);
                titanWaitingToFire = true;
                titan.Cooldown = 1.05f;
            }
        }
        else if (titan.Cooldown <= 0 && titanWaitingToFire)
        {
            titanWaitingToFire = false;
            float heading = Geometry.Angle(titan.AttackDirection);
            int half = enraged ? 6 : 4;
            for (int i = -half; i <= half; i++)
                BossShot(titan, heading + i * .125f, 1.25f);
            titan.AttackMotion = 1;
            titan.Cooldown = enraged ? .85f : 1.45f;
            Fx.Light(titan.Position, titan.Color, 156, .32f, true);
            Fx.Sound(Cue.Blast, titan.Position);
        }
        else if (titan.Cooldown <= 0 && target.Position.X >= HubwerkLayout.BossRoomStart)
        {
            titanPendingGroup = titan.Pattern++ % 2;
            titan.Telegraph = 1.15f;
            titan.AttackDirection = titan.Aim;
            titan.AttackMotion = .62f;
            SetBossBarriers(titanPendingGroup, false);
            Fx.Sound(Cue.Alarm, titan.Position);
        }
        else if (!titanWaitingToFire && distance > 114)
        {
            Vector2 goal = Vector2.Clamp(target.Position, new Vector2(2180, 230), new Vector2(2365, 530));
            Vector2 step = Geometry.Limit((goal - titan.Position) / 35f) * ((enraged ? 115 : 86) * dt);
            titan.Position = Level.Move(titan.Position, step, titan.Radius);
        }

        if (distance < titan.Radius + target.Radius + 5)
            Damage(target, 22, null);
    }

    private void SetBossBarriers(int group, bool raise)
    {
        foreach (var barrier in Level.Barriers)
            if (barrier.Layout.BossGroup >= 0)
            {
                bool selected = barrier.Layout.BossGroup == group;
                barrier.Command(selected && raise, selected && !raise);
            }
    }
}
