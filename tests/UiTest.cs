using System;
using System.IO;
using System.Reflection;
using System.Drawing;
using System.Drawing.Imaging;
class UiTest{
 static BindingFlags f=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
 static Type t;
 static void Put(string k,object o){t.GetField(k,f).SetValue(null,o);}
 static object Read(string k){return t.GetField(k,f).GetValue(null);}
 static object Call(string k,params object[] args){return t.GetMethod(k,f).Invoke(null,args);}
 static int checks;
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);checks++;}
 static void Tap(int x,int y,int expected){
   int h=(int)Call("Hit",x,y);Check(h==expected,"hit "+x+","+y+" "+h);Call("Click",h);
 }
 static void Shot(string name){using(var b=(Bitmap)Call("Paint")){using(var stream=File.Open(name+".png",FileMode.CreateNew))b.Save(stream,ImageFormat.Png);}}
 static int Main(string[] args){
   try{
     t=Assembly.LoadFrom(args[0]).GetType("Pack");Put("main",typeof(Terraria.Main));
     if(args[1]=="icon"){
       using(var bmp=new Bitmap(64,64)){
         using(var g=Graphics.FromImage(bmp)){g.Clear(Color.Transparent);Call("Icon",g,12,32,32,3);}
         using(var stream=new MemoryStream()){
           bmp.Save(stream,ImageFormat.Png);
           using(var bw=new BinaryWriter(File.Open("Chest.ico",FileMode.CreateNew))){
             bw.Write((ushort)0);bw.Write((ushort)1);bw.Write((ushort)1);bw.Write((byte)64);bw.Write((byte)64);bw.Write((ushort)0);bw.Write((ushort)1);bw.Write((ushort)32);bw.Write((int)stream.Length);bw.Write(22);bw.Write(stream.ToArray());
           }
         }
       }
       Console.WriteLine("icon ready");return 0;
     }
     var p=Terraria.Main.player[0];var a=p.inventory;
     Put("owner",p);Put("world",420);
     a[3]=Terraria.Item.Sample("火把",8,187,9999);
     a[5]=Terraria.Item.Sample("生命水晶",29,3,9999);
     a[7]=Terraria.Item.Sample("坠落之星",75,12,9999);
     a[20]=Terraria.Item.Sample("翡翠",179,37,9999);
     a[24]=Terraria.Item.Sample("治疗药水",188,15,30);
     Call("Refresh",p,0);Tap(170,325,15);Check((int)Read("sel")==5,"row");
     Tap(445,250,4);Check((string)Read("input")=="3","minus");
     Tap(688,246,5);Check((string)Read("input")=="4","plus");
     Tap(457,297,7);Check((string)Read("input")=="14","add10");
     Tap(568,300,8);Check((string)Read("input")=="114","add100");
     Tap(697,303,9);Check((string)Read("input")=="9999"&&a[15].stack==4,"max without write");
     Tap(506,350,20);Check(a[15].stack==9999&&a[0].stack==23,"single apply");
     Tap(501,397,21);Check(a[15].stack==4,"undo");
     Tap(364,121,3);Check((int)Read("sel")==8,"page right");
     Tap(255,118,2);Check((int)Read("sel")==0,"page left");
     for(int j=0;j<6;j++){Tap(57+121*j,465,30+j);Check(((bool[])Read("buffs"))[j],"on");if(j!=1&&j!=4)Tap(57+121*j,465,30+j);}
     Tap(150,325,15);Tap(557,302,8);Shot(args[1]+"-demo");
     for(int j=0;j<50;j++)a[j]=Terraria.Item.Sample("测试长名称  冰霜与星尘的非常非常长的物品名称 "+j,120+j,9999,9999);
     Call("Refresh",p,49);Check((int)Read("sel")==49,"50th");Shot(args[1]+"-long");
     for(int j=0;j<50;j++)a[j]=new Terraria.Item();
     Call("Refresh",p,0);Tap(70,150,0);Tap(577,350,20);Check(a[0].stack==0&&a[50].stack==17,"empty");Shot(args[1]+"-empty");
     Check((int)Call("Hit",715,39)==1,"close");
     Console.WriteLine(checks+" UI checks passed");return 0;
   }catch(Exception ex){Console.WriteLine(ex);return 1;}
 }
}