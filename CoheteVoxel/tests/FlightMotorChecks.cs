using System;
class FlightMotorChecks
{
    static int count;
    static void Check(bool value, string name) { if (!value) throw new Exception(name); count++; Console.WriteLine("PASS " + name); }
    static void Step(ref float fuel, ref float throttle, ref bool empty, float request, int steps, float dt = .02f)
    { for (int i = 0; i < steps; i++) RocketFlightDynamics.StepMotor(ref fuel, ref throttle, ref empty, request, 100, 15, 5, .18f, dt); }
    static int Main()
    {
        try
        {
            float f=100,t=0; bool e=false;
            Step(ref f,ref t,ref e,1,1); Check(t>0 && t<.2f,"gradual startup");
            Step(ref f,ref t,ref e,1,10); Check(Math.Abs(t-1)<.001f && f<99,"full throttle consumes fuel");
            f=.005f; Step(ref f,ref t,ref e,1,20); Check(f==0 && t==0 && e,"empty fuel locks engine with no pulses");
            Step(ref f,ref t,ref e,1,100); Check(f==0 && t==0,"holding throttle cannot regenerate fuel");
            Step(ref f,ref t,ref e,0,120); Check(f>=10 && !e,"release regenerates and unlocks at ten percent");
            Step(ref f,ref t,ref e,1,10); Check(t>.99f && f>0,"restart after regeneration");
            Step(ref f,ref t,ref e,0,2000); Check(f==100 && t==0,"regeneration never exceeds capacity");
            float f1=100,t1=0,f2=100,t2=0; bool e1=false,e2=false;
            Step(ref f1,ref t1,ref e1,1,100,.02f);Step(ref f2,ref t2,ref e2,1,200,.01f);
            Check(Math.Abs(f1-f2)<.1f && Math.Abs(t1-t2)<.001f,"equivalent motor behavior at 50 and 100 Hz");
            float before=f;Step(ref f,ref t,ref e,1,1,0);Check(f==before,"zero timestep does not consume fuel");
            Step(ref f,ref t,ref e,4,20);Check(t<=1 && f>=0,"input and fuel stay bounded");
            Check(RocketFlightDynamics.PoweredSteering(1,1,true,.08f)==0,"ground contact blocks right differential thrust");
            Check(RocketFlightDynamics.PoweredSteering(-1,1,true,.08f)==0,"ground contact blocks left differential thrust");
            Check(RocketFlightDynamics.PoweredSteering(1,0,false,.08f)==0,"airborne steering requires engine power");
            Check(RocketFlightDynamics.PoweredSteering(.04f,1,false,.08f)==0,"stick noise does not turn rocket");
            Check(RocketFlightDynamics.PoweredSteering(1,1,false,.08f)==1,"right input works only with airborne thrust");
            Check(RocketFlightDynamics.PoweredSteering(-1,1,false,.08f)==-1,"left input works only with airborne thrust");
            float[] x={-.21f,.21f,-.21f,.21f};float[] z={-.21f,-.21f,.21f,.21f};
            float force=0,torque=0,pitch=0;
            for(int i=0;i<4;i++){float n=28*RocketFlightDynamics.EngineFraction(0,x[i],.65f);force+=n;torque+=x[i]*n;pitch-=z[i]*n;}
            Check(Math.Abs(force-28)<.00001f && Math.Abs(torque)<.00001f && Math.Abs(pitch)<.00001f,"equal engines give centered force and zero torque");
            force=torque=pitch=0;
            for(int i=0;i<4;i++){float n=28*RocketFlightDynamics.EngineFraction(1,x[i],.65f);force+=n;torque+=x[i]*n;pitch-=z[i]*n;}
            Check(torque<0 && Math.Abs(force-28)<.00001f && Math.Abs(pitch)<.00001f,"right turn follows real clockwise differential moment");
            float opposite=0;for(int i=0;i<4;i++)opposite+=x[i]*28*RocketFlightDynamics.EngineFraction(-1,x[i],.65f);
            Check(Math.Abs(opposite+torque)<.00001f,"left and right engine moments are symmetric");
            bool balanced=true;
            for(int k=-100;k<=100;k++)
            {
                float sum=0;
                for(int i=0;i<4;i++){float fraction=RocketFlightDynamics.EngineFraction(k/100f,x[i],.65f);balanced &= fraction>=0;sum+=fraction;}
                balanced &= Math.Abs(sum-1)<.00001f;
            }
            Check(balanced,"differential steering conserves total thrust and fuel budget");
            Console.WriteLine("MOTOR_CHECKS_PASS " + count);return 0;
        }
        catch(Exception ex) { Console.WriteLine("FAIL "+ex); return 1; }
    }
}
