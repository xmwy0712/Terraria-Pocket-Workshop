using System;
using System.Reflection;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using X=Microsoft.Xna.Framework;
using G=Microsoft.Xna.Framework.Graphics;
using K=Microsoft.Xna.Framework.Input;
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyTitle("随身工坊 · Terraria 单人插件")]
static class Pack {
 const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static Type main;
 static X.Game game;
 static object Get(object o,string name){
    Type t=o as Type ?? o.GetType(); var f=t.GetField(name,Flags);
    if(f!=null)return f.GetValue(o is Type?null:o);
    return t.GetProperty(name,Flags).GetValue(o is Type?null:o,null);
 }
 static int N(object o,string n){return Convert.ToInt32(Get(o,n));}
 static void Set(object o,string name,object v){
    var f=(o as Type??o.GetType()).GetField(name,Flags);
    f.SetValue(o is Type?null:o,Convert.ChangeType(v,f.FieldType));
 }
 static bool Online(){return N(main,"netMode")==1;}
 static string ModeTitle(){return Online()?"多人模式":"单人模式";}
 static object Player(){
    int mode=N(main,"netMode");
    if((bool)Get(main,"gameMenu")||(mode!=0&&mode!=1)||(bool)Get(main,"dedServ"))return null;
    int i=N(main,"myPlayer");var a=(Array)Get(main,"player");
    if(i<0||i>=255||a==null||i>=a.Length)return null;
    var p=a.GetValue(i);
    return p!=null&&(bool)Get(p,"active")&&!(bool)Get(p,"dead")?p:null;
 }
 class Slot{
    public object p,item;public int world,index,id,prefix,n,max,mode;public string name;
    public Slot(object player,int k){
      p=player;index=k;world=N(main,"worldID");mode=N(main,"netMode");item=((Array)Get(p,"inventory")).GetValue(k);
      id=N(item,"type");n=N(item,"stack");max=N(item,"maxStack");prefix=N(item,"prefix");name=(string)Get(item,"Name");
    }
    public bool Write(int value){
      if(p!=Player()||world!=N(main,"worldID")||mode!=N(main,"netMode")||index<0||index>=50||id<=0||n<=0||n>max||value<1||value>max)return false;
      var a=(Array)Get(p,"inventory");
      if(a.GetValue(index)!=item||N(item,"type")!=id||N(item,"prefix")!=prefix||N(item,"stack")!=n||N(item,"maxStack")!=max)return false;
      for(int j=0;j<a.Length;j++)if(j!=index&&a.GetValue(j)==item)return false;
      Set(item,"stack",value);return true;
    }
 }
 static List<Slot> list=new List<Slot>();
 static Slot undo;static int old,sel,world,mode;
 static object owner;
 static string input="",msg="";
 static bool open,priorBlock,dirty,replace;
 static bool[] buffs=new bool[6];
 static string[] labels={"免伤","生命","魔力","呼吸","飞行","锁时"};
 static double clock;static bool day;
 static void Pick(int i){
    sel=list.Count==0?0:(i+list.Count)%list.Count;input=list.Count==0?"":list[sel].n.ToString();replace=true;dirty=true;msg="";
 }
 static void Refresh(object p,int index){
    list.Clear();var a=(Array)Get(p,"inventory");int k=0;
    for(int j=0;j<Math.Min(50,a.Length);j++){
      var it=a.GetValue(j);if(it==null||N(it,"type")<=0||N(it,"stack")<=0)continue;
      if(j==index)k=list.Count;list.Add(new Slot(p,j));
    }
    Pick(k);
 }
 static bool Locked(){
    try{
      var m=owner==null?null:owner.GetType().GetMethod("HasLockedInventory",Flags,null,Type.EmptyTypes,null);
      return m!=null&&m.ReturnType==typeof(bool)&&(bool)m.Invoke(owner,null);
    }catch{return false;}
 }
 static bool Sync(){
    if(!Online())return true;
    try{
      var m=main.GetMethod("TrySyncingMyPlayer",Flags,null,Type.EmptyTypes,null);
      if(m==null||!m.IsStatic)return false;
      m.Invoke(null,null);return true;
    }catch{return false;}
 }
 static void Apply(bool revert){
    Slot s=revert?undo:list.Count==0?null:list[sel];dirty=true;
    if(s==null){msg=revert?"暂无可撤销的修改":"背包里没有物品";return;}
    int v=old;
    if(!revert&&(!int.TryParse(input,out v)||v<1||v>s.max)){msg="请输入 1 到 "+s.max+" 之间的整数";return;}
    if(v==s.n){msg="数量未改变";return;}
    if(Player()!=owner||N(main,"worldID")!=world||N(main,"netMode")!=mode||s.mode!=mode){msg="物品或场景已变化，请按 R 刷新";return;}
    bool online=Online();
    if(online&&Locked()){msg="联机背包操作进行中，请稍后再试";return;}
    if(!s.Write(v)){msg="物品或场景已变化，请按 R 刷新";return;}
    old=s.n;undo=revert?null:new Slot(s.p,s.index);
    bool synced=online?Sync():true;
    Refresh(s.p,s.index);
    string tail=online?(synced?"   ·   联机效果以服务器为准":"   ·   等待游戏同步，以服务器为准"):"";
    msg=(revert?"已撤销  ":"已修改  ")+s.name+"   "+s.n+" → "+v+tail;
 }
 static void Close(){
    if(open)Set(main,"blockInput",priorBlock);open=false;binding=false;hot=0;
 }
 static void Reset(){
    Close();owner=null;undo=null;list.Clear();Array.Clear(buffs,0,buffs.Length);mode=0;
 }
 static void Tick(){
    if(owner==null)return;
    try{
      if(Player()!=owner||N(main,"worldID")!=world||N(main,"netMode")!=mode){Reset();return;}
      if(open){Set(main,"blockInput",true);Set(owner,"mouseInterface",true);}
      if(buffs[0]){Set(owner,"immune",true);Set(owner,"immuneTime",6);}
      if(buffs[1])Set(owner,"statLife",N(owner,"statLifeMax2"));
      if(buffs[2])Set(owner,"statMana",N(owner,"statManaMax2"));
      if(buffs[3])Set(owner,"breath",N(owner,"breathMax"));
      if(buffs[4]){Set(owner,"wingTime",N(owner,"wingTimeMax"));Set(owner,"rocketTime",N(owner,"rocketTimeMax"));}
      if(buffs[5]&&mode==0){Set(main,"time",clock);Set(main,"dayTime",day);}
    }catch(Exception ex){Fail(ex);}
 }
 static void Toggle(int i){
    if(i==5&&Online()){dirty=true;msg="多人模式不可用：锁时由服务器决定";return;}
    if(i==5&&!buffs[i]){clock=(double)Get(main,"time");day=(bool)Get(main,"dayTime");}
    buffs[i]=!buffs[i];dirty=true;msg=labels[i]+(buffs[i]?"已开启":"已关闭");
 }
 const int W=752,H=560;
 // The shortcut belongs to this Terraria plugin, never to the game's current directory.
 const K.Keys DefaultKey=K.Keys.OemQuestion;
 static K.Keys toggleKey=DefaultKey;
 static bool binding;
 static string bindNote="";
 static string KeyFile { get { return Path.Combine(Path.GetDirectoryName(typeof(Pack).Assembly.Location),"TerrariaPanel.hotkey.ini"); } }
 static bool Allowed(K.Keys k){
    return (k>=K.Keys.A&&k<=K.Keys.Z&&k!=K.Keys.R&&k!=K.Keys.Z)
       ||(k>=K.Keys.F1&&k<=K.Keys.F12)||k==K.Keys.OemQuestion||k==K.Keys.Divide
       ||k==K.Keys.Home||k==K.Keys.PageUp||k==K.Keys.PageDown||k==K.Keys.Insert
       ||k==K.Keys.Delete||k==K.Keys.OemTilde||k==K.Keys.OemComma||k==K.Keys.OemPeriod;
 }
 static string KeyLabel(){
    switch(toggleKey){
      case K.Keys.OemQuestion:return "/";
      case K.Keys.Divide:return "Num/";
      case K.Keys.PageUp:return "PgUp";
      case K.Keys.PageDown:return "PgDn";
      case K.Keys.Delete:return "Del";
      case K.Keys.Insert:return "Ins";
      case K.Keys.OemTilde:return "｀";
      case K.Keys.OemComma:return ",";
      case K.Keys.OemPeriod:return ".";
      default:return toggleKey.ToString();
    }
 }
 static bool KeyFileOK(string file){
    var info=new FileInfo(file);
    return info.Exists&&info.Length<=96&&(info.Attributes&FileAttributes.ReparsePoint)==0;
 }
 static void LoadKey(){
    toggleKey=DefaultKey;
    try{
      string file=KeyFile;
      if(!KeyFileOK(file))return;
      string line=File.ReadAllText(file,System.Text.Encoding.UTF8).Trim();
      const string prefix="Toggle=";
      if(!line.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return;
      string value=line.Substring(prefix.Length).Trim();
      K.Keys candidate;
      if(Enum.TryParse<K.Keys>(value,true,out candidate)&&Allowed(candidate)
         &&string.Equals(candidate.ToString(),value,StringComparison.OrdinalIgnoreCase))toggleKey=candidate;
    }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static bool SaveKey(K.Keys key){
    string tmp=null;
    try{
      string file=KeyFile;
      if(File.Exists(file)&&!KeyFileOK(file))return false;
      tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
      using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
      using(var writer=new StreamWriter(stream,new System.Text.UTF8Encoding(false)))writer.WriteLine("Toggle="+key);
      if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
      tmp=null;return true;
    }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    finally{if(tmp!=null)try{File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}
 }
 static void EndBinding(){
    binding=false;dirty=true;hot=0;bindNote="";down=true;
 }
 static void Bind(K.Keys key){
    if(!Allowed(key)){bindNote="这个键已保留，请换一个键";dirty=true;return;}
    bool saved=SaveKey(key);toggleKey=key;EndBinding();
    msg=(saved?"已保存快捷键  ":"无法保存，本次使用  ")+KeyLabel()+"    ·    按此键打开或关闭面板";
 }
 static bool Modified(K.KeyboardState state){
    return state.IsKeyDown(K.Keys.LeftControl)||state.IsKeyDown(K.Keys.RightControl)
        ||state.IsKeyDown(K.Keys.LeftShift)||state.IsKeyDown(K.Keys.RightShift)
        ||state.IsKeyDown(K.Keys.LeftAlt)||state.IsKeyDown(K.Keys.RightAlt)
        ||state.IsKeyDown(K.Keys.LeftWindows)||state.IsKeyDown(K.Keys.RightWindows);
 }
 static bool InputFlag(Type t,string field){
    var f=t==null?null:t.GetField(field,Flags);
    return f!=null&&f.IsStatic&&f.FieldType==typeof(bool)&&(bool)f.GetValue(null);
 }
 static bool Typing(){
    if((bool)Get(main,"drawingPlayerChat")||InputFlag(main,"editSign")||InputFlag(main,"editChest")
       ||InputFlag(main,"imeCompositionActive")||InputFlag(main,"inFancyUI")||InputFlag(main,"ingameOptionsWindow")
       ||InputFlag(main.Assembly.GetType("Terraria.GameInput.PlayerInput"),"WritingText"))return true;
    var input=main.GetField("CurrentInputTextTakerOverride",Flags);
    return input!=null&&input.IsStatic&&input.GetValue(null)!=null;
 }
 static void Capture(K.KeyboardState now){
    if(Press(now,K.Keys.Escape)){EndBinding();msg="已取消改键";return;}
    var keys=now.GetPressedKeys();
    if(keys.Length>0){
       if(Modified(now)||keys.Length>1){
          if(bindNote!="请单独按一个键"){bindNote="请单独按一个键";dirty=true;}
       }else if(Press(now,keys[0]))Bind(keys[0]);
    }
    if(binding)Pointer();
 }
 static void BindingPanel(Graphics g){
    sprites.Clear();
    using(var shade=new SolidBrush(Color.FromArgb(197,9,9,26)))g.FillRectangle(shade,5,5,W-10,H-10);
    Cut(g,144,143,464,286,0x0d0d21,7);
    Frame(g,146,140,460,282,brass,bg);
    Frame(g,149,143,454,276,gold,well);
    Spark(g,176,168,gold,3);Spark(g,574,168,gold,3);
    T(g,"设置面板快捷键",158,178,436,23,white,1,true);
    T(g,"当前按键   "+KeyLabel(),160,216,432,15,soft,1);
    Frame(g,184,239,384,53,bindNote==""?0x8e805e:0xc76975,night);
    T(g,bindNote==""?"请按下新的快捷键":bindNote,187,265,378,18,bindNote==""?gold:0xffb09a,1,true);
    T(g,"可选 F1–F12、字母（R、Z 除外）、/ 等单键",155,313,442,14,soft,1);
    T(g,"按键后自动保存。请避开游戏常用键。",155,338,442,14,dim,1);
    Button(g,23,184,364,184,35,"恢复默认   /");
    Button(g,24,384,364,184,35,"取消   Esc");
 }
 static K.KeyboardState last;
 static bool Press(K.KeyboardState now,K.Keys k){return now.IsKeyDown(k)&&last.IsKeyUp(k);}
 static bool down;
 static int ox,oy;static float scale;
 static void Key(K.KeyboardState now){
    if(open&&(Player()!=owner||N(main,"worldID")!=world||N(main,"netMode")!=mode)){Reset();return;}
    if(open&&binding){Capture(now);return;}
    if(!Modified(now)&&(Press(now,toggleKey)||(toggleKey==DefaultKey&&Press(now,K.Keys.Divide)))){
      if(open){Close();return;}
      var p=Player();if(p==null||Typing()||(bool)Get(main,"blockInput"))return;
      int m=N(main,"netMode");
      if(owner!=p||world!=N(main,"worldID")||mode!=m)Reset();
      owner=p;world=N(main,"worldID");mode=m;priorBlock=(bool)Get(main,"blockInput");
      if(mode==1)buffs[5]=false;
      int idx=list.Count==0?-1:list[sel].index;
      Refresh(p,idx);open=true;hot=0;Set(main,"blockInput",true);down=true;return;
    }
    if(!open)return;
    if(Press(now,K.Keys.Escape)){Close();return;}
    if(Press(now,K.Keys.Up))Pick(sel-1);
    if(Press(now,K.Keys.Down))Pick(sel+1);
    if(Press(now,K.Keys.Left)&&sel>=8)Pick(Math.Max(0,sel-8));
    if(Press(now,K.Keys.Right)&&sel/8+1<(list.Count+7)/8)Pick(Math.Min(list.Count-1,sel+8));
    if(Press(now,K.Keys.R))Refresh(owner,list.Count==0?-1:list[sel].index);
    if(Press(now,K.Keys.Z))Apply(true);
    if(Press(now,K.Keys.End))Max();
    if(Press(now,K.Keys.Back)){input=replace||input.Length==0?"":input.Substring(0,input.Length-1);replace=false;dirty=true;msg="";}
    for(int j=0;j<=9;j++)if(Press(now,K.Keys.D0+j)||Press(now,K.Keys.NumPad0+j)){
      if(replace)input="";replace=false;if(input.Length<9)input+=j;dirty=true;msg="";
    }
    if(Press(now,K.Keys.Enter))Apply(false);
    Pointer();
 }
 static void Pointer(){
    var mouse=K.Mouse.GetState();bool held=mouse.LeftButton==K.ButtonState.Pressed;
    int hit=Hit((int)((mouse.X-ox)/scale),(int)((mouse.Y-oy)/scale));
    if(hot!=hit){hot=hit;dirty=true;}
    if(held&&!down&&hit!=0)Click(hit);
    down=held;
 }
 static int hot;
 static int Hit(int x,int y){
    if(x<0||y<0||x>=W||y>=H)return 0;
    if(binding){
      if(y>=364&&y<399){if(x>=184&&x<368)return 23;if(x>=384&&x<568)return 24;}
      return 0;
    }
    if(y>=23&&y<57){if(x>=695&&x<730)return 1;if(x>=565&&x<686)return 22;}
    if(y>=101&&y<128){if(x>=245&&x<277)return 2;if(x>=346&&x<378)return 3;}
    if(y>=136&&y<416&&x>=25&&x<383&&(y-136)%35<33){
      int j=(y-136)/35;return sel/8*8+j<list.Count?10+j:0;
    }
    if(x>=422&&x<718){
      if(y>=224&&y<275)return x<471?4:x>=669?5:x>=479&&x<661?6:0;
      if(y>=285&&y<318&&(x-422)%102<92)return 7+(x-422)/102;
      if(y>=330&&y<374)return 20;
      if(y>=384&&y<415)return 21;
    }
    if(y>=440&&y<501&&x>=16&&x<736&&(x-16)%121<115)return 30+(x-16)/121;
    return 0;
 }
 static void Click(int h){
    if(binding){
      if(h==23)Bind(DefaultKey);
      else if(h==24){EndBinding();msg="已取消改键";}
      return;
    }
    if(h==22){binding=true;hot=0;bindNote="";dirty=true;return;}
    if(h==1){Close();return;}
    if(h==21&&undo!=null){Apply(true);return;}
    if(h>=30&&h<36){Toggle(h-30);return;}
    if(list.Count==0)return;
    if(h==2&&sel>=8)Pick(sel-8);
    else if(h==3&&sel/8+1<(list.Count+7)/8)Pick(Math.Min(sel+8,list.Count-1));
    else if(h>=10&&h<18&&sel/8*8+h-10<list.Count)Pick(sel/8*8+h-10);
    else if(h==20)Apply(false);
    else if(h==9)Max();
    else if(h==6){replace=true;msg="直接输入目标数量，按回车应用";dirty=true;}
    else if(h==4||h==5||h==7||h==8){
      int n;if(!int.TryParse(input,out n))n=0;
      int delta=h==4?-1:h==5?1:h==7?10:100;
      input=Math.Min(list[sel].max,Math.Max(1,n+delta)).ToString();replace=true;dirty=true;msg="";
    }
 }
 class Sprite {public G.Texture2D tex;public int x,y,w,h;}
 static readonly List<Sprite> sprites=new List<Sprite>();
 static bool LiveIcon(Slot s,int cx,int cy,int edge){
    if(game==null)return false;
    try{
      var type=main.Assembly.GetType("Terraria.GameContent.TextureAssets");
      if(type==null)return false;
      var table=Get(type,"Item") as Array;var anim=Get(main,"itemAnimations") as Array;
      if(table==null||s.id<1||s.id>=table.Length||anim!=null&&s.id<anim.Length&&anim.GetValue(s.id)!=null)return false;
      var asset=table.GetValue(s.id);
      if(asset==null||!(bool)Get(asset,"IsLoaded"))return false;
      var texture=Get(asset,"Value") as G.Texture2D;
      if(texture==null||texture.IsDisposed||texture.Width<2||texture.Height<2||texture.GraphicsDevice!=game.GraphicsDevice)return false;
      float z=Math.Min((float)edge/texture.Width,(float)edge/texture.Height);
      int w=Math.Max(1,(int)(texture.Width*z)),h=Math.Max(1,(int)(texture.Height*z));
      sprites.Add(new Sprite{tex=texture,x=cx-w/2,y=cy-h/2,w=w,h=h});return true;
    }catch{return false;}
 }
 static void Max(){if(list.Count>0){input=list[sel].max.ToString();replace=true;msg="";dirty=true;}}
 // Hand-drawn pixel glyphs. Each character is a palette index.
 static readonly string[] glyphs={
  "..aaaaaaa../.afffffffa./afedddddefa/afedcdcdefa/aedccbccdea/aedccbccdea/.adccbccda./.aedcccdea./..aedcdea../...aedea.../....afa..../.....a.....",
  ".aaa...aaa../aeeeaaaeeea./aefeedeeedea/afeeddddccda/aeddddddccda/acdddddcbbca/.acdddcccca./..acdcccca../...acccca.../....acca..../.....aa.....",
  ".....a...../....afa..../....aea..../...aeeea.../aaaeeeeeaaa/afeeefeddda/.aeeefedda./..aeefeda../..aefceda../.aedcacdda./.acca.acba./.aaa...aaa.",
  "....aaaa..../..aaffeeaa../.afeeeeedea./.afeeddcdda./afeeddcccdda/afeedccccdda/aeddccccccda/aeddccccddda/.adccccdeea./.addddeeeda./..aaddddaa../....aaaa....",
  ".........aaa/......aaaefa/...aaaffeffa/..afffeeeea./.affeeddaaa./afeeddaeffa./aeeddaeeea../aedddeaaaa../.addaeeea.../.acddeaa..../.acaaa....../aa..........",
  "....aaa..../..aaefeaa../.aefffffea./aefeeeeefea/afeeeaeeefa/afeeeaeeefa/adeeeaaaeda/adeeeeeeeda/.addeeedda./..aadddaa../....aaa....",
  "....aaaaaaa./...aeeffddda/..aeecccbdda/.aeeccccbbda/aeeaaaaacba./aeafeeedaab./aafeccceea../aefecddcea../aeeccdbcca../.adecccca.../..adddda..../...aaaa.....",
  ".........aaa/........aefa/.......aeeea/......afeda./.....afeda../.a..afeda.../aeaa feda..../.adeeda...../..acda....../.acaaea...../aca..aea..../aa....a.....".Replace(" ",""),
  "...aaaaa..../...aeeea..../...addda..../....afa...../...afeea..../..afeeeda.../.afecccdda../.afedcccca../.aedcccdda../.addccddda../..addddda.../...aaaaa....",
  "....aaaa..../..aaeeeeaa../.aeeffffeea./aeeeddddeeea/afedccccdefa/aedccccccdea/.adccccccda./..adccccda../...adccda.../....adda..../.....aa.....",
  "....aaa...../...adeea..../..adefeea.../.adeffffea../adeffffffea./.adddeedda../....add...../....acd...../....acc...../....acc...../....aba...../....aaa.....",
  "aa........../afa........./aefa......../aeefa......./aeeefa....../aeeeefa...../aeeeeeaa..../aeeeeeeea.../aeeda aaaa.../adaada....../aa..ada...../.....aa.....".Replace(" ",""),
  "...aaaaaaaaaaaaaa.../..aeeffffffffffeea../.aecceccccccccecc ea./.aeccebbbbbbbbecc ea./.aedceddddddddedcea./.aecceccccccccecc ea./.aaaaaaaaaaaaaaaaaa./.aeeefffee eefffeeea./.acccaccaff accaccca./.acccacdaeea dcaccca./.acccacccaa cccaccca./.aedcebbbbbbbbe dcea./.aeeeeecccccc eeeeea./..aaaaaaaaaaaaaaaa..".Replace(" ","")
 };
 static readonly int[][] inks={
  new[]{0x101329,0x35449e,0x4963cf,0x729cff,0xa6dfff,0xf2ffff},
  new[]{0x231329,0x952349,0xd4355e,0xff5970,0xff93a1,0xfff4e3},
  new[]{0x15102b,0x603294,0x894fce,0xb077fd,0xe7adff,0xfff9fe},
  new[]{0x111632,0x225b99,0x247cb1,0x42b8e5,0x8ef4ff,0xf6ffff},
  new[]{0x17142d,0x467c8b,0x7cb6bb,0x98dbcd,0xd0ffef,0xffffee},
  new[]{0x22172b,0x84482d,0xbc6a36,0xffae49,0xffdf8d,0xfffbe5},
  new[]{0x24172a,0x603429,0x935035,0xb56f42,0xecaa63,0xffdd95},
  new[]{0x20142d,0x834626,0xb07034,0xd98249,0xffbb71,0xfff3cc},
  new[]{0x161232,0x224892,0x5263de,0x849fff,0xadcdff,0xffffff},
  new[]{0x191335,0x174577,0x1ca797,0x5ce4bf,0xc5fff6,0xfff9fb},
  new[]{0x171432,0x673227,0x8c4933,0xb9764e,0xf3a866,0xffe49d},
  new[]{0x100d27,0x274d6b,0x347f95,0x41bfa9,0x95ffe7,0xffffff},
  new[]{0x150f29,0x732f31,0xa64434,0xda6840,0xffb943,0xfff39e}
 };
 static void Icon(Graphics g,int id,int cx,int cy,int unit){
   string[] a=glyphs[id].Split('/');
   int x=cx-a[0].Length*unit/2,y=cy-a.Length*unit/2;
   for(int j=0;j<a.Length;j++)
     for(int i=0;i<a[j].Length;i++)if(a[j][i]!='.')Box(g,x+i*unit,y+j*unit,unit,unit,inks[id][a[j][i]-'a']);
 }
 static int Glyph(Slot s){
   if(s.id==9||s.name.Contains("木材"))return 6;
   if(s.name.Contains("剑")||s.name.Contains("刀"))return 7;
   if(s.name.Contains("药")||s.name.Contains("瓶"))return 8;
   if(s.name.Contains("心"))return 1;
   if(s.name.Contains("星"))return 2;
   if(s.name.Contains("火把"))return 10;
   return 9;
 }
 const int white=0xfff5df,soft=0xbfc4e3,dim=0x959fc7,gold=0xffd985,mint=0x82f6ca,
     bg=0x15162a,well=0x1d2039,line=0x434569,night=0x101225,brass=0xb37d4a;
 static Color C(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}
 static void Box(Graphics g,int x,int y,int w,int h,int col){
   if(w<1||h<1)return;
   using(var b=new SolidBrush(C(col)))g.FillRectangle(b,x,y,w,h);
 }
 static void Grad(Graphics g,int x,int y,int w,int h,int top,int bottom){
   var rect=new Rectangle(x,y,w,h);
   using(var b=new System.Drawing.Drawing2D.LinearGradientBrush(rect,C(top),C(bottom),90f))g.FillRectangle(b,rect);
 }
 static void Cut(Graphics g,int x,int y,int w,int h,int c,int r=3){
   Box(g,x+r,y,w-r*2,h,c);Box(g,x,y+r,r,h-2*r,c);Box(g,x+w-r,y+r,r,h-2*r,c);
   if(r>1){Box(g,x+1,y+1,r-1,h-2,c);Box(g,x+w-r,y+1,r-1,h-2,c);}
 }
 static void Frame(Graphics g,int x,int y,int w,int h,int border,int fill){
   Cut(g,x,y,w,h,border,4);Cut(g,x+1,y+1,w-2,h-2,fill);
 }
 static void T(Graphics g,string s,int x,int cy,int w,int size,int color,int align=0,bool bold=false,bool mono=false){
   using(var font=new Font(mono?"Consolas":"Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
   using(var b=new SolidBrush(C(color)))
   using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=(StringAlignment)align,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
     g.DrawString(s,font,b,new RectangleF(x,cy-size-2,w,size*2+4),fmt);
 }
 static void Spark(Graphics g,int x,int y,int color,int r){
   Box(g,x-r,y,2*r+2,2,color);Box(g,x,y-r,2,2*r+2,color);Box(g,x,y,2,2,0xfff6db);
 }
 static void Tree(Graphics g,int x,int y,int size,int color){
   Box(g,x-1,y-size*2,3,size*2,color);
   for(int a=0;a<3;a++)for(int b=0;b<=size+a;b++){
     int w=b*2/3; Box(g,x-w,y-(4-a)*size+2*b,2*w+2,2,color);
   }
 }
 static void Sky(Graphics g){
   var state=g.Save();g.SetClip(new Rectangle(5,5,W-10,74));
   Grad(g,5,5,W-10,74,0x252351,0x995a8b);
   var rng=new Random(29);
   for(int j=0;j<110;j++)Box(g,8+rng.Next(W-16),8+rng.Next(55),2,2,j%3==0?0xffdfab:0xa8a4e0);
   for(int j=0;j<4;j++)Spark(g,278+j*108,new int[]{22,42,18,29}[j],0xffde94,j%2==0?3:2);
   for(int i=0;i<7;i++)Box(g,408+i*4,27-i*2,4,2,0xb7a6da);Spark(g,407,27,gold,3);
   for(int y=-9;y<=9;y++)for(int x=-9;x<=9;x++){
     int dd=x*x+y*y;if(dd<=84&&(x-4)*(x-4)+(y+3)*(y+3)>61)
     Box(g,541+x*2,32+y*2,2,2,dd>65?0xffce83:0xfff3bc);
   }
   for(int layer=0;layer<3;layer++){
     int col=new[]{0x574474,0x36325b,0x20213e}[layer];
     for(int j=4;j<W-4;j+=3){
        int h=(int)(9+8*Math.Sin(j*.032+layer*3)+4*Math.Sin(j*.087+layer)+4*Math.Sin(j*.015));
        int top=58+layer*8-h/2*2;Box(g,j,top,3,80-top,col);
     }
     for(int j=0;j<30;j++){int xx=rng.Next(W);Tree(g,xx,76+layer*4,rng.Next(3,9),col);}
   }
   for(int j=0;j<70;j++){

     using(var b=new SolidBrush(Color.FromArgb((int)(245*Math.Min(1,(70-j)/24.0)),26,25,55)))g.FillRectangle(b,4+j*5,5,5,74);
   }
   for(int j=0;j<5;j++)Tree(g,634+j*24,84,new int[]{7,10,8,12,14}[j],bg);
   Icon(g,12,53,41,3);Spark(g,78,17,gold,3);
   T(g,"随身工坊",95,42,162,28,night,0,true);T(g,"随身工坊",94,40,162,28,white,0,true);
   bool mp=Online();
   Frame(g,230,28,80,26,mp?0x6b9b8a:0x706494,mp?0x24433f:0x332f56);T(g,ModeTitle(),230,40,80,13,mp?0xd9fff2:0xeadfff,1,true);
   Frame(g,565,23,121,34,hot==22?gold:0x817696,hot==22?0x40375e:0x24233e);
   T(g,"改键",570,40,51,15,white,1,true);
   Frame(g,621,28,58,24,0x695b66,0x16172d);
   T(g,KeyLabel(),621,40,58,16,gold,1,true,true);
   Frame(g,695,23,35,34,hot==1?gold:0x817696,hot==1?0x673944:0x24233e);
   for(int i=-5;i<=5;i++){Box(g,713+i,39+i,2,2,white);Box(g,713-i,39+i,2,2,white);}
   g.Restore(state);Box(g,5,78,W-10,2,0x806049);
 }
 static void Button(Graphics g,int key,int x,int y,int w,int h,string text,bool enabled=true,int size=15){
   bool hover=enabled&&hot==key;
   Cut(g,x,y+2,w,h,night);
   Frame(g,x,y,w,h,hover?gold:enabled?0x55597c:0x393e5a,hover?0x474c72:enabled?0x313654:0x272c45);
   Box(g,x+3,y+1,w-6,1,hover?0x9a8b8c:enabled?0x535b80:0x383d58);
   T(g,text,x,y+h/2,w,size,enabled?(hover?gold:white):dim,1,true);
 }
 static void Hint(Graphics g,int x,int w,string key,string label){
   Frame(g,x,522,w,24,line,0x2a2c49);T(g,key,x,534,w,14,white,1,true);
   T(g,label,x+w+6,534,65,14,soft);
 }
 static void Painting(Graphics g){
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   g.Clear(Color.FromArgb(0,0,0,0));
   Cut(g,0,0,W,H,0x0e0e20,8);Cut(g,2,2,W-4,H-4,brass,6);Cut(g,3,3,W-6,H-6,0xffdc8e,5);
   Cut(g,4,4,W-8,H-8,bg,4);Sky(g);
   for(int j=0;j<4;j++){
     int x=(j%2==0?5:W-11),y=(j<2?5:H-11);
     Box(g,x,y,6,6,0x7f5336);Box(g,x+1,y+1,4,4,0xfac67a);Box(g,x+1,y+1,2,2,0xffefb0);
   }
   Frame(g,16,92,376,336,line,well);
   T(g,"背包",30,115,57,18,white,0,true);
   T(g,list.Count+" / 50 格",86,115,103,14,dim);
   Button(g,2,245,101,32,27,"‹",sel>=8,21);
   T(g,(sel/8+1)+" / "+Math.Max(1,(list.Count+7)/8),277,115,69,16,soft,1,true,true);
   Button(g,3,346,101,32,27,"›",sel/8+1<(list.Count+7)/8,21);
   for(int j=0;j<8;j++){
     int k=sel/8*8+j,y=136+j*35;
     if(k>=list.Count){Cut(g,25,y,358,33,0x191d34);Box(g,201,y+16,7,2,0x303450);continue;}
     bool active=k==sel;
     if(active){Frame(g,25,y,358,33,0xffce78,0x514039);Box(g,26,y+4,3,25,gold);}
     else Cut(g,25,y,358,33,hot==10+j?0x373c5d:j%2==0?0x272b48:0x222640);
     var s=list[k];T(g,(s.index+1).ToString("00"),30,y+17,37,15,active?gold:dim,1,true,true);
     if(!LiveIcon(s,83,y+16,27))Icon(g,Glyph(s),83,y+16,2);
     T(g,s.name,105,y+16,186,16,active?gold:white,0,active);
     T(g,s.n.ToString("N0"),288,y+17,82,17,active?gold:soft,2,true,true);
   }
   if(list.Count==0){Cut(g,92,251,216,58,well);T(g,"背包里还没有物品",92,279,216,17,dim,1);}
   Frame(g,404,92,332,336,line,well);
   bool any=list.Count>0;Slot cur=any?list[sel]:null;
   Frame(g,422,108,64,64,0x96774f,0x15182e);
   if(any&&!LiveIcon(cur,454,140,50))Icon(g,Glyph(cur),454,140,4);
   T(g,any?cur.name:"背包为空",500,124,218,20,white,0,true);
   T(g,any?"第 "+(cur.index+1)+" 格    ·    当前 "+cur.n.ToString("N0"):"获得物品后按 R 刷新",500,154,221,14,soft);
   Box(g,422,185,296,1,line);
   T(g,"目标数量",422,206,106,15,soft,0,true);
   T(g,any?"上限 "+cur.max.ToString("N0"):"",529,206,190,14,dim,2);
   int val;bool parsed=int.TryParse(input,out val),valid=any&&parsed&&val>=1&&val<=cur.max;
   Button(g,4,422,224,49,50,"−",any&&val>1,22);
   Frame(g,479,224,182,51,hot==6?white:valid?0x988365:any?0xe78079:line,0x121429);
   T(g,input==""?"输入数字":input,481,249,178,input==""?16:input.Length>8?24:29,input==""?dim:valid?gold:0xff958b,1,true,input!="");
   Button(g,5,669,224,49,50,"+",any&&val<cur.max,22);
   Button(g,7,422,285,92,33,"+10",any&&val<cur.max);
   Button(g,8,524,285,92,33,"+100",any&&val<cur.max);
   Button(g,9,626,285,92,33,"最大",any);
   bool can=valid&&val!=cur.n;
   Cut(g,422,333,296,44,can?0x235655:0x12142b);
   Frame(g,422,330,296,44,can?0xabffdb:0x526680,can?(hot==20?0x9effd6:0x69e4b2):0x32485c);
   T(g,"应用数量",423,352,295,18,can?0x143836:0xbcd5d5,1,true);
   T(g,"↵",665,351,41,21,can?0x246255:0xa1bfc4,1,true);
   Button(g,21,422,384,296,31,"撤销上次修改    Z",undo!=null,14);
   for(int j=0;j<6;j++){
     int x=16+j*121;bool locked=Online()&&j==5,enabled=buffs[j],hover=hot==30+j;
     Frame(g,x,440,115,61,hover?gold:locked?line:enabled?0x54cba5:line,locked?0x1c1f35:enabled?0x1d4547:hover?0x353756:0x242741);
     Icon(g,j,x+26,470,3);T(g,labels[j],x+52,459,59,16,locked?dim:enabled?mint:white,0,true);
     if(locked){
       T(g,"不可用",x+45,483,60,12,0xffb09a,1,true);
     }else{
       Cut(g,x+54,478,24,12,enabled?0x49ba96:0x10142a,3);
       Cut(g,x+(enabled?67:56),480,9,8,enabled?0xcbffe9:dim,2);
       T(g,enabled?"开":"关",x+83,483,25,12,enabled?mint:dim);
     }
   }
   Box(g,18,512,716,1,0x31344e);
   if(msg==""){
     if(Online())T(g,"仅本地角色生效 · 锁时不可用 · 联机效果以服务器为准",22,534,595,14,soft,0,true);
     else{
       Hint(g,22,43,"↑ ↓","选格");Hint(g,122,45,"← →","翻页");Hint(g,227,26,"R","刷新");
       Hint(g,311,46,"End","最大");Hint(g,419,44,"0–9","输入");Hint(g,524,60,"Enter","应用");Hint(g,632,52,KeyLabel(),"关闭");
     }
   }else{
     string shown=msg;bool online=Online();
     if(online&&shown.IndexOf("服务器")<0)shown+="   ·   联机效果以服务器为准";
     T(g,shown,22,534,595,online?14:15,shown.StartsWith("已")?mint:gold,0,true);Hint(g,632,52,KeyLabel(),"关闭");
   }
 }
 static Bitmap Paint(){return Render(1f);}
 static Bitmap Render(float ratio){
   sprites.Clear();var bmp=new Bitmap((int)(W*ratio),(int)(H*ratio),PixelFormat.Format32bppArgb);
   using(var g=Graphics.FromImage(bmp)){g.ScaleTransform(ratio,ratio);Painting(g);if(binding)BindingPanel(g);}return bmp;
 }
 static G.Texture2D tex,cursor;static G.SpriteBatch batch;
 static void Draw(X.GameTime time){
    if(failed)return;
    try{
      var now=K.Keyboard.GetState();
      if(!game.IsActive){last=now;down=true;return;}
      var dev=game.GraphicsDevice;var v=dev.Viewport;
      scale=Math.Min(2f,Math.Min(v.Width/(W+16f),v.Height/(H+16f)));if(scale<1.5f)scale=Math.Min(1f,scale);else if(scale<2f)scale=1.5f;
      ox=(int)((v.Width-W*scale)/2);oy=(int)((v.Height-H*scale)/2);
      Key(now);last=now;if(!open)return;
      float ratio=Math.Max(1f,scale);int tw=(int)(W*ratio),th=(int)(H*ratio);
      if(tex==null||tex.IsDisposed||tex.GraphicsDevice!=dev||tex.Width!=tw||tex.Height!=th){
        if(tex!=null&&!tex.IsDisposed)tex.Dispose();
        if(batch!=null&&!batch.IsDisposed)batch.Dispose();
        batch=new G.SpriteBatch(dev);tex=new G.Texture2D(dev,tw,th);dirty=true;
      }
      if(dirty)using(var bmp=Render(ratio)){
        var data=bmp.LockBits(new Rectangle(0,0,tw,th),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        var pixels=new int[tw*th];System.Runtime.InteropServices.Marshal.Copy(data.Scan0,pixels,0,pixels.Length);bmp.UnlockBits(data);
        for(int j=0;j<pixels.Length;j++){int c=pixels[j];pixels[j]=(c&unchecked((int)0xff00ff00))|((c>>16)&255)|((c&255)<<16);}
        tex.SetData<int>(pixels);dirty=false;
      }
      batch.Begin(G.SpriteSortMode.Deferred,G.BlendState.AlphaBlend,G.SamplerState.PointClamp,null,null);
      batch.Draw(tex,new X.Rectangle(ox,oy,(int)(W*scale),(int)(H*scale)),X.Color.White);
      foreach(var s in sprites)if(!s.tex.IsDisposed)batch.Draw(s.tex,new X.Rectangle(ox+(int)(s.x*scale),oy+(int)(s.y*scale),(int)(s.w*scale),(int)(s.h*scale)),X.Color.White);
      var mouse=K.Mouse.GetState();
      if(mouse.X>=ox&&mouse.Y>=oy&&mouse.X<ox+W*scale&&mouse.Y<oy+H*scale){
        if(cursor==null||cursor.IsDisposed||cursor.GraphicsDevice!=dev){
          cursor=new G.Texture2D(dev,12,12);var bits=new X.Color[144];var rows=glyphs[11].Split('/');
          for(int r=0;r<12;r++)for(int q=0;q<rows[r].Length&&q<12;q++)if(rows[r][q]!='.'){
            var c=C(inks[11][rows[r][q]-'a']);bits[r*12+q]=new X.Color(c.R,c.G,c.B,(byte)255);
          }
          cursor.SetData(bits);
        }
        batch.Draw(cursor,new X.Rectangle(mouse.X,mouse.Y,24,24),X.Color.White);
      }
      batch.End();    }catch(Exception e){Fail(e);}
 }
 static bool failed;
 static void Fail(Exception e){
    if(failed)return;failed=true;try{Reset();}catch{}
    MessageBox.Show(e.GetBaseException().Message,"随身工坊已停用");
 }
 // This is the only point at which the panel binds to the running game.
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 internal static bool Attach(){
    if(Terraria.Main.instance==null)return false;
    if(game!=null)return true;
    main=typeof(Terraria.Main);
    game=Terraria.Main.instance;
    LoadKey();
    Terraria.Main.OnPostDraw+=Draw;
    Terraria.Main.OnTickForThirdPartySoftwareOnly+=Tick;
    return true;
 }
}
namespace PocketWorkshop {
 // Wait for XNA's window loop so embedded game dependencies and the player API are ready.
 public sealed class TerrariaDesktop : AppDomainManager {
   static int waits;
   [System.Security.SecurityCritical]
   public override void InitializeNewDomain(AppDomainSetup setup){
      base.InitializeNewDomain(setup);
      if(!AppDomain.CurrentDomain.IsDefaultAppDomain())return;
      // The runtime still calls this domain DefaultDomain before the entry point starts.
      Application.Idle+=Ready;
   }
   static void Ready(object sender,EventArgs args){
      try{
         var entry=Assembly.GetEntryAssembly();
         if(!string.Equals(AppDomain.CurrentDomain.FriendlyName,"Terraria.exe",StringComparison.OrdinalIgnoreCase)){Application.Idle-=Ready;return;}
         if(entry!=null&&entry.GetName().Name=="Terraria"&&entry.GetName().Version==new Version(1,4,6,2)){
            if(!Pack.Attach()&&++waits<300)return;
         }
      }catch(Exception ex){
         System.Diagnostics.Trace.WriteLine("TerrariaPanel: "+ex.GetBaseException().Message);
      }
      Application.Idle-=Ready;
   }
 }
}