using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MusicApp;

internal static class Native {
 [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr param);
 public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr param);
 [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowTextW(IntPtr hwnd, StringBuilder text, int max);
 [DllImport("user32.dll")] public static extern int GetWindowTextLengthW(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hwnd, out RECT r);
 [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hwnd);
 [DllImport("user32.dll")] public static extern uint MapVirtualKeyW(uint code, uint mapType);
 [DllImport("user32.dll")] public static extern bool PostMessageW(IntPtr hwnd, uint msg, IntPtr wp, IntPtr lp);
 [StructLayout(LayoutKind.Sequential)] public struct RECT {public int Left,Top,Right,Bottom;}
 public static List<WinItem> Windows() { var result=new List<WinItem>(); EnumWindows((h,_)=>{if(!IsWindowVisible(h))return true; int n=GetWindowTextLengthW(h);if(n<1)return true;var sb=new StringBuilder(n+1);GetWindowTextW(h,sb,sb.Capacity);string name=sb.ToString().Trim();if(name.Length>0 && !name.Contains("Music",StringComparison.OrdinalIgnoreCase) && !name.Contains("dotnet.exe",StringComparison.OrdinalIgnoreCase) && !name.Contains("cmd.exe",StringComparison.OrdinalIgnoreCase))result.Add(new WinItem(name.Length>42?name[..42]:name,h));return true;},IntPtr.Zero);return result; }
 public static bool Size(IntPtr h,out int w,out int ht){w=ht=0;if(!IsWindow(h)||!GetClientRect(h,out var r))return false;w=r.Right-r.Left;ht=r.Bottom-r.Top;return w>=150&&ht>=150;}
 public static void Key(IntPtr h,int vk){if(!IsWindow(h))return;long scan=MapVirtualKeyW((uint)vk,0);PostMessageW(h,0x100,(IntPtr)vk,(IntPtr)(1L|(scan<<16)));PostMessageW(h,0x101,(IntPtr)vk,(IntPtr)(0xC0000001L|(scan<<16)));}
 public static void AltD(IntPtr h){if(!IsWindow(h))return;long a=MapVirtualKeyW(0x12,0),d=MapVirtualKeyW(0x44,0);PostMessageW(h,0x104,(IntPtr)0x12,(IntPtr)(1L|(a<<16)));PostMessageW(h,0x104,(IntPtr)0x44,(IntPtr)(1L|(d<<16)|(1L<<29)));PostMessageW(h,0x105,(IntPtr)0x44,(IntPtr)(0xC0000001L|(d<<16)|(1L<<29)));PostMessageW(h,0x105,(IntPtr)0x12,(IntPtr)(0xC0000001L|(a<<16)));}
 public static void Click(IntPtr h,double x,double y){if(!Size(h,out int w,out int ht))return;int px=Math.Clamp((int)(x*w),1,w-2),py=Math.Clamp((int)(y*ht),1,ht-2);long lp=((long)py<<16)|(uint)px;PostMessageW(h,0x201,(IntPtr)1,(IntPtr)lp);PostMessageW(h,0x202,IntPtr.Zero,(IntPtr)lp);}
}
internal sealed record WinItem(string Name,IntPtr Handle) {public override string ToString()=> $"{Name} [HWND {Handle}]";}
internal sealed class SavedChar {public string Window {get;set;}="";public bool Chill {get;set;}=false;public bool Find {get;set;}=false;public bool Pickup {get;set;}=true;public bool[] Enabled {get;set;}=new bool[7];public string[] Intervals {get;set;}={"2","2","2","2","2","2","2"};}
internal sealed class SavedConfig {public SavedChar[] Characters {get;set;}=Enumerable.Range(0,1).Select(_=>new SavedChar()).ToArray();}
internal sealed class CharacterPanel:GroupBox {
 readonly MainForm app;readonly int idx; readonly ComboBox windows=new();readonly CheckBox chill=new(),find=new(),pickup=new();readonly CheckBox[] keys=new CheckBox[7];readonly TextBox[] times=new TextBox[7];readonly Button toggle=new();readonly Label status=new();CancellationTokenSource? cts;IntPtr active;
 public bool Running=>cts is {IsCancellationRequested:false};public IntPtr Active=>active;
 public CharacterPanel(MainForm parent,int index,SavedChar saved){app=parent;idx=index;Text="NHÂN VẬT "+index;Font=new Font("Segoe UI",10,FontStyle.Regular);BackColor=Color.White;ForeColor=Color.FromArgb(7,91,183);Padding=new Padding(5);Dock=DockStyle.Fill;
 var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=13,BackColor=Color.White,Padding=new Padding(2)};layout.AutoScroll=true;for(int r=0;r<13;r++)layout.RowStyles.Add(new RowStyle(SizeType.Absolute,r==0?36:r==1?36:32));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,68));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,32));Controls.Add(layout);
 toggle.Text="BẬT / TẮT AUTO";toggle.BackColor=Color.ForestGreen;toggle.FlatStyle=FlatStyle.Flat;toggle.Dock=DockStyle.Fill;toggle.ForeColor=Color.White;toggle.Click+=(_,_)=>Toggle();layout.Controls.Add(toggle,0,0);layout.SetColumnSpan(toggle,2);
 windows.DropDownStyle=ComboBoxStyle.DropDownList;windows.Dock=DockStyle.Fill;layout.Controls.Add(windows,0,1);layout.SetColumnSpan(windows,2);
 chill.Text="Lùa quái Cự Thú / Thiên Ngoại Ảo";chill.Checked=saved.Chill;chill.ForeColor=Color.RoyalBlue;chill.AutoSize=false;chill.Dock=DockStyle.Fill;layout.Controls.Add(chill,0,2);layout.SetColumnSpan(chill,2);
 find.Text="Cổ Mộ";find.Checked=saved.Find;find.AutoSize=false;find.Dock=DockStyle.Fill;layout.Controls.Add(find,0,3);layout.SetColumnSpan(find,2);
 pickup.Text="Nhặt Đồ (Space)";pickup.Checked=saved.Pickup;pickup.AutoSize=true;
 layout.Controls.Add(new Label{Text="Tính năng",AutoSize=true},0,4);layout.Controls.Add(new Label{Text="Giây",AutoSize=true},1,4);
 string[] labels={"Skill 1","Skill 2","Skill 3","Skill 4","Skill 5","Bơm Máu (9)","Bơm Mana (0)"};
 for(int i=0;i<7;i++){keys[i]=new CheckBox{Text=labels[i],Checked=i<saved.Enabled.Length&&saved.Enabled[i],AutoSize=false,Dock=DockStyle.Fill,ForeColor=Color.Black};times[i]=new TextBox{Text=i<saved.Intervals.Length?saved.Intervals[i]:"2",Width=80,Anchor=AnchorStyles.Left};layout.Controls.Add(keys[i],0,i+5);layout.Controls.Add(times[i],1,i+5);}
 status.Text="Sẵn sàng";status.AutoSize=true;status.ForeColor=Color.SlateGray;layout.Controls.Add(status,0,12);layout.SetColumnSpan(status,2);
 windows.Tag=saved.Window;
 }
 public void RefreshWindows(List<WinItem> all){string previous=(windows.SelectedItem as WinItem)?.ToString()??(windows.Tag as string??"");windows.Items.Clear();foreach(var item in all)windows.Items.Add(item);int found=all.FindIndex(x=>x.ToString()==previous);windows.SelectedIndex=found>=0?found:-1;}
 public SavedChar Save()=>new(){Window=(windows.SelectedItem as WinItem)?.ToString()??"",Chill=chill.Checked,Find=find.Checked,Pickup=pickup.Checked,Enabled=keys.Select(k=>k.Checked).ToArray(),Intervals=times.Select(t=>t.Text).ToArray()};
 void Report(string msg){if(IsDisposed)return;try{if(IsHandleCreated)BeginInvoke((Action)(()=>{if(!IsDisposed)status.Text=msg;}));}catch(InvalidOperationException){}}
 public void Toggle(){if(Running){Stop();return;}if(!LicenseGate.Valid()){MessageBox.Show("Bản quyền đã hết hạn. Hãy mở lại Music để kích hoạt.");return;}if(windows.SelectedItem is not WinItem win||!Native.IsWindow(win.Handle)){MessageBox.Show($"Ô {idx}: chọn cửa sổ game hợp lệ.");return;}if(app.Others(this).Any(x=>x.Running&&x.Active==win.Handle)){MessageBox.Show("Cửa sổ này đang được ô khác điều khiển.");return;}double[] intervals=new double[7];for(int i=0;i<7;i++){if(!double.TryParse(times[i].Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out intervals[i])||intervals[i]<0.1||intervals[i]>10800){MessageBox.Show($"Ô {idx}: thời gian tính năng {i+1} phải từ 0,1 đến 10800 giây.");return;}}
 bool[] flags=keys.Select(k=>k.Checked).ToArray();bool moving=chill.Checked;bool finding=find.Checked,picking=true;active=win.Handle;cts=new CancellationTokenSource();var token=cts.Token;toggle.BackColor=Color.IndianRed;status.Text="Đang chạy";app.Save();_=Task.Run(async()=>{try{await Worker(win.Handle,flags,intervals,moving,finding,picking,token);}catch(OperationCanceledException){}catch(Exception ex){Report("Lỗi: "+ex.Message);}finally{try{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>{toggle.BackColor=Color.ForestGreen;status.Text="Đã dừng";if(cts?.Token==token)cts=null;}));}catch(InvalidOperationException){}}});
 }
 public void Stop(){cts?.Cancel();toggle.BackColor=Color.ForestGreen;status.Text="Đã yêu cầu dừng";}
 static readonly Dictionary<char,(double x,double y)> Points=new(){{'A',(112d/864,145d/648)},{'B',(778d/864,139d/648)},{'C',(138d/864,527d/648)},{'D',(766d/864,536d/648)},{'E',(457d/864,540d/648)},{'F',(432d/864,135d/648)},{'G',(112d/864,351d/648)},{'H',(785d/864,351d/648)}};
 static readonly string[] Patterns={"BB DD CC AA","DD CC DD CC","EE DD BB HH","AA BB DD CC","HH DD EE CC","GG AA FF BB","BB HH DD EE","CC GG AA FF","FF BB HH DD","EE CC GG AA","DD EE CC GG","AA FF BB HH","HH BB FF AA","CC EE DD HH","GG CC EE DD","BB DD EE CC","FF AA GG CC","DD HH BB FF","EE GG CC AA","AA CC DD BB"};
 static string Route(){var p=Patterns[Random.Shared.Next(Patterns.Length)].Split(' ').Take(3);return string.Concat(p.Select(x=>new string(x[0],2)));}
 async Task Worker(IntPtr h,bool[] flags,double[] intervals,bool moving,bool finding,bool picking,CancellationToken ct){var watch=System.Diagnostics.Stopwatch.StartNew();double Now()=>watch.Elapsed.TotalSeconds;var due=new double[7];double nextFind=0,nextPickup=0;string seq=moving?Route():"";int pos=0,f1=0,center=0,esc=0;string phase="moving";double nextMove=0,fightEnd=0,nextF1=0,nextReturn=240,returnEnd=0,nextCenter=0,nextEsc=0;
 while(!ct.IsCancellationRequested&&Native.IsWindow(h)&&LicenseGate.Valid()){double now=Now();if(moving&&now>=nextReturn&&!phase.StartsWith("return")){phase="return_pre_pause";returnEnd=now+3;Report("Tạm dừng mọi thao tác 3 giây");}
 if(phase=="return_pre_pause"){if(now<returnEnd){await Task.Delay(20,ct);continue;}Native.AltD(h);phase="return_clicks";center=0;nextCenter=now+.3;Report("Alt+D - nhấp trung tâm 10 lần");}
 if(phase=="return_clicks"){if(now>=nextCenter){if(!Native.Size(h,out _,out _)){nextCenter=now+.5;await Task.Delay(20,ct);continue;}Native.Click(h,.5,.5);center++;nextCenter=now+.25;if(center>=10){phase="return_wait";returnEnd=now+30;Report("Đang chạy về trung tâm (30 giây)");}}await Task.Delay(20,ct);continue;}
 if(phase=="return_wait"){if(now>=returnEnd){phase="return_escape";esc=0;nextEsc=now;Report("Đóng bản đồ: Esc 2 lần");}else{await Task.Delay(20,ct);continue;}}
 if(phase=="return_escape"){if(now>=nextEsc){Native.Key(h,0x1B);esc++;nextEsc=now+.25;if(esc>=2){phase="return_pause";returnEnd=now+2;Report("Chờ 2 giây rồi Chill");}}await Task.Delay(20,ct);continue;}
 if(phase=="return_pause"){if(now>=returnEnd){seq=Route();pos=0;phase="moving";nextMove=now;nextReturn=now+240;for(int i=0;i<7;i++)due[i]=now;nextFind=now;nextPickup=now;Report("Đang Chill");}else{await Task.Delay(20,ct);continue;}}
 if(finding&&now>=nextFind){Native.Key(h,0x09);nextFind=now+2.8;}
 if(picking&&now>=nextPickup){Native.Key(h,0x20);nextPickup=now+0.1;}
 int[] virtualKeys={0x31,0x32,0x33,0x34,0x35,0x39,0x30};
 for(int i=0;i<7;i++){if(!flags[i]||(moving&&i==0))continue;if(now>=due[i]){Native.Key(h,virtualKeys[i]);due[i]=now+intervals[i];}}
 if(moving){if(phase=="moving"&&now>=nextMove){var p=Points[seq[pos]];Native.Click(h,p.x,p.y);pos++;if(pos==seq.Length){phase="fighting";fightEnd=now+15;nextF1=now+1;f1=0;}else nextMove=now+new[]{2d,2.5,3d}[Random.Shared.Next(3)];}
 else if(phase=="fighting"){if(f1<15&&now>=nextF1){Native.Key(h,0x70);f1++;nextF1+=1;}if(now>=fightEnd){seq=Route();pos=0;phase="moving";nextMove=now;}}}
 await Task.Delay(20,ct);
 }
 }
}
internal sealed class MainForm:Form {
 readonly CharacterPanel[] chars=new CharacterPanel[1];readonly string config=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"music_1nv_net8.json");
 public MainForm(){Text="Music";AutoScaleMode=AutoScaleMode.Dpi;ClientSize=new Size(560,680);MinimumSize=new Size(480,600);FormBorderStyle=FormBorderStyle.Sizable;MaximizeBox=true;StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(215,246,231);
 var background=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.StretchImage};string bg=System.IO.Path.Combine(AppContext.BaseDirectory,"forest_background.png");if(System.IO.File.Exists(bg))background.Image=Image.FromFile(bg);Controls.Add(background);
 var content=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(13,8,13,8),RowCount=3,ColumnCount=1,BackColor=Color.FromArgb(220,246,231)};content.RowStyles.Add(new RowStyle(SizeType.Absolute,116));content.RowStyles.Add(new RowStyle(SizeType.Absolute,43));content.RowStyles.Add(new RowStyle(SizeType.Percent,100));background.Controls.Add(content);
 string banner=System.IO.Path.Combine(AppContext.BaseDirectory,"header.png");var header=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.StretchImage};if(System.IO.File.Exists(banner))header.Image=Image.FromFile(banner);content.Controls.Add(header,0,0);
 var refresh=new Button{Text="⟳ Làm mới",Width=110,Height=30,BackColor=Color.White};refresh.Click+=(_,_)=>RefreshWindows();var toolbar=new FlowLayoutPanel{Dock=DockStyle.Fill};toolbar.Controls.Add(refresh);content.Controls.Add(toolbar,0,1);
 var grid=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=1,ColumnCount=1};grid.RowStyles.Add(new RowStyle(SizeType.Percent,100));grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));content.Controls.Add(grid,0,2);
 SavedConfig saved;try{saved=JsonSerializer.Deserialize<SavedConfig>(System.IO.File.ReadAllText(config))??new();}catch{saved=new();}for(int i=0;i<1;i++){chars[i]=new CharacterPanel(this,i+1,i<saved.Characters.Length?saved.Characters[i]:new SavedChar());grid.Controls.Add(chars[i],0,0);}RefreshWindows();FormClosing+=(_,_)=>{foreach(var c in chars)c.Stop();Save();};
 }
 public IEnumerable<CharacterPanel> Others(CharacterPanel current)=>chars.Where(c=>c!=current);
 void RefreshWindows(){var all=Native.Windows();foreach(var c in chars)c.RefreshWindows(all);}
 public void Save(){try{var saved=new SavedConfig{Characters=chars.Select(c=>c.Save()).ToArray()};System.IO.File.WriteAllText(config,JsonSerializer.Serialize(saved,new JsonSerializerOptions{WriteIndented=true}));}catch{}}
}
internal static class Program {
 [STAThread]static void Main(){using var mutex=new Mutex(true,@"Local\Music_1NV_NET8_SingleInstance",out bool created);if(!created){MessageBox.Show("Music đang chạy. Không thể mở thêm bản thứ hai!","Music");return;}ApplicationConfiguration.Initialize();if(!LicenseGate.Activate())return;Application.Run(new MainForm());}
}
