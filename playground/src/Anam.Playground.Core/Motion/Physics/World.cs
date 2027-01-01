namespace Anam.Playground.Motion.Physics;

// Sagittal, metre, kilogram, second. Positive angles are counterclockwise.
// One rigid trunk, six two-link mechanisms. Link mass is approximated by
// effective drive inertia in relative coordinates. Contact is unilateral.
internal sealed record Course(string Id,string Task,string Name,int Side,double Target,
    double Friction,double Load,double Offset,double[][] Ground)
{
    internal (double y,double slope) Surface(double x)
    {
        if(Ground.Length==2)return (0,0);
        for(int i=1;i<Ground.Length;i++)
            if(x<=Ground[i][0]){
                var a=Ground[i-1];var b=Ground[i];
                double k=(b[1]-a[1])/(b[0]-a[0]);
                return (a[1]+k*(x-a[0]),k);
            }
        return (0,0);
    }
}
internal sealed record Run(bool Success,bool Fallen,double Duration,double End,double Progress,
    double Dt,List<double[]>? Frames,int[] Touchdowns,double Work,double MaxHeld,double StableSeconds,
    int Score,int LoadedSteps,double Slip,string? MotorLog)
{
    public bool Stepping=>Success&&Touchdowns.Count(n=>n>=2)>=2&&Touchdowns.Sum()>=6;
}
internal sealed class World
{
    const double L=.32,Mass=8,I=.61,G=9.81;
    const int Clock=20;
    readonly Course c;
    readonly double step;
    readonly int sub;
    readonly int mode; // 0 full, 1 sensory ablation, 2 erased dynamic RAM, 3 swapped cue
    readonly bool walking,raising;
    readonly double[] q=new double[12],rate=new double[12],home=new double[12],demand=new double[12];
    readonly double[] px=new double[6],py=new double[6],normal=new double[4],pad=new double[4];
    readonly int[] lands=new int[4];
    readonly bool[] high=new bool[4],jaw=new bool[2];
    readonly byte[] state=new byte[64];
    double x,y=.648,a,vx,vy,spin,boxX,boxY=.08,boxVx,boxVy;
    double work,peak,hold,longest,slip;
    int caught=-1,loaded;
    bool fallen,won;
    double potential;

    int ticks, streak;
    internal int Ticks => ticks;
    internal required int Deadline { get; init; }
    internal Action<int>? Crossing;
    internal int ProbeTicks, StableTicks, LongestTicks;
    internal bool AtCross;
    internal int? WeakMotor { get; init; }
    internal double Strength { get; init; } = 1;
    internal double XAtOneSecond { get; private set; } = double.NaN;
    internal int? FallTick { get; private set; }
    readonly List<int[]> landings = new();
    internal int[][] Landings => landings.ToArray();
    bool Running => ticks < Deadline;
    void AdvanceClock()
    {
        ticks++;
        if(ticks==Clock*sub)XAtOneSecond=x;
    }
    public double Peak {get;private set;}
    public double? FirstCross {get;private set;}
    readonly List<double[]>? frames;
    static double R(double v)=>Math.Round(v,5);
    public World(Course c,bool film=false,int mode=0,int resolution=15)
    {
        this.c=c;sub=resolution;step=1.0/(Clock*sub);this.mode=mode;
        walking=c.Task=="walk";raising=c.Task=="reach";
        if(film)frames=[];
        boxX=c.Side*(.705+c.Offset);
        for(int j=0;j<6;j++){
            int side=(j%2)*2-1;
            home[2*j]=j<4?-side*.33:side*.31;
            home[2*j+1]=j<4?side*.66:side*.77;
        }
        home.CopyTo(q,0);home.CopyTo(demand,0);
        Kinematics(false);
    }
    static byte Encode(double v)=>(byte)Math.Clamp((int)Math.Round(v),0,255);
    void Sense()
    {
        Array.Clear(state,0,mode==2?32:16);
        if(mode==1){Array.Clear(state,32,32);return;}
        for(int i=0;i<12;i++)state[32+i]=Encode(128+90*(q[i]-home[i]));
        for(int i=0;i<4;i++)state[44+i]=Encode(5*normal[i]);
        state[48]=Encode(128+120*a);state[49]=Encode(128+30*spin);
        state[50]=Encode(128+45*vx);state[51]=Encode(200*y);
        for(int i=0;i<2;i++){
            state[52+i]=Encode(180*py[4+i]);
            state[54+i]=(byte)(jaw[i]?255:0);
            double dx=px[4+i]-boxX,dy=py[4+i]-boxY;
            state[56+i]=(byte)(!walking&&!raising&&dx*dx+dy*dy<.125*.125?255:0);
        }
        state[58]=(byte)(caught>=0?255:0);
        if(mode==4)Array.Clear(state,32,27);
        state[59]=(byte)(walking?255:0);
        state[60]=(byte)(raising?255:0);
        state[61]=(byte)(!walking&&!raising?255:0);
        if(mode==6)Array.Clear(state,59,3);
        int side=mode==3?-c.Side:c.Side;
        state[62]=(byte)(side<0?255:0);
        state[63]=(byte)(side>0?255:0);
    }
    void Drive()
    {
        for(int i=0;i<12;i++){
            double span=i<8?(i%2==0?.72:.62):(i%2==0?1.32:1.04);
            demand[i]=home[i]+span*unchecked((sbyte)state[i])/128.0;
        }
        jaw[0]=mode!=5&&state[12]>127;jaw[1]=mode!=5&&state[13]>127;
    }
    // Ground reactions and the equal/opposite forces between hand and load
    // are mapped through the point Jacobian to trunk torque and both drives.
    void Kinematics(bool integrate)
    {
        (double sa,double ca)=Math.SinCos(a);
        double fx=0,fy=-Mass*G,tau=0,bx=0,by=-c.Load*G;
        bool carrying=!walking&&!raising;
        bool supported=false;
        for(int j=0;j<6;j++){
            int k=2*j;bool leg=j<4;
            double offset=(j%2==0?-1:1)*(leg?.34:.30);
            double u=a+q[k],v=u+q[k+1];
            (double su,double cu)=Math.SinCos(u);
            (double sv,double cv)=Math.SinCos(v);
            double lowerX=L*sv,lowerY=-L*cv;
            double limbX=L*su+lowerX,limbY=-L*cu+lowerY;
            double rx=offset*ca+limbX,ry=offset*sa+limbY;
            double tx=px[j]=x+rx,ty=py[j]=y+ry;
            if(!integrate)continue;
            double ux=vx-spin*ry-rate[k]*limbY-rate[k+1]*lowerY;
            double uy=vy+spin*rx+rate[k]*limbX+rate[k+1]*lowerX;
            double hx=0,hy=0;
            var (ground,m)=c.Surface(tx);
            double depth=ground+(leg?.035:.028)-ty;
            if(leg){
                normal[j]=0;
                if(depth<=0)pad[j]=0;
                if(depth<-.038)high[j]=true;
            }
            if(depth>0){
                double inv=1/Math.Sqrt(1+m*m);
                double vn=(uy-m*ux)*inv,vt=(ux+m*uy)*inv;
                // Avoid an explicit damping impulse large enough to reverse slip.
                // Bound effective damping for the joint inertias at all angles.
                double n=Math.Clamp(5300*depth*inv-22*vn,0,300);
                double f=0;
                if(leg){
                    // Store tangential displacement only during stance. Bound
                    // both the elastic state and total force by the friction cone.
                    double cone=c.Friction*n;
                    pad[j]=Math.Clamp(pad[j]+step*vt,-cone/1550,cone/1550);
                    f=Math.Clamp(-1550*pad[j]-16*vt,-cone,cone);
                }
                if(leg){
                    normal[j]=n;
                    if(n>=8){
                        supported=true;
                        if(high[j]){lands[j]++;landings.Add([ticks+1,j]);high[j]=false;}
                        slip+=step*Math.Abs(vt);
                    }
                }
                hx=(f-m*n)*inv;hy=(n+m*f)*inv;
                if(depth>.09)fallen=true;
            }
            if(!leg&&carrying){
                int hand=j-4;
                double dx=tx-boxX,dy=ty-boxY,ds=dx*dx+dy*dy;
                if(caught==hand&&(!jaw[hand]||ds>.18*.18))caught=-1;
                if(caught<0&&jaw[hand]&&ds<.12*.12)caught=hand;
                if(caught==hand){
                    double gx=630*dx+18*(ux-boxVx),gy=630*dy+18*(uy-boxVy);
                    double scale=Math.Min(1,38/Math.Max(.001,Math.Sqrt(gx*gx+gy*gy)));
                    bx+=gx*scale;by+=gy*scale;hx-=gx*scale;hy-=gy*scale;
                }
            }
            fx+=hx;fy+=hy;tau+=rx*hy-ry*hx;
            for(int t=0;t<2;t++){
                int i=k+t;
                double load=t==0?limbX*hy-limbY*hx:lowerX*hy-lowerY*hx;
                double drive=Math.Clamp((t==0?68:50)*(demand[i]-q[i])-(t==0?3.2:1.9)*rate[i],-13,13);
                if(i==WeakMotor)drive*=Strength;
                work+=step*Math.Abs(drive*rate[i]);
                rate[i]+=step*(load+drive)/(t==0?.060:.033);
                q[i]+=rate[i]*step;
                double limit=leg?(t==0?.92:.72):(t==0?1.47:1.18);
                if(Math.Abs(q[i]-home[i])>limit){
                    q[i]=home[i]+Math.CopySign(limit,q[i]-home[i]);rate[i]=0;
                }
            }
        }
        if(!integrate)return;
        if(supported)loaded++;
        if(carrying){
            boxVx+=step*bx/c.Load;boxVy+=step*by/c.Load;
            boxX+=step*boxVx;boxY+=step*boxVy;
            if(boxY<.08){
                boxY=.08;boxVy=Math.Max(0,boxVy);boxVx*=Math.Exp(-30*step);
            }
            if(caught>=0)peak=Math.Max(peak,boxY);
        }
        vx+=step*fx/Mass;vy+=step*fy/Mass;spin+=step*tau/I;
        x+=step*vx;y+=step*vy;a+=step*spin;
        AdvanceClock();
        Peak=Math.Max(Peak,x*c.Side);
        if(x*c.Side>=Math.Abs(c.Target) && FirstCross==null){
            FirstCross=ticks*step;
            won=true;
            Crossing?.Invoke(ticks);
        }
        if(!double.IsFinite(x+y+a+boxX+boxY))throw new ArithmeticException("Invalid physics");
        // A fall freezes the body. An earlier crossing remains a success.
        if(Math.Abs(a)>1.02||y-.43*Math.Abs(sa)<c.Surface(x).y+.13)fallen=true;
        if(FirstCross.HasValue && ProbeTicks<105){
            bool stable=!fallen && supported && Math.Abs(a)<.52 && y-c.Surface(x).y>.36;
            if(ProbeTicks++==0)AtCross=stable;
            if(stable){StableTicks++;LongestTicks=Math.Max(LongestTicks,++streak);}
            else streak=0;
        }
        if(fallen){
            FallTick=ticks;
            vx=vy=spin=0;
            return;
        }
        bool upright=Math.Abs(a)<.52&&y-c.Surface(x).y>.36;
        double ratio=0;
        if(upright&&supported){
            if(walking)ratio=x/c.Target;
            else if(Math.Abs(x)<.50){
                if(raising){
                    int j=c.Side<0?4:5;
                    if(py[9-j]<.52)ratio=(py[j]-.21)/(c.Target-.21);
                }else if(caught>=0)ratio=(boxY-.08)/(c.Target-.08);
            }
        }
        if(ratio>=1){hold+=step;longest=Math.Max(hold,longest);}
        else hold=0;
        // Time-integrated goal completion, no step target or desired angle.
        potential+=Math.Clamp(ratio,0,1)*step;
        // Hold duration does not affect the crossing bit or the deadline.
    }
    void Frame()
    {
        if(frames==null)return;
        Kinematics(false);
        var b=new double[32];b[0]=R(x);b[1]=R(y);b[2]=R(a);
        for(int j=0;j<6;j++){
            double theta=a+q[2*j]+q[2*j+1];
            int i=j<4?3+4*j:19+(j-4)*5;
            b[i]=R(px[j]-L*Math.Sin(theta));b[i+1]=R(py[j]+L*Math.Cos(theta));
            b[i+2]=R(px[j]);b[i+3]=R(py[j]);
            if(j>=4)b[i+4]=jaw[j-4]?1:0;
        }
        b[29]=R(boxX);b[30]=R(boxY);b[31]=caught>=0?1:0;
        frames.Add(b);
    }
    internal byte[] FinalSensors() { Sense(); return state; }
    internal Run Play(Action<byte[]> act,double limit=7)
    {
        Frame();
        var log=frames!=null?new List<byte>():null;
        double elapsed=0;
        for(int tick=0;tick<(int)(Clock*limit)&&Running;tick++){
            Sense();act(state);
            if(mode==7)Array.Clear(state,0,8);
            if(!fallen)Drive();
            if(log!=null)log.AddRange(state[..14]);
            for(int k=0;k<sub&&Running;k++){
                if(fallen){
                    AdvanceClock();
                    if(FirstCross.HasValue && ProbeTicks<105)ProbeTicks++;
                }else Kinematics(true);
                elapsed+=step;
            }
            // Refresh sensor positions even when not recording.
            if(frames==null)Kinematics(false);
            Frame();
        }
        double progress=won?1:fallen?0:Math.Clamp(potential/limit,0,.999);
        int score=(int)Math.Round(6000*progress)+(won?2000+(int)Math.Round(1000*(limit-elapsed)/limit):0);
        return new Run(won,fallen,R(elapsed),R(x),R(100*progress),1.0/Clock,frames,lands,R(work),
            R(peak),R(longest),score,loaded,R(slip),log==null?null:Convert.ToBase64String(log.ToArray()));
    }
}

internal static class Slots034 { internal static int[] Schedule() => [1838,2100,1858,2100,2100,2100,1992,2100,2100,1905,1853,2100,1756,1947,1453,1476,1355,1332,2100,2100,2100,2100,2100,2100]; }
