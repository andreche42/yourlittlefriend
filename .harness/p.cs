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
  Away();

  U(()=>{src.Topmost=true;src.Topmost=false;src.Activate();return 0;}); S(400);
  Remind("uno"); Remind("due che e molto lungo e deve andare a capo perche altrimenti in chat non si leggerebbe tutto quanto il testo del promemoria fino alla fine"); Wait(()=>Ring,12000); U(()=>{w.GetType().GetField("ringLeft",F).SetValue(w,2);return 0;}); Ok("smette da sola",Wait(()=>!Ring,5000)); Ok("campanella resta",Bell&&!Open);
  Drag(CX,15); S(700); Shot("drag",192,0,640,180); Ok("trascino: portafile e campanella resta",Open&&Tab==3&&Bell); Drop(); S(500); Ok("file nel portafile",J("holder.json").Contains("compiti")); Shot("holder",192,0,640,180); Away();
  SetCursorPos(CX,15); S(900); Ok("chat due",Chat.Contains("uno")&&Chat.Contains("fine")&&!Bell); Shot("long",192,0,640,180); Away();
 }
}
