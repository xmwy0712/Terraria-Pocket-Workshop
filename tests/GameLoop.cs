using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using X=Microsoft.Xna.Framework;
using G=Microsoft.Xna.Framework.Graphics;
using K=Microsoft.Xna.Framework.Input;
[assembly:AssemblyVersion("1.4.6.2")]
static class XnaLoopCheck {
  [STAThread] static int Main(){
    using(var host=new Terraria.Main()){
      Terraria.Main.instance=host;
      var mgr=new X.GraphicsDeviceManager(host);
      mgr.PreferredBackBufferWidth=800;mgr.PreferredBackBufferHeight=600;
      var form=(Form)Control.FromHandle(host.Window.Handle);
      form.ShowInTaskbar=false;form.Opacity=0;
      host.Run();
      Console.WriteLine("XNA Game.Run() result: "+host.Result);
      return host.Result;
    }
  }
}

namespace Terraria.GameInput { public static class PlayerInput { public static bool WritingText; } }

namespace Terraria {
public class Item {
    public string Name {get;set;}
    public int type, stack, maxStack;
    public byte prefix;
    public static Item Sample(string name,int id,int n,int cap) {
        return new Item {Name=name,type=id,stack=n,maxStack=cap};
    }
}
public class Player {
    public Item[] inventory=new Item[59];
    public bool mouseInterface=false,active=true,dead=false,immune=false,ghost=false;
    public string name="离线测试";
    public int statLife=50,statLifeMax2=100,statMana=5,statManaMax2=20,breath=20,breathMax=200,rocketTime=1,rocketTimeMax=42,wingTimeMax=100,immuneTime=0;
    public float wingTime=1f;
    public Player(){
        for(int k=0;k<inventory.Length;k++)inventory[k]=new Item();
        inventory[0]=Item.Sample("木材",9,23,9999);
        inventory[1]=Item.Sample("铜短剑",3507,1,1);
        inventory[15]=Item.Sample("木材",9,4,9999);
        inventory[49]=Item.Sample("回忆药水",2350,2,30);
        inventory[50]=Item.Sample("金币",73,17,100);
    }
}
public class Main : X.Game {
    public static object CurrentInputTextTakerOverride;public static bool editSign=false,editChest=false,blockInput=false,drawingPlayerChat=false,gameMenu=false,dayTime=true,dedServ=false;
    public static double time=600;
    public static int myPlayer=0,worldID=420,netMode=0;
    public static Player[] player=new Player[]{ new Player() };
    public static Item mouseItem=new Item();
    public static Main instance;

    public int Result=99;
    int frames;
    protected override void Draw(X.GameTime time){
      base.Draw(time);
      if(++frames<3)return;
      if(OnPostDraw==null||OnTickForThirdPartySoftwareOnly==null){
          if(frames>=25){Result=2;Exit();}
          return;
      }
      Type t=OnPostDraw.Method.DeclaringType;
      var f=BindingFlags.Static|BindingFlags.NonPublic;
      var key=t.GetMethod("Key",f);
      key.Invoke(null,new object[]{new K.KeyboardState(K.Keys.OemQuestion)});
      OnTickForThirdPartySoftwareOnly();
      bool opened=blockInput&&(bool)t.GetField("open",f).GetValue(null);
      typeof(X.Game).GetField("isActive",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(this,true);
      OnPostDraw(time);
      bool rendered=t.GetField("tex",f).GetValue(null)!=null;
      t.GetField("last",f).SetValue(null,new K.KeyboardState());
      key.Invoke(null,new object[]{new K.KeyboardState(K.Keys.OemQuestion)});
      bool closed=!blockInput&&!(bool)t.GetField("open",f).GetValue(null);
      Console.WriteLine("XNA frames="+frames+" opened="+opened+" rendered="+rendered+" closed="+closed);
      Result=(opened&&rendered&&closed)?0:1;
      Exit();
    }

    public static event Action<X.GameTime> OnPostDraw;
    public static event Action OnTickForThirdPartySoftwareOnly;
    public static Action<X.GameTime> DrawHandler(){return OnPostDraw;}
    public static Action TickHandler(){return OnTickForThirdPartySoftwareOnly;}
}
}
