using System;
using System.Reflection;
using System.Drawing;
class Check{
 static BindingFlags f=BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
 static Type t;
 static void Set(string k,object o){t.GetField(k,f).SetValue(null,o);}
 static object Get(string k){return t.GetField(k,f).GetValue(null);}
 static void Call(string k,params object[] args){t.GetMethod(k,f).Invoke(null,args);}
 static int n=0;
 static void Pass(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("pass: "+label);n++;}
 static int Main(string[] args){
 try{
  t=Assembly.LoadFrom(args[0]).GetType("Pack");
  Set("main",typeof(Terraria.Main));var p=Terraria.Main.player[0];var a=p.inventory;
  Set("owner",p);Set("world",420);Call("Refresh",p,15);
  using(var image=(Bitmap)t.GetMethod("Paint",f).Invoke(null,null)){image.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);}
  Set("input","170");Call("Apply",false);Pass(a[15].stack==170&&a[0].stack==23&&a[50].stack==17,"one slot only");
  Call("Apply",true);Pass(a[15].stack==4,"undo");
  foreach(string bad in new string[]{"0","-1","10000","999999999999","abc"}){Set("input",bad);Call("Apply",false);Pass(a[15].stack==4,"reject "+bad);}
  Call("Max");Call("Apply",false);Pass(a[15].stack==9999&&a[0].stack==23,"max only one");
  a[15].stack=100;Call("Apply",true);Pass(a[15].stack==100,"stale undo");
  Call("Refresh",p,15);a[15].prefix++;Set("input","8");Call("Apply",false);Pass(a[15].stack==100,"prefix");
  Call("Refresh",p,15);a[15]=Terraria.Item.Sample("Wood",9,100,9999);a[15].prefix++;Set("input","8");Call("Apply",false);Pass(a[15].stack==100,"replacement");
  Call("Refresh",p,15);Set("input","8");Terraria.Main.netMode=1;Call("Apply",false);Pass(a[15].stack==100,"multiplayer");Terraria.Main.netMode=0;
  Terraria.Main.worldID++;Call("Apply",false);Pass(a[15].stack==100,"world change");Terraria.Main.worldID--;
  p.dead=true;Call("Apply",false);Pass(a[15].stack==100,"dead");p.dead=false;
  Call("Refresh",p,1);Set("input","2");Call("Apply",false);Pass(a[1].stack==1,"nonstackable");
  Call("Refresh",p,49);Set("input","1");Call("Apply",false);Pass(a[49].stack==1&&a[50].stack==17,"last backpack slot");
  for(int j=0;j<6;j++)Call("Toggle",j);
  Terraria.Main.time=1234;Call("Tick");Pass(p.immune&&p.statLife==100&&p.statMana==20&&p.breath==200&&p.wingTime==100&&p.rocketTime==42&&Terraria.Main.time==600,"six options");
  Terraria.Main.netMode=1;Call("Tick");Pass(Get("owner")==null&&Array.IndexOf((bool[])Get("buffs"),true)<0,"reset");
  Console.WriteLine(n+" checks");return 0;
 }catch(Exception ex){Console.WriteLine(ex);return 1;}
 }
}