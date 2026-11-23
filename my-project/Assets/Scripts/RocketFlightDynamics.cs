using System;

/// <summary>Frame-rate independent motor/fuel step, also testable without Unity native code.</summary>
public static class RocketFlightDynamics
{
    public static float PoweredSteering(float input, float throttle, bool grounded, float deadzone)
    {
        if (grounded || throttle <= .01f || Math.Abs(input) <= Math.Max(0,deadzone)) return 0;
        return Math.Max(-1,Math.Min(1,input));
    }
    public static float EngineFraction(float steering, float localX, float imbalance)
    {
        float delta = Math.Max(0,Math.Min(.85f,imbalance))*Math.Max(-1,Math.Min(1,steering));
        // Engines at negative X produce clockwise torque when they push harder.
        return .25f*(1-delta*Math.Sign(localX));
    }
    public static void StepMotor(ref float fuel, ref float throttle, ref bool depleted,
        float request, float capacity, float consumption, float regeneration, float response, float dt)
    {
        if (dt <= 0) return;
        request = Math.Max(0, Math.Min(1, request)); capacity = Math.Max(.01f, capacity);
        consumption = Math.Max(0, consumption); regeneration = Math.Max(0, regeneration);
        fuel = Math.Max(0, Math.Min(capacity, fuel));
        if (depleted && request <= .01f && fuel / capacity >= .1f) depleted = false;
        float target = depleted || fuel <= 0 ? 0 : request;
        float delta = dt / Math.Max(.01f, response);
        throttle += Math.Max(-delta, Math.Min(delta, target - throttle));
        float cost = consumption * throttle * dt;
        if (cost > fuel && cost > 0) throttle *= fuel / cost;
        fuel = Math.Max(0, fuel - consumption * throttle * dt);
        if (fuel <= 0) { depleted = true; throttle = 0; }
        if (request <= .01f && throttle <= .001f) fuel = Math.Min(capacity, fuel + regeneration * dt);
    }
}
