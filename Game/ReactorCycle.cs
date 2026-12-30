namespace VoidRelay;

internal enum ReactorStage { Idle, Charging, Armed, Flash }

internal sealed class ReactorCycle(ReactorPulse emitter)
{
    private const float ChargeTime = 3.5f;
    private const float ArmedWarningTime = .45f;
    private const float ArmedTimeout = 6.25f;
    private const float FlashTime = .5f;
    // Phase offsets can shorten the first idle period, but every charge starts from zero.
    private float chargeStartsAt = Math.Max(0, emitter.Period - ChargeTime - ArmedTimeout - .75f - emitter.Phase);
    private float? dischargedAt;
    private float nextLocalArc;

    public bool ChargeAnnounced { get; set; }

    public void Advance(float time)
    {
        while (time >= chargeStartsAt + emitter.Period)
        {
            chargeStartsAt += emitter.Period;
            dischargedAt = null;
            ChargeAnnounced = false;
        }
    }

    public (ReactorStage Stage, float Progress) Visual(float time)
    {
        if (dischargedAt is float firedAt)
        {
            float elapsed = time - firedAt;
            return elapsed < FlashTime ? (ReactorStage.Flash, elapsed / FlashTime) : (ReactorStage.Idle, 0);
        }

        float chargingFor = time - chargeStartsAt;
        if (chargingFor < 0)
            return (ReactorStage.Idle, 0);
        return chargingFor < ChargeTime
            ? (ReactorStage.Charging, chargingFor / ChargeTime)
            : (ReactorStage.Armed, 1);
    }

    public bool CanStrike(float time) => time >= chargeStartsAt + ChargeTime + ArmedWarningTime;
    public bool TimedOut(float time) => time >= chargeStartsAt + ChargeTime + ArmedTimeout;
    public void Discharge(float time) => dischargedAt = time;

    public bool EmitLocalArc(float time)
    {
        if (time < nextLocalArc)
            return false;
        nextLocalArc = time + .19f;
        return true;
    }
}
