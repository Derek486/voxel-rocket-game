using System;

/// <summary>Pasos de navegación independientes del Rigidbody.</summary>
public static class RocketFlightDynamics
{
    public static float StepMotor(ref float fuel, ref float throttle, ref bool depleted,
        float request, float capacity, float consumption, float regeneration, float response, float dt)
    {
        if (request <= 0)
        {
            throttle = 0;
            fuel = Math.Min(capacity, fuel + regeneration * dt);
            if (depleted && fuel >= capacity * .1f) depleted = false;
            return 0;
        }

        if (depleted) return 0;
        throttle = Math.Min(request, throttle + dt / response);
        float cost = consumption * throttle * dt;
        float delivered = cost > fuel ? throttle * (fuel / cost) : throttle;
        fuel = Math.Max(0, fuel - cost);
        if (fuel <= 0)
        {
            depleted = true;
            throttle = 0;
        }
        return delivered;
    }

    public static float AngularRate(float error, float rate, float maxRate, float acceleration, float response, float dt)
    {
        float remaining = Math.Abs(error);
        float easing = remaining / response;
        float stopRate = (float)Math.Sqrt(2 * acceleration * remaining);
        float desired = Math.Sign(error) * Math.Min(maxRate, Math.Min(easing, stopRate));
        float step = acceleration * dt;
        float next = rate + Math.Max(-step, Math.Min(step, desired - rate));
        // No cruzar el objetivo al desacelerar en el último paso físico.
        return Math.Sign(next) == Math.Sign(error)
            ? Math.Sign(error) * Math.Min(Math.Abs(next), remaining / dt)
            : next;
    }
}
