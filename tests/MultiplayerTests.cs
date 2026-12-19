using System;
using System.IO;
using System.Reflection;
using System.Drawing;
using System.Drawing.Imaging;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameInput;

// Offline tests for the multiplayer behaviour of TerrariaPanel.dll.
// They compile against a local mock of Terraria.Main/Terraria.Player and never start Terraria.
class MultiplayerTests {
 static BindingFlags F=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
 static Type t;
 static int checks;
 static string shotPrefix;

 static object CallM(string k,params object[] a){
   var m=t.GetMethod(k,F);
   if(m==null)throw new Exception("missing method "+k);
   return m.Invoke(null,a);
 }
 static object Field(string k){
   var f=t.GetField(k,F);
   if(f==null)throw new Exception("missing field "+k);
   return f.GetValue(null);
 }
 static void SetF(string k,object v){t.GetField(k,F).SetValue(null,v);}
 static object ReadProp(string k){return t.GetProperty(k,F).GetValue(null,null);}
 static bool Open{get{return (bool)Field("open");}}
 static bool Binding{get{return (bool)Field("binding");}}
 static object Owner(){return Field("owner");}
 static string Input{get{return (string)Field("input");}}
 static string Msg(){return (string)Field("msg");}
 static object Undo(){return Field("undo");}
 static bool[] Buffs(){return (bool[])Field("buffs");}
 static int ListCount(){return ((System.Collections.ICollection)Field("list")).Count;}
 static Keys ToggleKey{get{return (Keys)Field("toggleKey");}}
 static void Verify(bool ok,string note){if(!ok)throw new Exception("FAIL: "+note);checks++;Console.WriteLine("pass: "+note);}
 static string ModeTitle(){return (string)CallM("ModeTitle");}
 static void Step(params Keys[] keys){var state=new KeyboardState(keys);CallM("Key",state);SetF("last",state);}
 static void Tap(Keys k){Step(k);Step();}
 static void TapAt(int x,int y,int expected){
   int h=(int)CallM("Hit",x,y);
   Verify(h==expected,"hit "+x+","+y+" = "+h+" (expected "+expected+")");
   if(h!=0)CallM("Click",h);
 }
 static void SelectRow(int row,int expected){
   TapAt(170,136+row*35+16,expected);
 }
 static void InputKeys(string digits){
   for(int i=0;i<digits.Length;i++)Tap((Keys)((int)Keys.D0+(digits[i]-'0')));
 }
 static void Shot(string name){
   if(shotPrefix==null)return;
   using(var bmp=(Bitmap)CallM("Paint"))
   using(var stream=File.Open(shotPrefix+name+".png",FileMode.Create)){
     bmp.Save(stream,ImageFormat.Png);
   }
 }
 static Player MakePlayer(string name,int who){
   var p=new Player();p.name=name;p.whoAmI=who;
   for(int i=0;i<p.inventory.Length;i++)p.inventory[i]=new Item();
   return p;
 }
 static void Fill(Player[] players){
   for(int i=0;i<players.Length;i++){
     var p=players[i];
     if(i==2){
       p.inventory[0]=Item.Sample("木材",9,23,9999);
       p.inventory[1]=Item.Sample("铜短剑",3507,1,1);
       p.inventory[15]=Item.Sample("木材",9,4,9999);
       p.inventory[49]=Item.Sample("回忆药水",2350,2,30);
       p.inventory[50]=Item.Sample("金币",73,17,100);
     }else{
       p.inventory[0]=Item.Sample("木材",9,222+i,9999);
       p.inventory[15]=Item.Sample("木材",9,111+i,9999);
       p.inventory[49]=Item.Sample("其他物品",12,7,9999);
     }
   }
 }
 static void BaseSetup(){
   Main.gameMenu=false;Main.dedServ=false;Main.netMode=0;
   Main.myPlayer=2;Main.worldID=420;Main.time=600;Main.dayTime=true;
   Main.blockInput=false;Main.drawingPlayerChat=false;Main.editSign=false;Main.editChest=false;
   Main.imeCompositionActive=false;Main.inFancyUI=false;Main.ingameOptionsWindow=false;
   Main.CurrentInputTextTakerOverride=null;
   PlayerInput.WritingText=false;
   Main.syncCalls=0;Main.lastSyncPlayer=-1;
   CallM("Reset");
   SetF("toggleKey",Keys.OemQuestion);
   SetF("last",new KeyboardState());
   SetF("hot",0);
   SetF("failed",false);
   Main.blockInput=false;
   Main.player=new Player[4];
   for(int i=0;i<4;i++)Main.player[i]=MakePlayer("玩家"+i,i);
   Fill(Main.player);
   Main.myPlayer=2;
 }
 static void VerifyPlayerUntouched(Player p,int expected15,int expected0,int expected49,string label){
   Verify(p.inventory[15].stack==expected15&&p.inventory[0].stack==expected0&&p.inventory[49].stack==expected49,label);
 }

 static void SinglePlayerBaseline(){
   BaseSetup();
   var local=Main.player[2];
   Verify(ModeTitle()=="单人模式","single-player title");
   Tap(Keys.OemQuestion);
   Verify(Open&&Owner()==local,"single-player opens with /");
   Shot("single-panel");
   SelectRow(2,12);
   Verify(Input=="4","single selected slot 15");
   InputKeys("8");Tap(Keys.Enter);
   Verify(local.inventory[15].stack==8&&Main.syncCalls==0,"single edit without network sync");
   Verify(Msg().StartsWith("已修改")&&Msg().IndexOf("服务器")<0,"single edit feedback");
   Tap(Keys.Z);
   Verify(local.inventory[15].stack==4&&Main.syncCalls==0,"single undo without network sync");
   for(int j=0;j<6;j++){
     TapAt(57+121*j,465,30+j);
     Verify(Buffs()[j],"single toggle "+j+" on");
   }
   Main.time=1234;Main.dayTime=false;
   CallM("Tick");
   Verify(local.immune&&local.immuneTime==6&&local.statLife==100&&local.statMana==20&&local.breath==200&&local.wingTime==100&&local.rocketTime==42,"single local five options");
   Verify(Main.time==600&&Main.dayTime,"single lock-time still active");
 }

 static void TopBadgeAndOpen(){
   BaseSetup();
   var local=Main.player[2];
   Verify(ModeTitle()=="单人模式","top badge says single in netMode 0");
   Main.netMode=1;
   Verify(ModeTitle()=="多人模式","top badge says multiplayer in netMode 1");
   Tap(Keys.OemQuestion);
   Verify(Open&&Owner()==local&&(int)Field("mode")==1,"/ opens in netMode 1");
   Verify(Main.blockInput,"panel blocks game input while open");
   Shot("mp-panel");
   using(var bmp=(Bitmap)CallM("Paint")){
     Verify(bmp.Width==752&&bmp.Height==560,"multiplayer panel renders");
   }
 }

 static void NonZeroLocalAndSameName(){
   BaseSetup();
   Main.netMode=1;Main.myPlayer=2;
   var local=Main.player[2];var p0=Main.player[0];var p1=Main.player[1];var p3=Main.player[3];
   VerifyPlayerUntouched(p0,111,222,7,"other player 0 same-name slots before edit");
   VerifyPlayerUntouched(p1,112,223,7,"other player 1 same-name slots before edit");
   VerifyPlayerUntouched(p3,114,225,7,"other player 3 same-name slots before edit");
   Tap(Keys.OemQuestion);
   Verify(Open&&Owner()==local,"owner is local myPlayer=2, not player 0");
   SelectRow(2,12);
   Verify(Input=="4","selected local slot 16 (index 15)");
   InputKeys("170");
   Tap(Keys.Enter);
   Verify(local.inventory[15].stack==170,"local slot 15 edited");
   Verify(local.inventory[0].stack==23,"same-name local slot 1 unchanged");
   Verify(local.inventory[49].stack==2&&local.inventory[50].stack==17,"other local slots unchanged");
   VerifyPlayerUntouched(p0,111,222,7,"other player 0 untouched by edit");
   VerifyPlayerUntouched(p1,112,223,7,"other player 1 untouched by edit");
   VerifyPlayerUntouched(p3,114,225,7,"other player 3 untouched by edit");
   Verify(Main.syncCalls==1&&Main.lastSyncPlayer==2,"normal game sync called once for myPlayer=2");
   Verify(Msg().StartsWith("已修改")&&Msg().IndexOf("木材")>=0&&Msg().IndexOf("服务器")>=0,"multiplayer edit feedback mentions server");
   Verify(Undo()!=null,"undo snapshot recorded");
 }

 static void QuantityAndUndo(){
   BaseSetup();
   Main.netMode=1;
   var local=Main.player[2];
   Tap(Keys.OemQuestion);
   SelectRow(2,12);
   InputKeys("170");Tap(Keys.Enter);
   Verify(local.inventory[15].stack==170&&Main.syncCalls==1,"apply quantity in multiplayer");
   TapAt(560,397,21);
   Verify(local.inventory[15].stack==4,"undo restores old quantity");
   Verify(local.inventory[0].stack==23&&local.inventory[49].stack==2&&local.inventory[50].stack==17,"undo changes only selected slot");
   Verify(Main.syncCalls==2&&Main.lastSyncPlayer==2,"undo uses normal sync once");
   Verify(Msg().StartsWith("已撤销")&&Msg().IndexOf("服务器")>=0,"undo feedback mentions server");
   Verify(Undo()==null,"undo cleared after use");
   TapAt(568,300,8);
   Verify(Input=="104","+100 button updates target quantity");
   Tap(Keys.Enter);
   Verify(local.inventory[15].stack==104&&Main.syncCalls==3,"second edit syncs once");
 }

 static void InvalidInputAndStaleUndo(){
   BaseSetup();
   Main.netMode=1;
   var local=Main.player[2];
   Tap(Keys.OemQuestion);
   SelectRow(2,12);
   InputKeys("170");Tap(Keys.Enter);
   Verify(local.inventory[15].stack==170&&Main.syncCalls==1,"initial edit for stale tests");
   string[] bad={"0","10000","-1","abc"};
   foreach(string v in bad){
     SetF("input",v);Tap(Keys.Enter);
     Verify(local.inventory[15].stack==170&&Main.syncCalls==1&&Msg().StartsWith("请输入"),"reject invalid input "+v+" without sync");
   }
   SetF("input","170");Tap(Keys.Enter);
   Verify(local.inventory[15].stack==170&&Main.syncCalls==1&&Msg()=="数量未改变","unchanged quantity does not write or sync");
   local.inventory[15].stack=55;
   Tap(Keys.Z);
   Verify(local.inventory[15].stack==55&&Main.syncCalls==1&&Msg().IndexOf("已变化")>=0,"stale undo rejected and no sync");
   Tap(Keys.R);Tap(Keys.Z);
   Verify(local.inventory[15].stack==55&&Main.syncCalls==1&&Msg().IndexOf("已变化")>=0,"stale undo rejected after refresh");
 }

 static void LockedTimeAndLocalBuffs(){
   BaseSetup();
   Main.netMode=1;
   var local=Main.player[2];var p0=Main.player[0];var p1=Main.player[1];var p3=Main.player[3];
   Tap(Keys.OemQuestion);
   Main.time=600;Main.dayTime=true;
   TapAt(662,465,35);
   Verify(!Buffs()[5],"lock-time stays off in multiplayer");
   Verify(Msg().IndexOf("不可用")>=0&&Msg().IndexOf("服务器")>=0,"lock-time shows unavailable with reason");
   Verify(Main.time==600&&Main.dayTime,"lock-time click does not touch world time");
   for(int j=0;j<5;j++){
     TapAt(57+121*j,465,30+j);
     Verify(Buffs()[j],"multiplayer local option "+j+" on");
   }
   Main.time=1234;Main.dayTime=false;
   CallM("Tick");
   Verify(local.immune&&local.immuneTime==6&&local.statLife==100&&local.statMana==20&&local.breath==200&&local.wingTime==100&&local.rocketTime==42,"multiplayer local five options apply to local player");
   Verify(!Buffs()[5]&&Main.time==1234&&!Main.dayTime,"multiplayer does not force world time or day");
   Verify(!p0.immune&&p0.immuneTime==0&&p0.statLife==50&&p0.statMana==5&&p0.breath==20&&p0.wingTime==1f&&p0.rocketTime==1,"player 0 local stats untouched");
   Verify(!p1.immune&&p1.statLife==50&&p1.statMana==5&&p1.breath==20,"player 1 local stats untouched");
   Verify(!p3.immune&&p3.statLife==50&&p3.statMana==5&&p3.breath==20,"player 3 local stats untouched");
   Verify(Main.syncCalls==0,"local buffs do not send plugin packets");
   TapAt(662,465,35);
   Verify(!Buffs()[5]&&Main.time==1234&&!Main.dayTime&&Msg().IndexOf("服务器")>=0,"lock-time remains unavailable");
 }

 static void InventoryLockRespect(){
   BaseSetup();
   Main.netMode=1;
   var local=Main.player[2];
   Tap(Keys.OemQuestion);
   SelectRow(2,12);
   InputKeys("170");
   local.lockedInventory=true;
   Tap(Keys.Enter);
   Verify(local.inventory[15].stack==4&&Main.syncCalls==0&&Undo()==null&&Msg().IndexOf("稍后")>=0,"locked inventory refuses edit without sync");
   local.lockedInventory=false;
   Tap(Keys.Enter);
   Verify(local.inventory[15].stack==170&&Main.syncCalls==1&&Undo()!=null,"edit works again after lock clears");
   local.inventory[15].stack=55;
   Tap(Keys.Z);
   Verify(local.inventory[15].stack==55&&Main.syncCalls==1&&Msg().IndexOf("已变化")>=0,"server resync wins over stale undo");
 }

 static void RebindInMultiplayer(){
   BaseSetup();
   Main.netMode=1;
   var local=Main.player[2];
   string keyFile=(string)ReadProp("KeyFile");
   if(File.Exists(keyFile))File.Delete(keyFile);
   CallM("LoadKey");
   Verify(ToggleKey==Keys.OemQuestion,"default hotkey loaded");
   Tap(Keys.OemQuestion);
   Verify(Open,"panel open before rebinding");
   TapAt(605,39,22);
   Verify(Binding,"binding mode started in multiplayer");
   Tap(Keys.F7);
   Verify(!Binding&&ToggleKey==Keys.F7,"F7 accepted and saved in multiplayer");
   Verify(File.Exists(keyFile)&&File.ReadAllText(keyFile).Trim()=="Toggle=F7","hotkey file written");
   Tap(Keys.F7);
   Verify(!Open&&!Main.blockInput,"new hotkey closes panel");
   Tap(Keys.F7);
   Verify(Open,"new hotkey reopens panel in multiplayer");
   SelectRow(2,12);
   InputKeys("8");Tap(Keys.Enter);
   Verify(local.inventory[15].stack==8&&Main.syncCalls==1&&Main.lastSyncPlayer==2,"editing works after rebinding in multiplayer");
   if(File.Exists(keyFile))File.Delete(keyFile);
   CallM("LoadKey");
   Verify(ToggleKey==Keys.OemQuestion,"default hotkey restored for remaining tests");
 }

 static void ExitAndModeSwitch(){
   // netMode 1 -> 0 invalidates the open panel and all saved state.
   BaseSetup();
   Main.netMode=1;
   var local=Main.player[2];
   Tap(Keys.OemQuestion);
   SelectRow(2,12);InputKeys("8");Tap(Keys.Enter);
   Verify(local.inventory[15].stack==8&&Main.syncCalls==1,"multiplayer edit before leaving");
   for(int j=0;j<5;j++)TapAt(57+121*j,465,30+j);
   Main.netMode=0;
   CallM("Tick");
   Verify(Owner()==null&&!Open&&!Main.blockInput,"leaving multiplayer closes panel, restores input and clears owner");
   Verify(!Buffs()[0]&&!Buffs()[1]&&!Buffs()[2]&&!Buffs()[3]&&!Buffs()[4]&&!Buffs()[5],"leaving multiplayer clears all toggles");
   Verify(Undo()==null&&ListCount()==0&&(int)Field("mode")==0,"leaving multiplayer clears undo, snapshot and mode");
   SetF("input","99");CallM("Apply",false);
   Verify(local.inventory[15].stack==8&&Main.syncCalls==1,"old snapshot cannot apply after leaving multiplayer");
   CallM("Apply",true);
   Verify(local.inventory[15].stack==8&&Main.syncCalls==1,"old undo cannot apply after leaving multiplayer");
   Tap(Keys.OemQuestion);
   Verify(Open&&Owner()==local&&ModeTitle()=="单人模式","singleplayer opens after leaving multiplayer");
   SelectRow(2,12);InputKeys("9");Tap(Keys.Enter);
   Verify(local.inventory[15].stack==9&&Main.syncCalls==1&&Msg().StartsWith("已修改")&&Msg().IndexOf("服务器")<0,"singleplayer edit after return needs no network sync");

   // netMode 0 -> 1 clears closed-panel state, including the old single-player lock-time.
   BaseSetup();
   local=Main.player[2];
   Main.netMode=0;Main.time=600;Main.dayTime=true;
   Tap(Keys.OemQuestion);
   SelectRow(2,12);InputKeys("12");Tap(Keys.Enter);
   Verify(local.inventory[15].stack==12&&Main.syncCalls==0&&Undo()!=null,"singleplayer edit and undo before mode switch");
   TapAt(662,465,35);
   Verify(Buffs()[5],"single-player lock-time enabled");
   Tap(Keys.Escape);
   Verify(!Open&&!Main.blockInput,"Escape closes panel");
   Main.time=777;Main.dayTime=false;
   CallM("Tick");
   Verify(Main.time==600&&Main.dayTime,"single-player lock-time keeps working while panel is closed");
   Main.netMode=1;
   CallM("Tick");
   Verify(Owner()==null&&!Open&&!Main.blockInput&&!Buffs()[5]&&Undo()==null&&ListCount()==0&&(int)Field("mode")==0,"entering multiplayer clears old single-player state");
   Main.time=888;Main.dayTime=false;
   CallM("Tick");
   Verify(Main.time==888&&!Main.dayTime,"old lock-time does not force time in multiplayer");
   Tap(Keys.OemQuestion);
   Verify(Open&&ModeTitle()=="多人模式"&&Owner()==local,"multiplayer opens after switching mode");
   TapAt(662,465,35);
   Verify(!Buffs()[5]&&Msg().IndexOf("不可用")>=0&&Msg().IndexOf("服务器")>=0,"lock-time unavailable in multiplayer after mode switch");
   CallM("Apply",true);
   Verify(local.inventory[15].stack==12&&Main.syncCalls==0,"old single-player undo cannot apply in multiplayer");

   // gameMenu blocks opening and clears stale multiplayer state.
   BaseSetup();
   Main.netMode=1;
   Tap(Keys.OemQuestion);
   SelectRow(2,12);InputKeys("8");Tap(Keys.Enter);
   TapAt(57+121*1,465,31);
   Main.gameMenu=true;
   CallM("Tick");
   Verify(Owner()==null&&!Open&&!Main.blockInput&&!Buffs()[1]&&Undo()==null&&ListCount()==0,"return to menu clears multiplayer state");
   Tap(Keys.OemQuestion);
   Verify(!Open&&Owner()==null&&!Main.blockInput,"menu blocks opening panel");
   Main.gameMenu=false;
 }

 static void PlayerWorldSwitch(){
   BaseSetup();
   Main.netMode=1;
   var local=Main.player[2];var p1=Main.player[1];
   Tap(Keys.OemQuestion);
   SelectRow(2,12);InputKeys("8");Tap(Keys.Enter);
   Verify(local.inventory[15].stack==8&&Main.syncCalls==1,"edit local player 2 before player switch");
   TapAt(57+121*1,465,31);
   object oldOwner=Owner();
   Main.myPlayer=1;
   CallM("Tick");
   Verify(Owner()==null&&!Open&&!Main.blockInput&&!Buffs()[1]&&Undo()==null&&ListCount()==0,"switching myPlayer clears old state");
   SetF("input","99");CallM("Apply",false);
   Verify(local.inventory[15].stack==8&&Main.syncCalls==1,"old snapshot cannot edit old player");
   CallM("Apply",true);
   Verify(local.inventory[15].stack==8&&Main.syncCalls==1,"old undo cannot edit old player");
   Tap(Keys.OemQuestion);
   Verify(Open&&Owner()==p1&&Owner()!=oldOwner&&ModeTitle()=="多人模式","panel opens for new local myPlayer=1");
   SelectRow(2,12);
   Verify(Input=="7","new local slot 49 selected");
   InputKeys("9");Tap(Keys.Enter);
   Verify(p1.inventory[49].stack==9&&Main.syncCalls==2&&Main.lastSyncPlayer==1,"new local player edit syncs as player 1");
   Verify(local.inventory[15].stack==8&&local.inventory[49].stack==2,"previous local player untouched");
   Verify(Main.player[0].inventory[49].stack==7&&Main.player[3].inventory[49].stack==7,"other players untouched after switch");
   Main.worldID=421;
   CallM("Tick");
   Verify(Owner()==null&&!Open&&!Main.blockInput&&Undo()==null&&ListCount()==0,"world change clears old state");
   CallM("Apply",true);
   Verify(p1.inventory[49].stack==9&&Main.syncCalls==2,"old undo cannot apply after world change");
   Tap(Keys.OemQuestion);
   Verify(Open&&Owner()==p1&&(int)Field("world")==421&&ModeTitle()=="多人模式","panel reopens in new world");
   SelectRow(2,12);InputKeys("10");Tap(Keys.Enter);
   Verify(p1.inventory[49].stack==10&&Main.syncCalls==3&&Main.lastSyncPlayer==1,"edit works in new world");
 }

 static void DedicatedAndInvalidStates(){
   // netMode 2 is rejected both fresh and with stale state.
   BaseSetup();
   Main.netMode=2;
   Tap(Keys.OemQuestion);
   Verify(!Open&&Owner()==null&&!Main.blockInput,"netMode 2 cannot open panel");
   BaseSetup();
   Main.netMode=1;
   Tap(Keys.OemQuestion);
   SelectRow(2,12);InputKeys("8");Tap(Keys.Enter);
   TapAt(57+121*1,465,31);
   Main.netMode=2;
   CallM("Tick");
   Verify(Owner()==null&&!Open&&!Main.blockInput&&!Buffs()[1]&&Undo()==null&&ListCount()==0,"netMode 2 clears stale multiplayer state");
   Tap(Keys.OemQuestion);
   Verify(!Open&&Owner()==null&&!Main.blockInput,"netMode 2 still cannot open after reset");

   // dedServ flag is rejected with netMode 1 and 0, and clears stale state.
   BaseSetup();
   Main.netMode=1;Main.dedServ=true;
   Tap(Keys.OemQuestion);
   Verify(!Open&&Owner()==null&&!Main.blockInput,"dedServ with netMode 1 cannot open panel");
   BaseSetup();
   Main.netMode=0;Main.dedServ=true;
   Tap(Keys.OemQuestion);
   Verify(!Open&&Owner()==null&&!Main.blockInput,"dedServ with netMode 0 cannot open panel");
   BaseSetup();
   Main.netMode=1;
   Tap(Keys.OemQuestion);
   SelectRow(2,12);InputKeys("8");Tap(Keys.Enter);
   Main.dedServ=true;
   CallM("Tick");
   Verify(Owner()==null&&!Open&&!Main.blockInput&&Undo()==null&&ListCount()==0,"dedServ clears stale multiplayer state");

   // Death, inactive, null and out-of-range player indexes.
   BaseSetup();
   Main.netMode=1;
   var local=Main.player[2];
   Tap(Keys.OemQuestion);
   SelectRow(2,12);InputKeys("8");Tap(Keys.Enter);
   TapAt(57+121*1,465,31);
   local.dead=true;
   CallM("Tick");
   Verify(Owner()==null&&!Open&&!Main.blockInput&&!Buffs()[1]&&Undo()==null&&ListCount()==0,"death clears stale state");
   Tap(Keys.OemQuestion);
   Verify(!Open&&Owner()==null,"dead player cannot open panel");
   local.dead=false;
   Tap(Keys.OemQuestion);
   Verify(Open&&Owner()==local,"revived player can open panel");
   local.active=false;
   CallM("Tick");
   Verify(Owner()==null&&!Open&&!Main.blockInput,"inactive player clears state");
   Tap(Keys.OemQuestion);
   Verify(!Open&&Owner()==null,"inactive player cannot open panel");
   local.active=true;
   Main.myPlayer=-1;
   Tap(Keys.OemQuestion);
   Verify(!Open&&Owner()==null,"myPlayer=-1 rejected");
   Main.myPlayer=99;
   Tap(Keys.OemQuestion);
   Verify(!Open&&Owner()==null,"myPlayer=99 rejected");
   Main.myPlayer=3;Main.player[3]=null;
   Tap(Keys.OemQuestion);
   Verify(!Open&&Owner()==null,"null local player rejected");
   Main.myPlayer=2;
   Tap(Keys.OemQuestion);
   Verify(Open&&Owner()==local,"valid local player opens again");
   Main.myPlayer=1;
   CallM("Tick");
   Verify(Owner()==null&&!Open&&!Main.blockInput,"valid player switch still clears state");
 }

 public static int Run(string[] args){
   try{
     t=Assembly.UnsafeLoadFrom(Path.GetFullPath(args[0])).GetType("Pack");
     if(t==null)throw new Exception("Pack type not found");
     SetF("main",typeof(Terraria.Main));
     if(args.Length>1)shotPrefix=args[1];
     string keyFile=(string)ReadProp("KeyFile");
     if(File.Exists(keyFile))File.Delete(keyFile);
     CallM("LoadKey");
     SinglePlayerBaseline();
     TopBadgeAndOpen();
     NonZeroLocalAndSameName();
     QuantityAndUndo();
     InvalidInputAndStaleUndo();
     LockedTimeAndLocalBuffs();
     InventoryLockRespect();
     RebindInMultiplayer();
     ExitAndModeSwitch();
     PlayerWorldSwitch();
     DedicatedAndInvalidStates();
     BaseSetup();
     if(File.Exists(keyFile))File.Delete(keyFile);
     CallM("LoadKey");
     Console.WriteLine("multiplayer tests: "+checks+" checks passed");
     return 0;
   }catch(Exception e){
     Console.WriteLine(e);
     return 1;
   }
 }
}

static class TestProgram {
  static int Main(string[] args){return MultiplayerTests.Run(args);}
}

namespace Terraria.GameInput { public static class PlayerInput { public static bool WritingText; } }

namespace Terraria {
public class Item {
  public string Name {get;set;}
  public int type, stack, maxStack;
  public byte prefix;
  public static Item Sample(string name,int id,int n,int cap){
    return new Item{Name=name,type=id,stack=n,maxStack=cap};
  }
}
public class Player {
  public Item[] inventory=new Item[59];
  public bool active=true,dead=false,immune=false,ghost=false,mouseInterface=false,lockedInventory=false;
  public string name="测试玩家";
  public int whoAmI=0;
  public int statLife=50,statLifeMax2=100,statMana=5,statManaMax2=20,breath=20,breathMax=200,rocketTime=1,rocketTimeMax=42,wingTimeMax=100,immuneTime=0;
  public float wingTime=1f;
  public Player(){
    for(int k=0;k<inventory.Length;k++)inventory[k]=new Item();
  }
  public bool HasLockedInventory(){return lockedInventory;}
}
public class Main {
  public static object CurrentInputTextTakerOverride;
  public static bool editSign=false,editChest=false,imeCompositionActive=false,inFancyUI=false,ingameOptionsWindow=false;
  public static bool blockInput=false,drawingPlayerChat=false,gameMenu=false,dayTime=true,dedServ=false;
  public static double time=600;
  public static int myPlayer=0,worldID=420,netMode=0;
  public static Player[] player=new Player[0];
  public static Item mouseItem=new Item();
  public static Main instance=new Main();
  public static int syncCalls=0,lastSyncPlayer=-1;
  public static void TrySyncingMyPlayer(){
    syncCalls++;lastSyncPlayer=myPlayer;
  }
}
}
