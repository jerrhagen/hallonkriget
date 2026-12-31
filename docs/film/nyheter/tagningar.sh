. /tmp/claude-0/s/939721030900/scratchpad/miljo.sh
U=$UTKAST; T="python3 $S/tag.py"; F="--timme=dag --regn=0"
a() { $T a2 480 --ark 38 -- --karta=slagfaltet --kamera=40.5,28 --zoom=1 $F $U "--klicka=trupp:rafsbrigaden,8,40,28;trupp:rafsbrigaden,7,43,28,1;slar:rafsbrigaden,1;v110;folk:rafsbrigaden;v35;p92,342;v25;92,342;aka:34,28,0.65,60;v5;p760,600;v30;laget"; }
b() { $T b2 340 --ark 30 -- --karta=slagfaltet --kamera=36,28 --zoom=0.72 $F $U "--klicka=trupp:slangbellepojkarna,10,38,28;trupp:rafsbrigaden,10,47,28,1;slar:rafsbrigaden,1;v20;folk:slangbellepojkarna;v28;p@33.5,28;v10;h@33.5,28;v5;laget"; }
c1() { $T c1 190 --ark 38 -- --karta=slatten --platser $F $U --film --motiv=enhet:ganget --sida=0 --drojsmal=14 "--bana=0:-0.5,0,2.6;7:0,0,3.2"; }
c2() { $T c2 160 --ark 38 -- --karta=slatten --platser $F $U --film --motiv=enhet:ganget --sida=1 --drojsmal=14 "--bana=0:-0.5,-0.2,2.3;7:0,-0.2,2.9"; }
c3a() { $T c3a 420 --ark 25 -- --karta=slatten --platser --kamera=39.4,36.3 --zoom=0.85 $F $U "--klicka=trupp:ganget,4,37,36;trupp:ganget,4,44,36,1;tyst;slar:ganget,1;folk:ganget;p90,400;v8;90,400;v5;p760,620;slar:ganget,1;v6;aka:43,35,1.25,80;v10;laget"; }
c3b() { $T c3b 420 --ark 25 -- --karta=slatten --platser --kamera=39.4,36.3 --zoom=0.85 $F $U "--klicka=trupp:ganget,4,37,36;trupp:ganget,4,45,36,1;tyst;slar:ganget,1;folk:ganget;p90,400;v8;90,400;v5;p760,620;slar:ganget,1;v20;laget"; }
d() { $T d1 560 --ark 47 -- --karta=grannarna --snabbstart --kamera=14,22 --zoom=0.7 $F $U "--klicka=p1020,470;tyst;trupp:rafsbrigaden,8,22,42,1;tar:rafsbrigaden,1,lanthandeln;v260;tyst;laget;R;v10;tyst;v60;laget"; }
e() { $T e1 510 --ark 38 -- --karta=grannarna --dator --spola=55 --kamera=11,27 --zoom=0.9 $F $U "--klicka=p700,560;tyst;v20;aka:34,28,0.08,140;v240;striden:0.8,130"; }
f() { $T f1 540 --ark 45 -- --uppdrag=mobilisering --kamera=37.5,28.5 --zoom=0.75 $F $U "--klicka=trupp:hogaffelgardet,8,41,27;tyst;v25;folk:rafsbrigaden;v10;Ctrl+1;v25;folk:hogaffelgardet;v10;Ctrl+2;v30;1;v25;p@37,30;v12;h@37,30;v40;2;v25;p@41,30;v12;h@41,30;v50;F6;v90;laget"; }
g() { $T g1 420 --ark 38 -- --karta=slagfaltet --kamera=48,28 --zoom=0.4 $F $U "--klicka=p760,712;slar:rafsbrigaden,0;slar:hogaffelgardet,0;slar:gasskvadronen,0;slar:honschocktruppen,0;slar:slangbellepojkarna,0;slar:angpiskan,0;slar:rosa,0;t50;laget;striden:0.4,1;v50;striden:0.8,150;v200"; }
for x in "$@"; do $x; done
