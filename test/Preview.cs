using System;using System.Drawing;namespace TempleOverlay{static class D{static void Main(string[] a){Vision v=new Vision(a[0]);Painter p=new Painter(a[0]);foreach(Mode m in new Mode[]{Mode.AtziriRush,Mode.RawCurrency}){
for(int i=1;i<a.Length;i++){Bitmap b=new Bitmap(new Bitmap(a[i]));Reading r=v.Read(b);Plan q=Planner.Make(r,m);using(Graphics g=Graphics.FromImage(b))p.Advice(g,b.Width,b.Height,r,q,m);b.Save("/tmp/out_"+(int)m+"_"+i+".png");}
Bitmap t=new Bitmap(3440,1440);using(Graphics g=Graphics.FromImage(t)){g.Clear(Color.Black);p.Tree(g,3440,1440,m);}t.Save("/tmp/tree_"+(int)m+".png");
Bitmap t2=new Bitmap(1920,1080);using(Graphics g=Graphics.FromImage(t2)){g.Clear(Color.Black);p.Tree(g,1920,1080,m);}t2.Save("/tmp/treeS_"+(int)m+".png");
}}}}
