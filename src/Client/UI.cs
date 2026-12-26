using System;
using System.IO;
using UnityEngine;
namespace Echo;
internal static class UI{
 static Texture2D[] art=new Texture2D[47];
 static readonly string[] RankFiles=["6a9ea2bb05dd081b7c075474.png","6a9ea2c174a7863a0a081fb2.png","6a9ea2c738c444da160c0e07.png","6a9ea2d496d27802c90d9354.png","6a9ea2e6cdb700b4cb05a16c.png","6a9ea2ef209c6302a605cbc8.png","6a9ea2f6fed3028c7702cfc0.png"];
 static readonly Texture2D[] Badges=new Texture2D[7];
 static readonly bool[] Tried=new bool[7];
 public static void RankIcon(int i,int x,int y,int size){
  if(Event.current.type!=EventType.Repaint)return;
  if(!Tried[i]){
   Tried[i]=true;
   try{
    string path=Path.Combine(BepInEx.Paths.GameRootPath,"SPT_Runtime","SPT_Data","images","league","rank",RankFiles[i]);
    if(File.Exists(path)){
     var tex=new Texture2D(2,2);
     if(ImageConversion.LoadImage(tex,(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)File.ReadAllBytes(path),true)){
      tex.hideFlags=HideFlags.HideAndDontSave;Badges[i]=tex;
     }else UnityEngine.Object.Destroy(tex);
    }
   }catch(Exception e){Console.WriteLine("[Echo rank] "+e.Message);}
  }
  if(Badges[i])GUI.DrawTexture(new Rect(x,y,size,size),Badges[i],ScaleMode.ScaleToFit,true);
  else Label(x,y,size,size,(i+1).ToString("00"),18,0xf4bd63,1);
 }
 static readonly Texture2D[] icons=new Texture2D[Season.Ids.Length];
 static readonly bool[] triedIcon=new bool[Season.Ids.Length];
 public static void PerkIcon(int i,int x,int y,int size){
  if(Event.current.type!=EventType.Repaint)return;
  var entry=PerkBook.Get(i,false);
  if(entry!=null&&!triedIcon[i]){
   triedIcon[i]=true;
   try{
    if(File.Exists(entry.PathName)){
     var tex=new Texture2D(2,2);
     if(ImageConversion.LoadImage(tex,(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)File.ReadAllBytes(entry.PathName),true)){
      tex.hideFlags=HideFlags.HideAndDontSave;icons[i]=tex;
     }else UnityEngine.Object.Destroy(tex);
    }
   }catch(Exception ex){Console.WriteLine("[RoT] perk icon "+ex.Message);}
  }
  if(icons[i])GUI.DrawTexture(new Rect(x,y,size,size),icons[i],ScaleMode.ScaleToFit,true);
  else Label(x,y,size,size,"i",18,0x80dcc4,1);
 }
 static readonly Texture2D[] bands=new Texture2D[20];
 public static void Band(int i,int x,int y,int w,int a,int b){
  if(Event.current.type!=EventType.Repaint)return;
  if(!bands[i]){
   var t=new Texture2D(64,2,TextureFormat.RGBA32,false);
   t.wrapMode=TextureWrapMode.Clamp;t.hideFlags=HideFlags.HideAndDontSave;
   for(int n=0;n<64;n++){var color=Color.Lerp(Tint(a,.34f),Tint(b,.09f),n/63f);t.SetPixel(n,0,color);t.SetPixel(n,1,color);}
   t.Apply(false,true);bands[i]=t;
  }
  GUI.DrawTexture(new Rect(x,y,w,30),bands[i]);
 }
 static GUIStyle style,navZh,navEn;
 // Match the active Unity font and padding. Reuse measurements across repaint events.
 static readonly System.Collections.Generic.Dictionary<(string,int,int,int,bool),int> fitted=new();
 static GUIContent probe;
 static int FitRussian(GUIStyle target,string text,int width,int height,int requested,bool single=false){
  if(string.IsNullOrEmpty(text)||width<=0||height<=0)return requested;
  var key=(text,width,height,requested,single);
  if(fitted.TryGetValue(key,out var cached))return cached;
  probe??=new GUIContent();
  probe.text=text;
  int size=requested;
  var wrap=target.wordWrap;
  try{
   for(;size>11;size--){
    target.fontSize=size;
    target.wordWrap=false;
    var plain=target.CalcSize(probe);
    if(plain.x<=width-4&&plain.y<=height-2)break;
    if(single||height<2*size+3)continue;
    target.wordWrap=true;
    if(target.CalcHeight(probe,width-4)<=height-2)break;
   }
  }finally{target.wordWrap=wrap;probe.text="";}
  if(fitted.Count>=2048)fitted.Clear();
  return fitted[key]=size;
 }
 static Font navFont;
 public static void NavLabel(int x,string text,bool selected,bool hover){
  if(Event.current.type!=EventType.Repaint)return;
  bool en=Language.English;
  var nav=en?navEn:navZh;
  if(nav==null){
   nav=new GUIStyle(GUI.skin.label);
   nav.alignment=TextAnchor.MiddleCenter;nav.wordWrap=false;nav.richText=false;nav.clipping=TextClipping.Clip;
   if(en)navEn=nav;
   else{
    navZh=nav;
    try{
     navFont=Font.CreateDynamicFontFromOSFont("SimSun",20);
     if(navFont&&navFont.HasCharacter('段')){navFont.hideFlags=HideFlags.HideAndDontSave;nav.font=navFont;}
    }catch(Exception){ /* Use the existing game font on unsupported systems. */ }
   }
  }
  text=Language.Text(text);
  nav.fontSize=Language.Russian?FitRussian(nav,text,108,34,17,true):en?Math.Min(17,Math.Max(12,174/Math.Max(1,text.Length))):20;
  nav.normal.textColor=Tint(selected?0xfffce8:hover?0xf3f3e9:0xc0cac6);
  GUI.Label(new Rect(x,30,108,selected?34:36),text,nav);
 }
 static Color Tint(int c,float alpha=1)=>new Color((c>>16)/255f,((c>>8)&255)/255f,(c&255)/255f,alpha);
 public static void Fill(int x,int y,int w,int h,int c,float a=1){
  if(Event.current.type!=EventType.Repaint||w<=0)return;
  var old=GUI.color;GUI.color=Tint(c,a);GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=old;
 }
 public static void Image(int i,int x,int y,int w,int h)=>DrawArt(i,x,y,w,h,-1);
 public static void FoxPortrait(int role,int x,int y,int w,int h)=>DrawArt(46,x,y,w,h,role);
 static void DrawArt(int i,int x,int y,int w,int h,int role){
  if(Event.current.type!=EventType.Repaint)return;
  if(!art[i]){
   using var src=typeof(UI).Assembly.GetManifestResourceStream("echo"+i+".png");
   using var bytes=new MemoryStream();src.CopyTo(bytes);
   var tex=new Texture2D(2,2);
   ImageConversion.LoadImage(tex,(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)bytes.ToArray(),true);
   tex.filterMode=i>=12?FilterMode.Bilinear:FilterMode.Point;tex.hideFlags=HideFlags.HideAndDontSave;art[i]=tex;
  }
  if(role<0)GUI.DrawTexture(new Rect(x,y,w,h),art[i]);
  else{
   float inset=3f/art[i].height;
   GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),art[i],new Rect(0,(2-role)/3f+inset,1,1f/3f-2*inset));
  }
 }
 public static void Label(int x,int y,int w,int h,string label,int size,int c,int align=0){
  if(Event.current.type!=EventType.Repaint)return;
  if(!(x==725||x==869||x==671||x==535||x==65&&y==207))label=Language.Text(label);
  if(Language.English&&!Language.Russian&&label!=null&&label.Length*size*0.54>w&&h<2.4*size)size=Math.Max(11,(int)(w/(label.Length*0.54)));
  style??=new GUIStyle(GUI.skin.label);
  style.richText=false;style.wordWrap=true;style.clipping=TextClipping.Clip;
  style.fontSize=Language.Russian?FitRussian(style,label,w,h,size):size;
  style.alignment=align==0?TextAnchor.MiddleLeft:align==1?TextAnchor.MiddleCenter:TextAnchor.MiddleRight;
  style.normal.textColor=Tint(c);
  GUI.Label(new Rect(x,y,w,h),label,style);
 }
 public static bool Hover(int x,int y,int w,int h)=>new Rect(x,y,w,h).Contains(Event.current.mousePosition);
 public static bool Hit(int x,int y,int w,int h)=>SoundFx.Click(x,y,w,h,GUI.Button(new Rect(x,y,w,h),"",GUIStyle.none));
 public static bool Small(int x,int y,int w,string text,bool selected=false){
  Fill(x,y,w,36,selected?0x38645a:Hover(x,y,w,36)?0x345053:0x233237);
  Label(x,y,w,36,text,15,0xe7eadc,1);
  return Hit(x,y,w,36);
 }
}
