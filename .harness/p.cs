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
  File.WriteAllText(d+"/settings.json","{\"Onboarded\":true,\"Name\":\"Andre\",\"Language\":\"it\",\"Theme\":\"ocean\",\"AutoUpdate\":false,\"WeatherOn\":false,\"TrophiesOn\":true,\"NightSleep\":false,\"LastVersion\":\""+App.Version+"\"}");
  File.WriteAllText(d+"/trophies.json","{\"Won\":{\"wiki\":\"2026-12-01T10:00:00\"}}");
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
  Away();

  U(()=>{src.Topmost=true;src.Topmost=false;src.Activate();return 0;}); S(400);
  Mascot M()=>(Mascot)G(w,"BigMascot"); Mascot MM()=>(Mascot)G(w,"MiniMascot");
  double EX()=>U(()=>((TranslateTransform)G(M(),"EyeTr")).X);
  double Max(string anim,string shot){ U(()=>{C(M(),anim);return 0;}); double m=0; for(int i=0;i<70;i++){m=Math.Max(m,Math.Abs(EX())); if(i==18)Shot(shot,192,0,640,180); S(45);} return Math.Round(m,1); }
  void Idle(bool on)=>U(()=>{((System.Windows.Threading.DispatcherTimer)G(M(),"idle")).IsEnabled=on;return 0;});
  void Eat(string n){ Drag(CX,15); S(600); Ok(n+" bocca aperta",Tab==3&&Maw==1); Move(CX,15,CX-255,95,500); S(400); Shot(n+"_near",192,0,640,180); Move(CX-255,95,CX+60,100,300); S(200); Drop(); for(int i=0;i<44;i++){Shot($"{n}{i:00}",192,0,640,180);S(35);} Ok(n+" nel portafile",J("holder.json").Contains("compiti")); S(2800); Ok(n+" bocca tolta",Maw==0&&U(()=>((Grid)((Border)G(w,"Root")).Child).Children.OfType<System.Windows.Shapes.Path>().Count()==0)); }
  Eat("eat"); Away();
  Drag(CX,15); S(600); bool was=Maw==1; Move(CX,15,CX,600,400); S(900); Ok("annullato: bocca richiusa",was&&Maw==0); Drop(); S(500); Away();
  SetCursorPos(CX,15); S(2500); Idle(false); S(2500);
  Ok("senza occhiali: Peek "+Max("Peek","peek_no"),Max("Peek","peek_no")>8);
  U(()=>{M().Weather=MM().Weather=WeatherMood.Sun;return 0;}); S(900);
  double p=Max("Peek","peek_sun"),l=Max("Look","look_sun"); Ok($"sole: Peek {p} Look {l}",p>2&&p<=4&&l>2&&l<=4);
  U(()=>{M().Mode=MascotMode.Working;return 0;}); double k=0; for(int i=0;i<40;i++){k=Math.Max(k,Math.Abs(EX()));if(i==14)Shot("work_sun",192,0,640,180);S(45);} Ok("sole: lavora "+Math.Round(k,1),k>2&&k<=4.01); U(()=>{M().Mode=MascotMode.Idle;return 0;}); Away();
  Eat("sun"); 
  U(()=>{M().Weather=MM().Weather=WeatherMood.None;Settings.Current.Gear="glasses";M().RefreshLook();return 0;}); S(300); Idle(false); p=Max("Peek","peek_round"); Ok("occhiali tondi: Peek "+p,p>2&&p<=4); Away();
  Remind("prova"); Ok("suona chiuso",Wait(()=>Ring,12000)&&Bell&&!Open); SetCursorPos(CX,15); S(800); Ok("zitto e chat",!Ring&&Chat.Contains("prova"));
 }
}
