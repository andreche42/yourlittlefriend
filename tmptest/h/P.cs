using System.Reflection; using System.Text.Json; using System.Windows; using System.Windows.Controls; using System.Windows.Controls.Primitives; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading; using System.IO;
using YourLittleFriend;
static class P {
  static int bad; static string shots;
  static void Ok(bool c, string n){ Console.WriteLine((c?"PASS ":"FAIL ")+n); if(!c) bad++; }
  static T F<T>(Window w,string n) where T:class => w.FindName(n) as T;
  static void Shot(Window w,string n){ var c=(FrameworkElement)w.Content; const double k=2; int W=(int)(c.ActualWidth+c.Margin.Left+c.Margin.Right),H=(int)(c.ActualHeight+c.Margin.Top+c.Margin.Bottom); var v=new DrawingVisual(); using(var d=v.RenderOpen()){ d.DrawRectangle(w.Background,null,new Rect(0,0,W,H)); d.DrawRectangle(new VisualBrush(c){Stretch=Stretch.None,AlignmentX=AlignmentX.Left,AlignmentY=AlignmentY.Top},null,new Rect(c.Margin.Left,c.Margin.Top,c.ActualWidth,c.ActualHeight)); }
    var r=new RenderTargetBitmap((int)(W*k),(int)(H*k),96*k,96*k,PixelFormats.Pbgra32); r.Render(v); var e=new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using var f=File.Create(Path.Combine(shots,n+".png")); e.Save(f); }
  static string Snap()=>JsonSerializer.Serialize(Settings.Current);
  static async Task<(SettingsWindow,Task<bool?>)> Open(){ var w=new SettingsWindow(); var t=new TaskCompletionSource<bool?>(); _=Dispatcher.CurrentDispatcher.BeginInvoke(()=>t.SetResult(w.ShowDialog())); await Task.Delay(500); return (w,t.Task); }
  static Window Pop(Window w)=>w.OwnedWindows.Cast<Window>().FirstOrDefault();
  static async Task X(Window w){ _=w.Dispatcher.BeginInvoke(()=>w.Close()); await Task.Delay(350); }
  static IEnumerable<Button> Btns(DependencyObject o){ for(int i=0;i<VisualTreeHelper.GetChildrenCount(o);i++){ var c=VisualTreeHelper.GetChild(o,i); if(c is Button b) yield return b; else foreach(var q in Btns(c)) yield return q; } }
  static async Task Press(Window p,string text){ var b=Btns(p).First(x=>(string)x.Content==text); _=p.Dispatcher.BeginInvoke(()=>b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent))); await Task.Delay(500); }
  static async Task Run(){
    var s=Settings.Current; s.Name="Prova"; s.Language="it"; s.Onboarded=true; s.LastVersion=App.Version; s.City="";
    foreach(var prov in new[]{Providers.Local,Providers.All.First(p=>p.Id!=Providers.Local).Id}) foreach (var odd in new[]{false,true}) {
      s.ApiProvider=prov; if(odd){ s.LensSize=333.3; s.BubbleSize=97; s.Opacity=.83; s.HolderKeepDays=7; s.Style="bubble"; s.ApiKey=" k "; }
      var b0=Snap(); var (w,t)=await Open(); F<ListBox>(w,"Nav").SelectedIndex=1; await Task.Delay(300); F<ListBox>(w,"Nav").SelectedIndex=5; await X(w);
      Ok(t.IsCompleted&&Pop(w)==null,$"niente modifiche ({prov},{odd}): si chiude senza avviso"); if(!t.IsCompleted){ if(Pop(w)!=null) await Press(Pop(w),"Annulla"); }
      Ok(Snap()==b0,"  e impostazioni uguali"); }
    s.ApiProvider=Providers.Local; s.ApiKey=""; s.Style="notch";
    var edits=new Dictionary<string,Action<SettingsWindow>>{
      ["nome"]=w=>F<TextBox>(w,"NameIn").Text="Altro", ["lente"]=w=>F<Slider>(w,"LensSizeSl").Value=500, ["opacita"]=w=>F<Slider>(w,"OpacitySl").Value=.6,
      ["deepl"]=w=>F<TextBox>(w,"DeepLIn").Text="x:fx", ["bolla"]=w=>F<RadioButton>(w,"RBubble").IsChecked=true, ["portafile"]=w=>F<RadioButton>(w,"K30").IsChecked=true,
      ["colore"]=w=>F<TextBox>(w,"MascotHex").Text="#FF0000", ["posizione"]=w=>F<Button>(w,"BResetPos").RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)),
      ["chiave ia"]=w=>((PasswordBox)((FrameworkElement)w.FindName("Api")).FindName("KeyIn")).Password="abc" };
    foreach(var n in "AutoStart WebCb UpdCb FChat FHolder FAsk FCalc FTr FWiki FWeather FRemind FBeat FSleep LensCb".Split(' ')) edits[n]=w=>{var c=F<CheckBox>(w,n);c.IsChecked=c.IsChecked!=true;};
    foreach(var (n,ed) in edits){ var b0=Snap(); var (w,t)=await Open(); ed(w); await X(w); var p=Pop(w); Ok(p!=null&&!t.IsCompleted,$"{n}: avviso"); if(p==null) continue; await Press(p,"Annulla"); Ok(t.IsCompleted&&t.Result!=true&&Snap()==b0,$"{n}: Annulla chiude e rimette com'era"); }
    { var (w,t)=await Open(); F<TextBox>(w,"NameIn").Text="Nuovo"; await X(w); Shot(Pop(w),"avviso-it"); await X(Pop(w)); Ok(!t.IsCompleted&&w.IsVisible&&F<TextBox>(w,"NameIn").Text=="Nuovo","x dell'avviso: si torna alle impostazioni");
      await X(w); await Press(Pop(w),"Salva"); Ok(t.IsCompleted&&t.Result==true&&s.Name=="Nuovo","Salva: salva e chiude");
      Ok(File.ReadAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"yourlittlefriend","settings.json")).Contains("Nuovo"),"  scritto nel file"); }
    { var (w,t)=await Open(); F<TextBox>(w,"NameIn").Text="Zeta"; await Press(w,"Annulla"); Ok(t.IsCompleted&&s.Name=="Nuovo","pulsante Annulla: chiude senza avviso"); }
    { var (w,t)=await Open(); F<TextBox>(w,"NameIn").Text="Zeta"; await Press(w,"Salva"); Ok(t.IsCompleted&&s.Name=="Zeta","pulsante Salva: chiude senza avviso"); }
    { var (w,t)=await Open(); F<TextBox>(w,"CityIn").Text="qqzzxxqq"; await X(w); await Press(Pop(w),"Salva"); await Task.Delay(6000); Ok(!t.IsCompleted&&w.IsVisible&&F<TextBlock>(w,"CityStatus").Text.StartsWith("Non trovo"),"citta' inesistente: resta aperta con l'errore"); await X(w); await Press(Pop(w),"Annulla"); Ok(t.IsCompleted&&s.City=="","  poi Annulla chiude"); }
    foreach(var l in new[]{"it","en"}){ s.Language=l; var (w,t)=await Open(); foreach(var (i,n) in new[]{(5,"mascotte"),(2,"aspetto"),(6,"lente"),(4,"funzioni")}){ F<ListBox>(w,"Nav").SelectedIndex=i; await Task.Delay(250); Shot(w,n+"-"+l);} F<TextBox>(w,"NameIn").Text="Q"; await X(w); if(l=="en") Shot(Pop(w),"avviso-en"); await Press(Pop(w),Loc.L("Annulla","Cancel")); }
    { var m=new Mascot(); var w=new Window{Content=m,Width=200,Height=200}; w.Show(); var sc=(ScaleTransform)m.FindName("EyeSc"); double min=1; int blinks=0; bool c=false; var t0=DateTime.UtcNow; while((DateTime.UtcNow-t0).TotalSeconds<11){ await Task.Delay(8); var y=sc.ScaleY; min=Math.Min(min,y); if(y<.6&&!c){c=true;blinks++;} if(y>.95)c=false; } Ok(blinks is 2 or 3 or 4,$"sbatte gli occhi: {blinks} volte in 11 s, min {min:0.00}"); w.Close(); }
    { var (w,t)=await Open(); F<TextBox>(w,"NameIn").Text="Q"; App.Quit(); await Task.Delay(700); Ok(t.IsCompleted,"uscita dall'app con modifiche: non si blocca"); }
  }
  [STAThread] static int Main(string[] a){ shots=a[0]; Directory.CreateDirectory(shots); var app=new App(); app.InitializeComponent(); app.ShutdownMode=ShutdownMode.OnExplicitShutdown; var s0=Settings.Current; s0.Onboarded=true; s0.Name="Prova"; s0.LastVersion=App.Version; s0.AutoUpdate=false; Theme.Apply();
    var d=Dispatcher.CurrentDispatcher; SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(d));
    _=d.BeginInvoke(async()=>{ try{ await Run(); }catch(Exception e){ Console.WriteLine("FAIL "+e); bad++; } Console.WriteLine($"falliti: {bad}"); Console.Out.Flush(); Environment.Exit(bad>0?1:0); });
    Dispatcher.Run(); Thread.Sleep(3000); return bad; }
}
