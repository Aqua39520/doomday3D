// Offline source for the original V3 score. Compile with the Windows .NET Framework compiler.
// All time in the sequencer is in quarter notes. Echo returns and note tails wrap around the downbeat.
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;


partial class GuardianScore
{
    const int Rate=32000, Size=32768;
    const double Tau=Math.PI*2;
    static readonly double[] wave=new double[Size];
    static readonly Random rng=new Random(204215);
    static double Sin(double cycles) {return wave[(int)(cycles*Size)&(Size-1)];}
    static double Rand(){return rng.NextDouble()*2-1;}
    static double Sat(double x){return Math.Max(0,Math.Min(1,x));}
    static double Hz(double note){return 440*Math.Pow(2,(note-69)/12);}
    static double Bell(double f,double center,double band){double x=(f-center)/band;return Math.Exp(-x*x);}
    static double[] L,R;
    static int N;
    static double beat;
    static bool looping;
    static string dir;
    static void Begin(double seconds,bool loop)
    {
        N=(int)Math.Round(seconds*Rate); L=new double[N]; R=new double[N]; looping=loop;
    }
    static void Song(int bpm,int bars){beat=60.0/bpm;Begin(beat*bars*4,true);}
    static void Put(int j,double x,double pan)
    {
        if(j>=N) {if(!looping)return; j%=N;}
        if(j<0) {if(!looping)return; j+=N;}
        L[j]+=x*(1-pan); R[j]+=x*(1+pan);
    }
    // Stereo decorrelated early reflections and damped comb tails with a circular pre-roll.
    static void Hall(double wet)
    {
        if(wet<=0)return;
        double[] dry=new double[N];
        for(int i=0;i<N;i++)dry[i]=(L[i]+R[i])*.5;
        int[] taps={1301,1543,2053,2459,3059,3559,4337,5881,9857,13933};
        for(int k=0;k<taps.Length;k++)
        {
            var buffer=new double[taps[k]]; int pos=0;
            double low=0, amount=wet*(k>7?.41:.245), feedback=k>7?.27:.69;
            for(int i=looping?-Math.Min(N,Rate*3):0;i<N;i++)
            {
                double d=buffer[pos];
                low+=.41*(d-low);
                buffer[pos]=dry[i<0?i+N:i]+low*feedback;
                pos=(pos+1)%buffer.Length;
                if(i>=0) Put(i,low*amount,(k%2==0?-.62:.62));
            }
        }
    }
    static void Save(string name,double rms,bool stereo,double wet)
    {
        Hall(wet);
        double sq=0,peak=0;
        double dl=0,dr=0;
        for(int j=looping?-Math.Min(N,Rate):0;j<N;j++)
        {
            int i=j<0?j+N:j;
            dl+=(L[i]-dl)*.004;dr+=(R[i]-dr)*.004;
            if(j<0)continue;
            if(!stereo)L[i]=R[i]=(L[i]+R[i]-dl-dr)*.5;
            else {L[i]-=dl; R[i]-=dr;}
            if(!looping) {double env=Sat(i/100.0)*Sat((N-1-i)/1200.0);L[i]*=env;R[i]*=env;}
            sq+=L[i]*L[i]+R[i]*R[i];
            peak=Math.Max(peak,Math.Max(Math.Abs(L[i]),Math.Abs(R[i])));
        }
        if(peak<=.000001 || double.IsNaN(sq))throw new Exception(name);
        double gain=Math.Min(1.65/peak,rms/Math.Sqrt(sq/(2*N)));
        int channels=stereo?2:1, bytes=channels*N*2;
        string path=Path.Combine(dir,name+".wav");
        using(var writer=new BinaryWriter(File.Create(path)))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(bytes+36);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);
            writer.Write((short)1);writer.Write((short)channels);writer.Write(Rate);writer.Write(Rate*channels*2);
            writer.Write((short)(channels*2));writer.Write((short)16);writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(bytes);
            sq=0;peak=0;
            for(int i=0;i<N;i++)
            for(int c=0;c<channels;c++)
            {
                double y=.939*Math.Tanh((c==0?L[i]:R[i])*gain);
                writer.Write((short)Math.Round(y*32767));
                sq+=y*y;peak=Math.Max(peak,Math.Abs(y));
            }
        }
        Console.WriteLine("{0,-20} {1,6:F2}s  RMS {2,6:F1} dB  Peak {3,6:F1} dB",name,(double)N/Rate,10*Math.Log10(sq/(N*channels)),20*Math.Log10(peak));
    }
    enum Inst {Glass,Key,Pad,Cello,Choir,Horn,Pluck,Sub,Reed}
    static readonly Dictionary<int,double[]> tables=new Dictionary<int,double[]>();
    static double[] Timbre(Inst inst,int note)
    {
        int key=(int)inst*128+note;
        double[] table;
        if(tables.TryGetValue(key,out table))return table;
        table=new double[4096];
        double f=Hz(note), power=0;
        for(int h=1;h<=48 && h*f<11000;h++)
        {
            double amp=1.0/h, hz=h*f;
            switch(inst)
            {
                case Inst.Choir:
                    amp=(.27+3.7*Bell(hz,730,130)+2.45*Bell(hz,1120,160)+1.35*Bell(hz,2560,240))/h;
                    break;
                case Inst.Cello:
                    amp=(.8+.38*Math.Cos(h*.81)+1.34*Bell(hz,550,190)+.46*Bell(hz,2700,410))/Math.Pow(h,1.28);
                    break;
                case Inst.Horn:amp=(.62+2*Bell(hz,580,280)+.52*Bell(hz,1150,410))/Math.Pow(h,1.36);break;
                case Inst.Pad:amp=(h%2==0?.5:1)/Math.Pow(h,1.77);break;
                case Inst.Reed:amp=(h%2==0?.17:1)/Math.Pow(h,1.44);break;
                case Inst.Pluck:amp=(.35+.65*Math.Abs(Math.Sin(h*.78)))/Math.Pow(h,1.52);break;
                default: amp=h==1?1:h==2?.32:h==3?.09:0;break;
            }
            if(amp<.001)continue;
            power+=amp*amp;
            double offset=Rand()*.16;
            for(int i=0;i<table.Length;i++) table[i]+=amp*Sin(i*h/4096.0+offset);
        }
        for(int i=0;i<table.Length;i++) table[i]/=Math.Sqrt(power);
        return tables[key]=table;
    }

    static void Note(Inst voice,double when,int pitch,double beats,double amp,double pan)
    {
        double dur=beats*beat, f=Hz(pitch),init=rng.NextDouble();
        var tab=Timbre(voice,pitch);
        bool bell=voice==Inst.Glass||voice==Inst.Key;
        bool shortNote=voice==Inst.Pluck || voice==Inst.Sub;
        int voices=bell||shortNote?1:voice==Inst.Choir||voice==Inst.Cello?5:3;
        double rise=bell?.006:shortNote?.012:voice==Inst.Pad?.48:voice==Inst.Choir?.27:voice==Inst.Horn?.105:.065;
        double release=bell?1.75:voice==Inst.Pad?.95:voice==Inst.Choir?.55:shortNote?.07:.18;
        for(int v=0;v<voices;v++)
        {
            double width=voices==1?0:2.0*v/(voices-1)-1;
            double freq=f*(1+width*(voice==Inst.Choir?.0085:.0043)+.00055*Rand());
            double phase=rng.NextDouble(), flutter=4.6+Rand()*.53;
            int start=(int)(Rate*(when*beat+(v>0?.016*rng.NextDouble():0)));
            int count=(int)((dur+release)*Rate);
            for(int i=0;i<count;i++)
            {
                double t=(double)i/Rate;
                double env=Sat(t/rise)*Sat((dur+release-t)/release);
                double sample;
                if(bell)
                {
                    double bend=voice==Inst.Key?.24:1.75;
                    sample=(.74*Sin(f*t+bend*Math.Exp(-3.3*t)*Sin(2.013*f*t))+
                        .26*Sin(f*t*1.0018)+.4*Math.Exp(-4*t)*Sin(2.006*f*t)+
                        .13*Math.Exp(-6*t)*Sin(voice==Inst.Key?3.008*f*t:4.181*f*t))*Math.Exp(-1.16*t);
                }
                else
                {
                    double vibr=voices==1?0:.0029*Sin(t*flutter+init+width)*Sat(t*3);
                    phase+=freq*(1+vibr)/Rate;
                    sample=tab[(int)(phase*4096)&4095];
                    if(voice==Inst.Pluck)sample*=Math.Exp(-8*t);
                    if(voice==Inst.Sub)sample*=.76+.24*Sat(t*11);
                    if(voices>1)sample*=.88+.12*Sin(t*.95+phase*.00013+width);
                }
                Put(start+i,sample*env*amp/Math.Sqrt(voices),pan+width*.2);
            }
        }
    }
    // War drums, gated noise snare, granular metal and cymbals.
    static void Drum(int kind,double when,double vol,double pan)
    {
        double duration=kind==0?.53:kind==1?.33:kind==2?.136:kind==3?1.64:1.15;
        int start=(int)(Rate*beat*when);
        double low=0,mid=0,air=0;
        for(int i=0;i<Rate*duration;i++)
        {
            double t=i/(double)Rate,n=Rand();
            low+=.022*(n-low);mid+=.26*(n-mid);air+=.78*(n-air);
            double body=0;
            if(kind==0)body=(Sin(49*t+1.95*(1-Math.Exp(-53*t)))+.19*Sin(98*t)+.35*n*Math.Exp(-155*t))*Math.Exp(-9*t);
            if(kind==1)body=(.53*Sin(178*t+.45*(1-Math.Exp(-90*t)))+(air-mid)*1.45+mid*.8)*Math.Exp(-14*t);
            if(kind==2||kind==3)body=(n-air+.2*(air-mid))*Math.Exp((kind==2?-33:-3.35)*t);
            if(kind==4)body=(.75*Sin(60*t+1.2*(1-Math.Exp(-14*t)))+.54*Sin(87*t)+.21*Sin(139*t)+low*2.4+
                (.26*n+.23*Sin(265*t))*Math.Exp(-48*t))*Math.Exp(-4.7*t);
            Put(start+i,vol*body*Sat(t/.002)*Sat((duration-t)/.022),pan);
        }
    }
    static void Laboratory()
    {
        Song(72,16);
        int[][] harmony={
            new[]{38,53,57,64,69},new[]{34,53,57,60,65},new[]{31,50,58,62,69},new[]{33,52,55,62,64},
            new[]{38,53,57,64,69},new[]{41,57,60,64,67},new[]{34,53,57,62,65},new[]{33,52,56,62,64}};
        int[] theme={76,74,69,65,72,69,65,64,69,67,62,65,64,62,61,64,
                     76,77,81,76,79,76,72,69,74,69,65,64,62,64,61,69};
        for(int b=0;b<16;b++)
        {
            int[] chord=harmony[b/2]; int t=b*4;
            if(b%2==0)
            {
                Note(Inst.Pad,t,chord[0],7.8,.49,-.12);
                for(int p=1;p<=4;p++)Note(Inst.Pad,t+.11*p,chord[p],7.34,.22-.016*p,p%2==0?-.45:.42);
            }
            Note(Inst.Glass,t+(b%2==1?.5:0),theme[2*b],1.55,.39,.18);
            if(b%4!=3)Note(Inst.Key,t+2.5,theme[2*b+1],1,.34,-.21);
            if(b>=4&&b<14)
            {
                for(int p=0;p<4;p++)Note(Inst.Pluck,t+p+.5,chord[1+(p+b)%3],.71,.146,-.32);
                Note(Inst.Sub,t,chord[0]-12,.92,.285,0);
            }
        }
        Save("01_Afterglass",.156,true,.56);
    }
    static void Combat()
    {
        Song(128,24);
        int[] roots={38,38,34,36,38,41,34,33};
        int[] motif={74,69,72,77,76,74,69,72, 70,74,77,81,79,76,72,67, 74,69,74,81,84,81,79,76, 77,74,70,65,69,73,76,79};
        for(int b=0;b<24;b++)
        {
            double t=4*b; int root=roots[b%8];
            bool drop=b>=12&&b<16;
            int third=(root==38)?3:4;
            Note(Inst.Pad,t,root+12,3.9,.18,-.33);
            Note(Inst.Pad,t,root+12+third,3.75,.15,.32);
            for(int i=0;i<8;i++)
            {
                if(!drop)Note(Inst.Sub,t+i*.5,root+(i==3||i==6?12:0),.31,i%2==0?.57:.28,0);
                Note(Inst.Pluck,t+i*.5,root+12+new[]{0,7,12,7,third,7,12,19}[i],.39,i%3==0?.48:.28,(i%2==0?1:-1)*.32);
                if(!drop||i%2==1)Drum(2,t+i*.5,i%2==0?.44:.74,.31);
                if(!drop&&(i==0||i==3||i==5||i==6&&b%2==1)) Drum(0,t+i*.5,1.1,0);
                if(i==2||i==6)Drum(drop?4:1,t+i*.5,.85,-.14);
            }
            if(b%4==0)Drum(3,t,.74,-.28);
            if(b>=4&&b<22)
                for(int i=0;i<4;i++)
                {
                    if(drop&&i%2==1)continue;
                    Note(drop?Inst.Glass:Inst.Reed,t+i+(i==1?.25:0),motif[4*(b%8)+i]-(drop?0:12),drop?1.6:i==1?.58:.84,.37,.16);
                }
            if(b%4==3)for(int i=0;i<3;i++)Drum(1,t+3.25+i*.25,.25+.2*i,.2);
        }
        Save("02_Quarantine",.176,true,.24);
    }
    static void Isolation(bool chase)
    {
        Song(chase?152:76,chase?24:12);
        int[] roots={35,35,36,35,31,30,35,38,36,35,31,30};
        int[] bells={71,72,78,77,74,71,83,81,78,72,71,66};
        for(int b=0;b<(chase?24:12);b++)
        {
            int root=roots[b%12],t=4*b;
            if(!chase)
            {
                if(b%3!=1) Note(Inst.Sub,t,root,3.1,.32,-.08);
                Note(Inst.Pad,t,root+12,4.2,.23,.32);
                Note(Inst.Cello,t+.21,root+19,3.2,.12,-.49);
                if(b%3!=2)Note(Inst.Glass,t+.5,bells[b],1.8,.29,.54);
                if(b==1||b==5||b==9)Note(Inst.Choir,t+1.25,bells[b]-12,4,.084,-.44);
                if(b%4==2)Note(Inst.Key,t+2.75,bells[b]-12,1,.38,-.38);
            }
            else
            {
                Note(Inst.Cello,t,root+7,3.6,.34,-.3);
                for(int i=0;i<8;i++)
                {
                    int p=root+new[]{12,19,13,12,24,19,13,19}[i];
                    Note(Inst.Cello,t+i*.5,p,.22,(i%3==0?.37:.204),.29);
                    Note(Inst.Pluck,t+i*.5,p+12,.23,.23,-.29);
                    Drum(2,t+i*.5,.51,i%2==0?.22:-.24);
                    if(i%4==0||i==3||i==7&&b%2==1)
                    {
                        Note(Inst.Sub,t+i*.5,root,.4,.59,0);
                        Drum(0,t+i*.5,1.12,0);
                    }
                }
                Drum(4,t+1.5,.88,-.27);
                Drum(1,t+3,.66,.37);
                if(b%2==0)Note(Inst.Horn,t+.5,bells[b%12]-12,2.63,.36,.13);
                if(b%4==3)for(int j=0;j<4;j++)Drum(1,t+3+j*.25,.23+.11*j,-.21);
            }
        }
        Save(chase?"03_Pursuit":"03_DeadAir",chase?.164:.118,true,chase?.3:.72);
    }
    // One length and clock for all three independent stems.
    static void Citadel(int layer)
    {
        Song(108,16);
        int[] bass={38,34,31,33,38,36,34,33,41,36,38,34,31,34,33,33};
        int[] arc={62,65,69,74,70,69,65,62,67,69,70,74,69,67,64,61,
                   62,69,74,76,79,76,72,67,70,74,77,81,76,73,69,64,
                   77,76,72,69,67,72,76,79,81,77,74,69,70,69,65,62,
                   67,70,74,77,74,70,69,65,64,69,73,76,81,76,73,69};
        for(int b=0;b<16;b++)
        {
            int t=4*b, root=bass[b], third=(root==38||root==31)?3:4;
            if(layer==0)
            {
                Note(Inst.Sub,t,root,3.87,.55,0);
                Note(Inst.Horn,t,root+7,3.54,.27,-.37);
                Note(Inst.Cello,t,root+third+12,3.72,.23,.39);
                Note(Inst.Horn,t,arc[b*4]-12,1.37,.53,-.08);
                Note(Inst.Horn,t+1.5,arc[b*4+1]-12,.4,.39,-.07);
                Note(Inst.Horn,t+2,arc[b*4+2]-12,1.8,.52,.04);
                for(int j=0;j<8;j++)
                    Note(Inst.Cello,t+j*.5,root+new[]{0,7,12,7,0,7,12,19}[j],.25,j%2==0?.39:.23,.18);
                Drum(4,t,1.03,0);Drum(4,t+2.5,.65,-.22);
                if(b%4==0)Drum(3,t,.99,.4);
            }
            if(layer==1)
            {
                for(int j=0;j<8;j++)
                {
                    if(j==0||j==3||j==4||j==7)Drum(4,t+.5*j,.96,j%2==0?.34:-.36);
                    if(j%2==0) Drum(0,t+.5*j,.99,0);
                    Drum(2,t+.5*j,.38,.28);
                    Note(Inst.Pluck,t+.5*j,root+19+((j%3==0)?5:0),.33,.39,-.24);
                }
                Drum(1,t+1,.7,-.3);Drum(1,t+3,.8,.3);
                if(b%2==1)for(int j=0;j<6;j++)Drum(1,t+3+j/6.0,.2+.11*j,-.3);
            }
            if(layer==2)
            {
                Note(Inst.Choir,t,root+12,3.9,.39,.19);
                Note(Inst.Choir,t,root+19,3.9,.28,-.46);
                Note(Inst.Choir,t,root+third+12,3.9,.29,.48);
                for(int j=0;j<4;j++)
                {
                    Note(Inst.Choir,t+j,arc[b*4+j],.87,.43,-.15);
                    Note(Inst.Cello,t+j,arc[b*4+j],.81,.29,.29);
                }
                if(b%2==0)Drum(3,t,1.3,-.34);
            }
        }
        Save(new[]{"04_Throne","04_Engines","04_AshChoir"}[layer],.16,true,layer==1?.28:.51);
    }
    static void Victory()
    {
        Song(88,8); looping=false;
        int[] bass={34,36,38,41,34,36,38};
        int[] melody={65,69,74,72,67,72,76,79,81,77,74,69,72,76,77,81,82,81,77,74,79,76,72,69,74};
        for(int b=0;b<7;b++)
        {
            int t=b*4,root=bass[b],duration=b==6?6:4;
            Drum(4,t,.72,0);
            if(b%3==0)Drum(3,t,.8,-.28);
            Note(Inst.Pad,t,root,duration,.53,0);
            Note(Inst.Horn,t,root+12,duration-.23,.32,-.42);
            Note(Inst.Choir,t,root+19,duration-.2,.33,.39);
            Note(Inst.Choir,t,root+16-(b==2?1:0),duration-.2,.22,-.24);
            for(int j=0;j<4&&j+t<melody.Length;j++)
            {
                Note(Inst.Glass,t+j,melody[t+j],b==6?4:.85,.36,.24);
                Note(Inst.Cello,t+j,melody[t+j]-12,b==6?5:.76,.36,-.14);
            }
        }
        Save("05_Sunrise",.162,true,.63);
    }
    static void Main(string[] args)
    {
        if(File.ReadAllText(".git/HEAD").Trim()!="ref: refs/heads/final") throw new Exception("final only");
        for(int i=0;i<Size;i++)wave[i]=Math.Sin(Tau*i/Size);
        dir="Assets/AudioV3";
        Directory.CreateDirectory(dir);
        Laboratory(); Combat(); Isolation(false); Isolation(true);
        for(int s=0;s<3;s++)Citadel(s);
        Victory();
        Effects();
    }
}
