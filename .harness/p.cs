using System.IO; using System.Reflection; using System.Runtime.InteropServices; using System.Windows; using System.Windows.Controls; using System.Windows.Media; using YourLittleFriend;
static class P {
 [DllImport("user32.dll")] static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")] static extern void mouse_event(uint f,int x,int y,uint d,IntPtr e);
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static MainWindow w; static StreamWriter log; static int fails; static string O="out";
 static object G(object o,string n)=>o.GetType().GetField(n,F)?.GetValue(o)??o.GetType().GetProperty(n,F)?.GetValue(o);
 static object C(object o,string n,params object[] a)=>o.GetType().GetMethod(n,F).Invoke(o,a);
 static T U<T>(Func<T> f)=>w.Dispatcher.Invoke(f);
 static void Ok(string n,bool b){ if(!b)fails++; log.WriteLine((b?"OK   ":"FAIL ")+n); log.Flush(); }
 static void S(int ms)=>Thread.Sleep(ms);
 static void Shot(string n,int x=192,int y=0,int ww=640,int h=180){ using var b=new System.Drawing.Bitmap(ww,h); using(var g=System.Drawing.Graphics.FromImage(b)) g.CopyFromScreen(x,y,0,0,b.Size); b.Save($"{O}/{n}.png"); }
 static bool Open=>U(()=>(bool)G(w,"isOpen")); static bool Ring=>U(()=>((Alarm)G(w,"alarm")).Ringing); static bool Bell=>U(()=>G(w,"bell")!=null);
 static string Chat=>U(()=>string.Join("|",((SmokeText)G(w,"ChatOut")).Children.OfType<TextBlock>().Select(t=>t.Text)));
 static int Tab=>U(()=>(int)G(w,"tab")); static int Maw=>U(()=>((Canvas)G(G(w,"BigMascot"),"MawBox")).Children.Count);
 static string J(string f){var p=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"yourlittlefriend",f);return File.Exists(p)?File.ReadAllText(p):"";}
 static bool Wait(Func<bool> f,int ms){for(int i=0;i<ms/50;i++){if(f())return true;S(50);}return f();}
 static void Move(int x0,int y0,int x1,int y1,int ms){int n=ms/15;for(int i=1;i<=n;i++){SetCursorPos(x0+(x1-x0)*i/n,y0+(y1-y0)*i/n);S(15);}}
 static void Away(){SetCursorPos(CX,600);Wait(()=>!Open,4000);S(700);}
 static int CX,SW,SH; static long Mem()=>System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64/1024;
 static void Remind(string t)=>U(()=>Reminders.Add(t,DateTime.Now));
 [STAThread] static void Main(){
  Directory.CreateDirectory(O); log=new(O+"/log.txt");
  var d=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"yourlittlefriend"); Directory.CreateDirectory(d);
  File.WriteAllText(d+"/settings.json","{\"Onboarded\":true,\"Name\":\"Andre\",\"Language\":\"it\",\"Theme\":\"ocean\",\"AutoUpdate\":false,\"WeatherOn\":false,\"TrophiesOn\":false,\"NightSleep\":false,\"LastVersion\":\""+App.Version+"\"}");
  var app=new App(); app.InitializeComponent();
  app.DispatcherUnhandledException+=(_,e)=>{Ok("exception "+e.Exception,false);e.Handled=true;};
  app.Startup+=(_,_)=>new Thread(()=>{try{Run();}catch(Exception e){Ok("harness "+e,false);} log.WriteLine("fails="+fails);log.Flush();Environment.Exit(0);}).Start();
  app.Run(); }
 static Window src;
 static void Drag(int fx,int fy){ SetCursorPos(CX,600);S(200);mouse_event(2,0,0,0,IntPtr.Zero);S(250);Move(CX,600,CX,300,200);Move(CX,300,fx,fy,500); }
 static void Drop(){mouse_event(4,0,0,0,IntPtr.Zero);}
 static void Run(){
  S(2500); w=(MainWindow)Application.Current.Dispatcher.Invoke(()=>Application.Current.MainWindow);
  var file=Path.GetFullPath("compiti.txt"); File.WriteAllText(file,"ciao");
  U(()=>{SW=(int)SystemParameters.PrimaryScreenWidth;SH=(int)SystemParameters.PrimaryScreenHeight;CX=SW/2;
   src=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Left=0,Top=0,Width=SW,Height=SH,Background=new SolidColorBrush(Color.FromRgb(70,130,180)),ShowActivated=false};
   src.MouseLeftButtonDown+=(_,_)=>DragDrop.DoDragDrop(src,new DataObject(DataFormats.FileDrop,new[]{file}),DragDropEffects.Copy); src.Show();return 0;});
  log.WriteLine($"screen {SW}x{SH}"); int L=CX-320;
  File.WriteAllBytes(O+"/suoneria.wav",(byte[])typeof(Alarm).GetMethod("Tune",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null));
  Away();
  // 1 promemoria a notch chiuso
  Remind("chiamare mamma"); Ok("1 suona",Wait(()=>Ring,12000)); S(1000);
  Ok("1 resta chiuso",!Open); Ok("1 campanella",Bell); Ok("1 resta nel file",J("reminders.json").Contains("mamma"));
  for(int i=0;i<16;i++){Shot($"bell{i:00}",L,0,640,180);S(40);}
  S(2500); Ok("1 suona ancora",Ring&&!Open);
  SetCursorPos(CX,15); Ok("1 si apre",Wait(()=>Open,2000)); S(700); Ok("1 zitto",!Ring); Ok("1 chat: "+Chat,Tab==1&&Chat.Contains("mamma")); Ok("1 niente campanella",!Bell); Ok("1 file vuoto",!J("reminders.json").Contains("mamma")); Shot("chat",L);
  Away(); Ok("1 timer fermo",U(()=>!((System.Windows.Threading.DispatcherTimer)G(w,"bellShake")).IsEnabled));
  // 2 due insieme + smette da sola
  Remind("uno"); Remind("due"); Wait(()=>Ring,12000); U(()=>{w.GetType().GetField("ringLeft",F).SetValue(w,2);return 0;}); Ok("2 smette da sola",Wait(()=>!Ring,5000)); S(5000); Ok("2 campanella resta",Bell&&!Open);
  // trascino mentre c'è la campanella
  Drag(CX,15); S(500); Ok("2 trascinando: scheda portafile",Open&&Tab==3); Ok("2 campanella resta",Bell);
  Move(CX,15,CX+150,110,200); S(500); Shot("mouth_far",L); Move(CX+150,110,CX-255,95,500); S(400); Shot("mouth_near",L); Ok("2 bocca",Maw==2);
  Move(CX-255,95,CX+60,100,300); S(250); Drop(); for(int i=0;i<44;i++){Shot($"eat{i:00}",L);S(35);} Ok("2 nel portafile",J("holder.json").Contains("compiti")); S(3000); Ok("2 bocca tolta",Maw==0); Shot("after",L);
  Ok("2 foglietto tolto",U(()=>((Grid)((Border)G(w,"Root")).Child).Children.OfType<System.Windows.Shapes.Path>().Count()==0));
  Away(); Ok("2 campanella dopo",Bell); SetCursorPos(CX,15); S(900); Ok("2 chat due: "+Chat,Chat.Contains("uno")&&Chat.Contains("due")&&!Bell); Shot("chat2",L); Away();
  // 3 annullo il trascinamento
  Drag(CX,60); S(600); Ok("3 bocca aperta",Maw==2); Move(CX,60,CX,600,400); S(900); Ok("3 bocca richiusa",Maw==0); Drop(); S(500); Away();
  // 3b scheda +
  SetCursorPos(CX,15);S(700);U(()=>{C(w,"ShowTab",2);return 0;}); Drag(CX,60); S(600); Ok("3b scheda + non mangia (tab "+Tab+")",Maw==0||Tab==3); Drop(); S(400); Away();
  // 4 aperto col mouse fermo
  SetCursorPos(CX,60);SetCursorPos(CX,15);S(900); Remind("aperto"); Ok("4 suona da aperto",Wait(()=>Ring,12000)); S(800); Ok("4 scritto e suona",Ring&&Chat.Contains("aperto")); SetCursorPos(CX+20,20); S(300); Ok("4 mouse: zitto",!Ring); Away();
  // 5 non disturbare mentre suona
  Remind("perso"); Wait(()=>Ring,12000); U(()=>{C(w,"ApplyQuiet",true);return 0;}); Ok("5 zitto e fra le perse",!Ring&&!Bell&&J("missed.json").Contains("perso"));
  U(()=>{Settings.Current.Quiet=false;foreach(var n in new[]{"MiniMascot","BigMascot"})((Mascot)G(w,n)).Quiet=false;return 0;});
  // 6 temi e bolla
  U(()=>{Settings.Current.Theme="light";Theme.Apply();return 0;}); Remind("tema"); Wait(()=>Ring,12000); S(300); Shot("light",L,0,640,60); SetCursorPos(CX,15);S(800);Away();
  U(()=>{Settings.Current.Theme="ocean";Settings.Current.Style="bubble";Settings.Current.BubbleX=CX;Settings.Current.BubbleY=200;Theme.Apply();C(w,"ApplyStyle");return 0;}); S(500);
  Remind("bolla"); Wait(()=>Ring,12000); S(1000); for(int i=0;i<4;i++){Shot($"bubble{i}",CX-120,100,240,200);S(60);} Ok("6 bolla chiusa e campanella",Bell&&!Open);
  SetCursorPos(CX,200);S(300);mouse_event(2,0,0,0,IntPtr.Zero);S(60);mouse_event(4,0,0,0,IntPtr.Zero); Ok("6 clic apre",Wait(()=>Open,2000)); S(800); Ok("6 zitto e chat",!Ring&&Chat.Contains("bolla")); Shot("bubble_open",L,60,640,300);
  U(()=>{Settings.Current.Style="notch";C(w,"ApplyStyle");return 0;}); Away();
  // 7 memoria mangiando
  GC.Collect(); long a=Mem(); for(int i=0;i<4;i++){Drag(CX,60);S(200);Drop();S(3200);} GC.Collect();GC.WaitForPendingFinalizers();GC.Collect(); log.WriteLine($"mem prima {a} KB dopo 4 pasti {Mem()} KB");
 }
}
