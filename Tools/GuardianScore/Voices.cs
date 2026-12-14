using System;

partial class GuardianScore
{
    // All diegetic sources are mono for Unity's listener-relative spatialisation.
    static void Effects()
    {
        string[] names={"Plant","Pumps","Numbers","Furnace","Broadcast","Scanner","Klaxon","Stride","Breath",
            "Contact","Windup","ShockBurst","ShortCircuit","Boot","Roar","Seethe","Fall","Gather","Palm","Rupture","Incoming","Impact","Ray","Pulse","Bootstep","Gasp","Skid","Breach"};
        double[] time={19,16,25,18,9,5,6,.79,8, 1.26,.78,1.58,1.63,1.52,3.56,2.75,3.09,2,1.64,1.35,1.89,1.72,.86,1.9,.26,1.2,.82,1.79};
        for(int k=0;k<names.Length;k++)
        {
            bool loop=k<9 && k!=7;
            bool stereo=k<=3;
            Begin(time[k],loop);
            double phase=0,sub=0,low=0,slow=0,mid=0,hi=0,old=0,cell=0,env=0;
            double tone=0,tone2=0,rc=0,rc2=0,larynx=0,formant=0,throat=0,voice=0;
            for(int i=0;i<N;i++)
            {
                double t=i/(double)Rate,u=t/time[k],n=Rand();
                slow+=.009*(n-slow); low+=.033*(n-low); mid+=.159*(n-mid); hi+=.55*(n-hi);
                double rumble=slow*10,rustle=(low-slow)*6,air=(hi-mid)*1.52;
                // Moving resonators for radio interference, breathing and throat formants.
                double f1= .049+.012*Sin(.47*t), f2=.164+.025*Sin(t*.71);
                rc+=f1*(n-tone-.21*rc);tone+=rc*f1;
                rc2+=f2*(n-tone2-.13*rc2);tone2+=rc2*f2;
                if(i%321==0)cell=Rand();
                double s=0,p=0;
                double pulse=Sat(.5+.5*Sin(t*2.14));
                double swell=Math.Sin(u*Math.PI),attack=Sat(t*52);
                double alarm=Sat(.46+.65*Sin(t*.61));
                
                switch(k)
                {
                    case 0: // fans, paired pressure release, distant isolation alarm
                        s=.27*rumble+.12*rustle+.12*Sin(t*50)+.06*Sin(t*100+.24*Sin(3*u));
                        s+=.086*tone2*(.3+.7*pulse)+.31*Bell(t,11.3,1.4)*air;
                        s+=.13*(Bell(t,4,.24)+Bell(t,4.62,.24)+Bell(t,15,.21))*Sin(t*598+1.2*Sin(t*2));
                        p=.57*Sin(u); break;
                    case 1:
                        s=.32*rumble+.21*rustle+.22*tone*alarm+.09*Sin(60*t)+.04*Sin(181*t);
                        s+=Math.Pow(pulse,9)*(.23*air+.29*Sin(103*t));
                        s+=.43*(Bell(t,6,.7)+Bell(t,13,.52))*(tone2+rustle);
                        p=.48*Sin(u*2); break;
                    case 2:
                        env=Bell(t,4.8,.59)+Bell(t,14.3,1.59)+Bell(t,20.45,.47);
                        s=.15*rumble+.1*Sin(t*46+.23*Sin(u*4))+.11*tone*alarm+
                            env*(.64*tone2*cell+.11*air+.26*tone*Sin(t*118))+.36*Bell(t,8,.04)*n;
                        p=.59*Sin(2*u+.13); break;
                    case 3:
                        s=.44*rumble+.21*rustle+.075*air*alarm+.45*tone*(.45+.48*Sin(t*.17));
                        s+=.47*(Bell(t,4,.33)+Bell(t,15,.49))*rumble+.05*Sin(t*37);
                        p=.35*Sin(3*u); break;
                    case 4:
                        s=.18*rumble+.32*tone+.33*tone2*cell+.1*air+.12*Sin(102*t+.57*Sin(t*6));
                        s*=.63+.29*Sin(3*u)+.13*cell; break;
                    case 5:
                        phase+=(73+4*Sin(u*3))/Rate;
                        s=.61*Sin(phase)+.29*Sin(phase*2.02)+.18*tone2*(.3+alarm)+.035*air+.11*Sin(t*713+Sin(t*16))*Math.Pow(pulse,5);
                        break;
                    case 6:case 9:case 10:case 11:case 12:case 13:
                        double f=k==6?445+135*Sin(u*7-.21):k==9?348+417*Sat(t*4)-380*u*u:
                            k==10?107+730*u*u:k==11?198+479*Math.Exp(-4*u):k==12?62+445*(1-u):112+443*Sat(1.4*u);
                        if(k==12||k==13)f*=1+.11*cell;
                        phase+=f/Rate;
                        double speaker=Math.Tanh(2.2*(Sin(phase+.04*Sin(phase*2.07))+.36*Sin(phase*1.493)+.18*Sin(phase*3)));
                        s=speaker*.63+Sin(phase*.496)*.26+tone2*.19+rustle*.13;
                        if(k==6) s=s*(.62+.22*Sin(u*11))+.28*Sin(phase*.25);
                        if(k==10) s=(s+Sin(phase*.46)*.66+air*u*.46)*(.2+.8*u);
                        if(k==11)s=(s+.82*rumble+.75*Sin(t*55+3*Sin(t*2))+.32*air)*Math.Exp(-2.94*u);
                        if(k==12)s=((cell>-.36?s:.12*s)+air*.36+tone*cell)*Math.Exp(-1.81*u);
                        if(k==13)s=s*(u<.48?(cell>.06?.83:.2):1);
                        if(k==9||k==13)s*=Sat((1-u)*3.8);
                        break;
                    case 7: case 24:
                        double weight=k==7?1:.26;
                        s=weight*(Sin(63*t+1.6*Sat(t*14))+.7*rumble)*Math.Exp(-8*u)+
                            (.56*rustle+.21*air+.57*tone)*(Math.Exp(-17*u)+.56*Bell(u,.25,.075));
                        break;
                    case 8:
                        s=(.34*rumble+.3*rustle+.64*tone+.15*tone2)*(.45+.36*Sin(2*u-.22))+.12*Sin(42*t+.7*Sin(t*5));
                        break;
                    case 14:case 15:case 16:case 25:
                        double sweep=k==16?1-u:k==15?.68+.33*Sin(2.4*u):Math.Sin(Math.PI*Math.Pow(u,.62));
                        double pitch=(k==25?84:39)+sweep*(k==15?59:37)+5.6*Sin(t*14)+4*cell;
                        phase+=pitch/Rate;
                        sub+=pitch*.506/Rate;
                        double glottis=Math.Tanh(2.75*Sin(phase+.053*Sin(phase*3.13))+.83*rumble);
                        s=.55*glottis+.58*Sin(sub)+.31*Sin(phase*1.51)+.6*tone*glottis+.2*tone2+.46*rustle+
                            .34*Sin(phase*4.94+.23*glottis)+.16*Sin(phase*9.07);
                        // Nonlinear vocal folds excite two resonances swept through the howl.
                        double rasp=Math.Tanh(4*Sin(phase*1.51+.035*rustle)+.8*Sin(sub*3.9));
                        double a=.071+.059*sweep,b=.19+.054*sweep;
                        larynx+=a*(rasp-formant-.156*larynx); formant+=larynx*a;
                        throat+=b*(rasp-voice-.142*throat); voice+=throat*b;
                        s=.52*s+.57*formant+.45*voice+.29*rasp+.56*glottis;
                        s*=Sat(t*13)*Sat((1-u)*2.45)*(.85+.1*Sin(t*8.6));
                        if(k==16)s+=(.96*rumble+.28*air+.69*Sin(t*37))*Bell(u,.68,.2);
                        break;
                    case 17:
                        phase+=(54+325*u*u)/Rate;
                        s=(Sin(phase)+Sin(phase*1.503)+tone+rustle+.43*air*u)*(.11+.89*u)*(.69+.27*Sin(phase*.04));break;
                    case 18:case 19:case 21:case 23:case 27:
                        double hz=k==18?42:k==19?77:k==21?49:k==27?28:37;
                        phase+=(hz+125*Math.Exp(-31*t))/Rate;
                        s=(Sin(phase)+.49*Sin(1.53*phase)+1.44*rumble+.65*rustle+.19*air)*Math.Exp(-3.6*u);
                        if(k==18)s+=Math.Exp(-39*t)*(.7*n+.75*Sin(t*148));
                        if(k==19)s+=(.65*tone2*cell+.59*air+.74*tone+.7*rustle)*(.96+.54*Sin(t*12))*Sat(1.22-1.6*u);
                        if(k==21)s+=(.67*air+rustle+tone2)*Math.Exp(-6*u)+.74*rumble*Bell(u,.4,.24);
                        if(k==23||k==27)s+=Sin(phase*3.27+Sin(phase*2))*.64*Sat(1-u)+.8*tone*Bell(u,.4,.2);
                        break;
                    case 20:
                        phase+=(1150-880*u)/Rate;
                        s=(.5*air+tone2+.9*rustle+.61*Sin(phase+.6*Sin(phase*1.51))+.72*rumble)*u*u;break;
                    case 22:
                        phase+=(121+24*Sin(t*2.1))/Rate;
                        s=(Sin(phase+1.7*Sin(phase*2.96))+.7*Sin(phase*.48)+.71*rustle+.24*air)*(.79+.21*Sin(t*39))*Sat((1-u)*5);break;
                    case 26:s=(air*.32+rustle+.6*tone)*Math.Pow(swell,3);break;
                }
                if(loop)s*=Sat(t/.085)*Sat((time[k]-t)/.085);
                else s*=attack;
                old+=.75*(s-old);
                Put(i,old,p);
            }
            Save(names[k],stereo?.117:k==24?.153:.208,stereo,k==24?.09:k<9?.28:.34);
        }
    }
}
