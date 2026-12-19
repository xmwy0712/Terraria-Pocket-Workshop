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
    public bool active=true,dead=false,immune=false,ghost=false;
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
public class Main {
    public static bool gameMenu=false,dayTime=true,dedServ=false;
    public static double time=600;
    public static int myPlayer=0,worldID=420,netMode=0;
    public static Player[] player=new Player[]{ new Player() };
    public static Item mouseItem=new Item();
    public static Main instance=new Main();
}
}
