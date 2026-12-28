namespace Echo;
internal static class ScanViewport {
 // The gameplay camera may render into the lower-left part of a full-size
 // target before upscaling. The UAV mask already spans the whole projection.
 internal static (float x,float y,float width,float height) Output(
  float x,float y,float w,float h,int width,int height,bool gameplay){
  if(width<=0||height<=0||!(w>0&&h>0))return default;
  float tolerance=1.5f/System.Math.Min(width,height);
  if(gameplay&&System.Math.Abs(x)*width<.5f&&System.Math.Abs(y)*height<.5f&&
     w<1&&h<1&&System.Math.Abs(w-h)<=tolerance)
   return (0,0,width,height);
  return (x*width,(1f-(y+h))*height,w*width,h*height);
 }
}
internal static class RoleEffects {
 internal static float Movement(int role,bool sprint,bool runner,bool s2,bool heavy){
  float bonus=sprint&&runner?(s2?1.15f:1.05f):1f;
  float factor=role==1?.92f:role==2?System.Math.Min(1.08f,1.15f/bonus):1f;
  return factor*(sprint&&heavy?.95f:1f);
 }
 internal static int WeightDelta(int role,bool heavy,bool upper)=>
  System.Math.Min(35,(role==1&&upper?20:0)+(heavy?(upper?30:5):0));
 internal static int CarryBonus(int role,bool heavy,bool logistics)=>WeightDelta(role,heavy,true)+(logistics?10:0);
 internal static float DisplayLimit(float raw,int bonus,float physical)=>
  raw<=0||bonus==0?raw:physical>0?physical:raw+bonus;
 internal static float Limit(float current,float previous,float delta)=>
  current<=0||current==previous?current:current+delta;
 internal static float Drill(float original)=>(1f+original)*1.15f-1f;
}
internal sealed class SyncWindow {
 public int Sent{get;private set;}
 public bool Active{get;private set;}
 float deadline,retry;
 public void Begin(float now){Sent=0;Active=true;deadline=now+25;retry=now+1;}
 public void Stop()=>Active=false;
 public bool Expired(float now)=>Active&&now>=deadline;
 public bool StartRequest(float now,bool pending){
  if(!Active||pending||now<retry||Expired(now)||Sent>=5)return false;
  Sent++;retry=now+(Sent<3?2:4);return true;
 }
}

internal static class HordePolicy{
 public static bool InRing(float meters)=>meters>=45&&meters<=150;
 public static bool Pursue(bool heavy,float squared)=>squared>4&&(heavy||squared<=110*110);
 public static int DefaultLimit(bool heavy,bool team)=>heavy?(team?18:14):(team?16:10);
 public static float ZoneScore(float minPlayer,float nearest,float mean,int nearby,bool repeated){
  if(minPlayer<45||!InRing(nearest)||mean>150)return float.MaxValue;
  return (nearest>100?300:0)+System.Math.Abs(nearest-55)+System.Math.Max(0,mean-65)+System.Math.Min(nearby,6)*5+(repeated?40:0);
 }
 public static int Slice(int budget,int alive,int humans,int cap=0)=>humans<=0?0:System.Math.Max(0,System.Math.Min(System.Math.Min(3,budget),(cap>0?cap:DefaultLimit(true,humans>1))-alive));
 public static int Delay(bool heavy,bool team,bool complete,System.Random rng)=>
  heavy?(complete?rng.Next(35,51):team?rng.Next(15,26):rng.Next(18,30)):(complete?rng.Next(90,121):team?rng.Next(24,41):rng.Next(30,51));
 public static int Amount(int humans,int alive,bool started,bool complete,int random,bool heavy=false,int cap=0){
  if(humans<1)return 0;
  bool team=humans>1;
  int room=(cap>0?cap:DefaultLimit(heavy,team))-alive;
  int batch=complete?(heavy?(team?5:3):2):!started?(heavy?(team?10:6):(team?8:5))-alive:team?(heavy?6:5)+random%4:(heavy?4:3)+random%3;
  return System.Math.Max(0,System.Math.Min(room,batch));
 }
}

