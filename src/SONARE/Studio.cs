// SONARE modifications, 2026-12-17. Based on SonyPodsWin v0.1.1. GPL-3.0.
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Input;
using SonyPodsWin.Protocol;
using SonyPodsWin.ViewModels;
using Windows.Foundation;
using Windows.System;
using Windows.Storage.Pickers;
using Windows.Media.Control;
using System.ComponentModel;

namespace SonyPodsWin;

public sealed partial class MainWindow
{
    AppStateViewModel S => _state;
    bool updating, seen, waiting, failed, dirty;
    int target, room, request;
    readonly string[] scenes = ["我的房间","客厅","咖啡厅"];
    readonly NoiseControlMode[] noise = [NoiseControlMode.NoiseCancelling, NoiseControlMode.AmbientSound, NoiseControlMode.Off];
    readonly Dictionary<string,CancellationTokenSource> pending = new();
    readonly List<Action> redraw = new();
    readonly List<Slider> sliders = new();
    readonly List<TextBlock> values = new();
    readonly List<Action> sync = new();
    int preset = -1;
    Brush BrushFor(string key) => ((Microsoft.UI.Xaml.Shapes.Rectangle)Root.FindName("Proxy"+key)).Fill;
    static Visibility Show(bool yes) => yes ? Visibility.Visible : Visibility.Collapsed;
    Button Flat(string title) => new() { Content=title, Style=(Style)Application.Current.Resources["Flat"] };

    void Choices(StackPanel host,string[] labels,Func<int> selected,Action<int> click,bool list=false,bool nav=false)
    {
        if(!list) host.Orientation=Orientation.Horizontal;
        for(int i=0;i<labels.Length;i++)
        {
            int index=i;
            var parts=labels[i].Split('|');
            var button=Flat(parts[0]);
            var box=new Grid();
            var mark=new Border { Width=nav?4:list?2:double.NaN, Height=nav?4:list?18:2,
                CornerRadius=new(2),HorizontalAlignment=list?HorizontalAlignment.Left:HorizontalAlignment.Stretch,
                VerticalAlignment=list?VerticalAlignment.Center:VerticalAlignment.Bottom, IsHitTestVisible=false };
            if(nav) mark.HorizontalAlignment=HorizontalAlignment.Center;
            if(list)
            {
                button.Height=40;
                button.CornerRadius=new(8);
                button.FontSize=14;
                button.HorizontalAlignment=HorizontalAlignment.Stretch;
                button.HorizontalContentAlignment=HorizontalAlignment.Left;
                button.Padding=new(14,0,0,0);
            }
            box.Children.Add(button);
            if(parts.Length>1) box.Children.Add(new TextBlock { Text=parts[1],FontSize=11,Opacity=.55,
                Margin=new(0,0,12,0),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Right,IsHitTestVisible=false });
            box.Children.Add(mark);
            host.Children.Add(box);
            button.Click+=(_,_)=>click(index);
            redraw.Add(()=>{
                bool on=selected()==index;
                button.Foreground=BrushFor(on?"SonaInkPrimaryBrush":"SonaInkSecondaryBrush");
                button.Background=list&&on?BrushFor("SonaSurfaceActiveBrush"):new SolidColorBrush(Microsoft.UI.Colors.Transparent);
                mark.Background=BrushFor("SonaInkPrimaryBrush");
                mark.Visibility=Show(on);
            });
        }
    }
    Slider Volume=null!;
    int page;
    void Navigate(int index)
    {
        page=index;
        if(index==0)RefreshTrack();
        for(int i=0;i<Pages.Children.Count;i++) Pages.Children[i].Visibility=Show(index==i);
        Refresh();
    }
    static string ThemeFile => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SONARE","theme.txt");
    void SetTheme(int i)
    {
        Root.RequestedTheme=i==0?ElementTheme.Dark:ElementTheme.Light;
        try
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ThemeFile)!);
            System.IO.File.WriteAllText(ThemeFile,Root.RequestedTheme.ToString());
        }
        catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException) { }
        ThemeGlyph.Glyph=i==0?"\uE706":"\uE708";
        ConfigureTitleBarColors();
        Refresh();
    }
    void BindSwitch(ToggleSwitch toggle,Func<bool> read,Action<bool> write)
    {
        sync.Add(()=>toggle.IsOn=read());
        toggle.Toggled+=(_,_)=>{if(!updating)write(toggle.IsOn);};
    }
    // ScrollViewer measures content with unlimited height. Reserve the viewport
    // for the main row while still allowing overflow on compact displays.
    void ArrangePages()
    {
        double height=Pages.ActualHeight;
        foreach(var layout in new[]{Layout1,Layout3})layout.MinHeight=height;
        DialStage.Height=Diagram.Height=Math.Clamp(height-520,145,220);
        Left1.Spacing=Right1.Spacing=height<650?6:10;
        ResponsePlot.Height=Math.Clamp((height-170)*.32,115,188);
        foreach(var slider in sliders)slider.Height=BandHeight;
        Left3.Spacing=height<620?14:26;
        Right3.Spacing=height<650?6:10;
    }
    double BandHeight=>Math.Clamp((Pages.ActualHeight-170)*.45,152,268);

    void InitializeStudio()
    {
        try
        {
            if(System.IO.File.Exists(ThemeFile)&&System.IO.File.ReadAllText(ThemeFile)=="Light")
            {
                Root.RequestedTheme=ElementTheme.Light;
                ThemeGlyph.Glyph="\uE708";
                ConfigureTitleBarColors();
            }
        }
        catch(Exception ex) when(ex is System.IO.IOException or UnauthorizedAccessException) { }
        Pages.SizeChanged+=(_,_)=>ArrangePages();
        SyncRetry.Click+=(_,_)=>S.RefreshDevice();
        Root.Loaded+=(_,_)=>ArrangePages();
        Choices(Nav,["概览","声场","音质","设置"],()=>page,Navigate,nav:true);
        for(int i=0;i<4;i++)
        {
            int index=i;
            var key=new KeyboardAccelerator {Key=(VirtualKey)((int)VirtualKey.Number1+i),Modifiers=VirtualKeyModifiers.Control};
            key.Invoked+=(_,e)=>{Navigate(index);e.Handled=true;};
            Root.KeyboardAccelerators.Add(key);
        }
        Choices(Themes,["曜石深色","石膏浅色"],()=>Root.RequestedTheme==ElementTheme.Light?1:0,SetTheme);
        Theme.Click+=(_,_)=>SetTheme(Root.RequestedTheme==ElementTheme.Dark?1:0);
        ConnectAction.Click+=async (_,_)=>await S.ToggleConnectAsync();
        Devices.Click+=async (_,_)=>{
            Devices.IsEnabled=false;
            await S.ScanDevicesAsync();
            Devices.IsEnabled=true;
            var menu=new MenuFlyout();
            foreach(var device in S.DiscoveredDevices)
            {
                var item=new MenuFlyoutItem{Text=device.Name+" · "+device.Address};
                item.Click+=async (_,_)=>await S.SelectAndConnectAsync(device);
                menu.Items.Add(item);
            }
            if(menu.Items.Count==0)menu.Items.Add(new MenuFlyoutItem{Text="未发现设备",IsEnabled=false});
            menu.ShowAt(Devices);
        };
        foreach(var host in new[]{AncHome,AncTabs})
            Choices(host,host==AncHome?["降噪|ANC","环境声","关闭|OFF"]:["降噪","环境声","关闭"],
                ()=>S.IsConnected?Array.IndexOf(noise,S.NoiseControlMode):-1,i=>{Cancel("ambient");S.SetNoiseControlMode(noise[i]);},host==AncHome);
        foreach(var host in new[]{ModeHome,Modes})
            Choices(host,host==ModeHome?["标准|Standard","背景音乐|BGM","电影|Cinema"]:["标准","背景音乐","电影"],()=>S.Mode,i=>Listen(i,S.Room),host==ModeHome);
        Choices(RoomHome,scenes,()=>S.Room,i=>Listen(1,i));
        Choices(Rooms,["我的房间|Near","客厅|Mid","咖啡厅|Wide"],()=>S.Room,i=>Listen(1,i),true);
        Status.Click+=(_,_)=>{if(failed)Listen(target,room);else if(S.IsConnected)S.QueryModes();};
        Volume=new Slider{Orientation=Orientation.Vertical,Height=176,Maximum=100};
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Volume,"音量");
        VolumeSlot.Children.Add(Rail(Volume,3));
        Volume.ValueChanged+=(_,_)=>{
            VolumeText.Text=Volume.Value.ToString("0");
            if(!updating)Delay("volume",()=>S.SetHeadphoneVolume((int)Volume.Value));
        };
        Minus.Click+=(_,_)=>Volume.Value=Math.Max(0,Volume.Value-5);
        Plus.Click+=(_,_)=>Volume.Value=Math.Min(100,Volume.Value+5);
        VolumeSlot.AddHandler(UIElement.PointerWheelChangedEvent,new PointerEventHandler((_,e)=>{
            if(!S.IsConnected)return;
            Volume.Value=Math.Clamp(Volume.Value+2*Math.Sign(e.GetCurrentPoint(Audio).Properties.MouseWheelDelta),0,100);
            e.Handled=true;
        }),true);
        Ambient.ValueChanged+=(_,_)=>{DrawRing();if(!updating)Delay("ambient",()=>S.SetAmbientLevel((int)Ambient.Value));};
        BindSwitch(FocusVoice,()=>S.VoiceFocusEnabled,S.SetVoiceFocus);
        BindSwitch(Adaptive,()=>S.AutoAmbientEnabled,S.SetAutoAmbient);
        BindSwitch(Dsee,()=>S.DseeEnabled,S.SetDsee);
        BindSwitch(Chat,()=>S.SpeakToChatEnabled,S.SetSpeakToChat);
        BindSwitch(Multi,()=>S.MultipointEnabled,S.SetMultipoint);
        BindSwitch(Play,()=>S.AutoPlay,v=>S.AutoPlay=v);
        BindSwitch(Pause,()=>S.AutoPause,v=>S.AutoPause=v);
        BindSwitch(Popup,()=>S.ShowPopupOnConnect,v=>S.ShowPopupOnConnect=v);
        BindSwitch(Reconnect,()=>S.AutoReconnect,v=>S.AutoReconnect=v);
        BindSwitch(Logs,()=>S.IsDeveloperLogEnabled,v=>S.IsDeveloperLogEnabled=v);
        Startup.IsOn=Services.StartupSettings.IsRunOnStartupEnabled();
        Startup.Toggled+=(_,_)=>Services.StartupSettings.SetRunOnStartup(Startup.IsOn);
        DefaultVol.ValueChanged+=(_,_)=>{if(!updating)S.DefaultVolume=(int)DefaultVol.Value;};
        Low.ValueChanged+=(_,_)=>{if(!updating)S.LowBatteryThreshold=(int)Low.Value;};
        ConsoleList.ItemsSource=S.LogEntries;
        Clear.Click+=(_,_)=>S.ClearLogs();
        Export.Click+=async (_,_)=>{
            try
            {
                var picker=new FileSavePicker{SuggestedFileName="SONARE"};
                WinRT.Interop.InitializeWithWindow.Initialize(picker,WinRT.Interop.WindowNative.GetWindowHandle(this));
                picker.FileTypeChoices.Add("日志",new List<string>{".txt"});
                var file=await picker.PickSaveFileAsync();
                if(file!=null)await Windows.Storage.FileIO.WriteTextAsync(file,S.ExportAllLogsText());
            }
            catch(Exception ex){await new ContentDialog{XamlRoot=Root.XamlRoot,Title="导出失败",Content=ex.Message,CloseButtonText="关闭"}.ShowAsync();}
        };
        Power.Click+=async (_,_)=>{
            var address=S.CurrentAddress;
            var dialog=new ContentDialog{XamlRoot=Root.XamlRoot,RequestedTheme=Root.RequestedTheme,Title="关闭耳机电源？",
                Content="将断开 "+S.ModelName+" 的所有连接。",PrimaryButtonText="关闭电源",CloseButtonText="取消",DefaultButton=ContentDialogButton.Close};
            if(await dialog.ShowAsync()==ContentDialogResult.Primary&&S.IsConnected&&address==S.CurrentAddress)S.PowerOffHeadphones();
        };
        Choices(Quality,["声音质量优先","稳定连接优先"],()=>S.SoundQualityPriority?0:1,i=>S.SetSoundQualityPriority(i==0));
        BuildShortcuts();
        BuildBank();
        NativePreset.ItemsSource=S.EqPresets;
        NativePreset.SelectionChanged+=(_,_)=>{
            if(!updating&&NativePreset.SelectedItem is EqPresetOption option)
            {
                Cancel("eq");preset=-1;S.SelectEqPreset(option.Id);SyncBank();
            }
        };
        S.EqGraphSyncRequested+=(_,_)=>{if(!pending.ContainsKey("eq")){LoadBands();Refresh();}};
        foreach(var (glyph,command) in new[]{("\uE892",PlaybackControl.TrackDown),("\uE768",PlaybackControl.Play),("\uE769",PlaybackControl.Pause),("\uE893",PlaybackControl.TrackUp)})
        {
            var button=Flat("");
            button.Content=new FontIcon{Glyph=glyph,FontSize=15};
            button.Click+=(_,_)=>S.SendPlaybackControl(command);
            Media.Children.Add(button);
        }
        Track.Text="暂无播放";
        SyncRetry.Click+=(_,_)=>S.RefreshDevice();
        Root.Loaded+=(_,_)=>{Refresh();ReadMedia();};
        Root.ActualThemeChanged+=(_,_)=>DispatcherQueue.TryEnqueue(Refresh);
        LoadBands();
        Refresh();
    }
    private GlobalSystemMediaTransportControlsSessionManager? mediaManager;
    private bool readingMedia;
    private DispatcherTimer? mediaTimer;

    void ReadMedia()
    {
        if(mediaTimer!=null)return;
        mediaTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
        mediaTimer.Tick+=(_,_)=>RefreshTrack();
        Closed+=(_,_)=>mediaTimer.Stop();
        mediaTimer.Start();
        RefreshTrack();
    }

    // Some desktop players publish a track caption without a Windows media session.
    static (string Title,string Artist)? CloudMusicTrack()
    {
        var processes=System.Diagnostics.Process.GetProcessesByName("cloudmusic");
        try
        {
            foreach(var process in processes)
            {
                try
                {
                    var caption=process.MainWindowTitle.Trim();
                    const string suffix=" - 网易云音乐";
                    if(caption.EndsWith(suffix,StringComparison.Ordinal))caption=caption[..^suffix.Length];
                    int separator=caption.LastIndexOf(" - ",StringComparison.Ordinal);
                    if(separator>0 && separator+3<caption.Length && !caption.StartsWith("网易云音乐 - ",StringComparison.Ordinal))
                        return (caption[..separator].Trim(),caption[(separator+3)..].Trim());
                }
                catch(InvalidOperationException) { } // Player exited during enumeration.
                catch(System.ComponentModel.Win32Exception) { }
            }
            return null;
        }
        finally { foreach(var process in processes)process.Dispose(); }
    }

    async Task<(string Title,string Artist)?> CurrentTrack()
    {
        (string Title,string Artist)? paused=null;
        try
        {
            mediaManager??=await GlobalSystemMediaTransportControlsSessionManager.RequestAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(2));
            var current=mediaManager.GetCurrentSession();
            var sessions=mediaManager.GetSessions().ToList();
            if(current!=null){sessions.Remove(current);sessions.Insert(0,current);}
            foreach(var session in sessions)
            {
                try
                {
                    var status=session.GetPlaybackInfo()?.PlaybackStatus;
                    bool playing=status==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
                    if(!playing && (paused!=null || status!=GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused))continue;
                    var info=await session.TryGetMediaPropertiesAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(1));
                    if(string.IsNullOrWhiteSpace(info?.Title))continue;
                    var track=(info.Title,string.IsNullOrWhiteSpace(info.Artist)?info.AlbumArtist??"":info.Artist);
                    if(playing)return track;
                    paused=track;
                }
                catch(Exception ex){System.Diagnostics.Debug.WriteLine(ex.Message);}
            }
        }
        catch(Exception ex){mediaManager=null;System.Diagnostics.Debug.WriteLine(ex.Message);}
        return await Task.Run(CloudMusicTrack) ?? paused;
    }

    async void RefreshTrack()
    {
        if(readingMedia || page!=0 || !AppWindow.IsVisible)return;
        readingMedia=true;
        try
        {
            var track=await CurrentTrack();
            Track.Text=track?.Title??"暂无播放";
            Artist.Text=track?.Artist??"";
        }
        catch(Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex.Message);
            Track.Text="媒体信息不可用";
            Artist.Text="";
        }
        finally {readingMedia=false;}
    }
    void Cancel(string key)
    {
        if(pending.Remove(key,out var old))old.Cancel();
    }
    async void Delay(string key,Action send)
    {
        Cancel(key);
        using var token=new CancellationTokenSource();
        pending[key]=token;
        try
        {
            await Task.Delay(150,token.Token);
            if(token.IsCancellationRequested)return;
            pending.Remove(key);
            if(S.IsConnected)send();
        }
        catch(OperationCanceledException){}
    }
    bool Available(int mode)=>S.IsConnected&&S.Mode>=0&&
        ((mode!=1&&S.Mode!=1)||S.CanBgm)&&((mode!=2&&S.Mode!=2)||S.CanCinema)&&(S.CanBgm||S.CanCinema);
    async void Listen(int mode,int scene)
    {
        if(waiting||!Available(mode))return;
        target=mode;room=Math.Clamp(scene,0,2);
        if(Matches()){failed=false;Refresh();return;}
        int id=++request;
        waiting=true;failed=false;Refresh();
        S.SetMode(mode,room);
        await Task.Delay(4000);
        if(id!=request)return;
        waiting=false;failed=!Matches();Refresh();
    }
    bool Matches()=>S.Mode==target&&(target!=1||S.Room==room);
    void StateChanged(object? sender,PropertyChangedEventArgs e)
    {
        if(e.PropertyName==nameof(S.ConnectionState))
        {
            if(!S.IsConnected)
            {
                foreach(var k in pending.Keys.ToArray())Cancel(k);
                request++;waiting=failed=false;preset=-1;manual=null;
            }
            LoadBands();
        }
        if(e.PropertyName==nameof(S.Mode)&&Matches()&&(waiting||failed))
        {
            request++;waiting=failed=false;
        }
        if(dirty)return;
        dirty=true;
        DispatcherQueue.TryEnqueue(()=>{dirty=false;Refresh();});
    }
    static void Enable(DependencyObject element,bool enabled)
    {
        if(element is Control control){control.IsEnabled=enabled;return;}
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(element);i++)Enable(VisualTreeHelper.GetChild(element,i),enabled);
    }
    void Refresh()
    {
        if(updating)return;
        updating=true;
        try
        {
            bool online=S.IsConnected;
            seen|=online;
            foreach(var panel in new[]{LeftWing,Audio,Media,NoiseControls,Left3,Right3,Left4})Enable(panel,online);
            foreach(var panel in new[]{Modes,ModeHome,Rooms,RoomHome})
            {
                for(int i=0;i<panel.Children.Count;i++)Enable(panel.Children[i],!waiting&&Available(panel==Modes||panel==ModeHome?i:1));
            }
            bool available=Available(0);
            string state=S.ConnectionStatusText;
            if(seen&&state=="未连接")state="连接断开";
            string scene=S.Mode switch{0=>"标准",1=>"背景音乐 · "+scenes[Math.Min(2,(int)S.Room)],2=>"电影",_=>"—"};
            Model.Text=string.IsNullOrWhiteSpace(S.ModelName)||S.ModelName=="--"?"WH-1000XM6":S.ModelName;
            Meta.Text=online?$"{state}    │    {S.AudioCodecLabel}    │    {scene}":state;
            Dot.Fill=BrushFor(online?"SonaStatusOkBrush":"SonaInkTertiaryBrush");
            ConnectAction.Content=S.ConnectButtonText;
            ConnectAction.IsEnabled=S.IsConnectButtonEnabled;
            ConnectAction.Background=BrushFor(online?"SonaSurfaceHoverBrush":"SonaInverseBgBrush");
            ConnectAction.Foreground=BrushFor(online?"SonaInkPrimaryBrush":"SonaInverseInkBrush");
            Battery.Text=online?S.BatteryDisplay:"—";
            Charge.Width=online?1.28*Math.Clamp(S.BatteryPercent??0,0,100):0;
            Sketch.Opacity=online?1:.32;
            Sketch.RenderTransformOrigin=new(.5,.5);
            Sketch.RenderTransform=new ScaleTransform{ScaleX=online?1:.97,ScaleY=online?1:.97};
            SolidWave.Visibility=Show(online&&S.NoiseControlMode==noise[0]);
            DashWave.Visibility=Show(online&&S.NoiseControlMode==noise[1]);
            if(!pending.ContainsKey("volume"))Volume.Value=S.HeadphoneVolume;
            VolumeText.Text=online?Volume.Value.ToString("0"):"—";
            if(!pending.ContainsKey("ambient"))Ambient.Value=Math.Clamp(S.AmbientLevel,1,20);
            Enable(Left3,S.Ready("均衡器"));
            Enable(StudioBank,S.Ready("均衡器"));
            Enable(NativePreset,S.Ready("均衡器"));
            Enable(Recall,S.Ready("均衡器"));
            Enable(Audio,S.Ready("音量"));
            Enable(NoiseControls,S.Ready("降噪"));
            Enable(AncHome,S.Ready("降噪"));
            Ambient.IsEnabled=S.Ready("降噪")&&S.NoiseControlMode==noise[1];
            FocusVoice.IsEnabled=Ambient.IsEnabled&&S.Ready("语音");
            Adaptive.IsEnabled=S.Ready("降噪")&&S.Ready("自适应");
            Dsee.IsEnabled=S.Ready("DSEE");
            Chat.IsEnabled=S.Ready("智能免摘");
            Multi.IsEnabled=S.Ready("多点");
            Enable(Quality,S.Ready("连接质量"));
            SyncRetry.Visibility=Show(online);
            SyncRetry.Content=S.RetryLabel==""?"刷新设备状态":S.RetryLabel+" 回读超时 · 点击重试";
            DrawRing();
            RoomHome.Visibility=Rooms.Visibility=Show(online&&S.Mode==1);
            Status.Content=!available?"当前不可用":waiting?"等待耳机响应…":failed?"切换失败 · 点击重试":"已同步";
            Status.BorderBrush=BrushFor(!available?"SonaStatusWarnBrush":failed?"SonaStatusErrBrush":"SonaHairlineStrongBrush");
            Scene.Text=online?scene:"—";
            int index=S.Mode switch{1=>1+Math.Min((int)S.Room,2),2=>4,_=>0};
            for(int i=0;i<Scenes.Children.Count;i++)Scenes.Children[i].Visibility=Show(i==index);
            Description.Text=new[]{"标准立体声","近距离聆听","适度空间扩散与自然反射，如同在宽敞起居室中聆听落地扬声器","宽阔空间扩散","环绕电影声场"}[index];
            PowerPolicy.Text="自动关机策略　"+(online?S.AutoPowerOffText:"—");
            Paired.ItemsSource=online?S.PairedDevicesText.Split(" · "):new[]{"—"};
            Codec.Text=(online?S.AudioCodecLabel:"—");
            Firmware.Text=online?"固件　"+S.FirmwareVersion:"";
            SyncBank();
            NativePreset.SelectedItem=S.EqPresets.FirstOrDefault(p=>p.Id==S.SelectedEqPreset);
            DefaultVol.Value=S.DefaultVolume;Low.Value=S.LowBatteryThreshold;
            DefaultLabel.Text="连接后默认音量　"+(S.DefaultVolume==0?"关闭":S.DefaultVolume+"%");
            LowLabel.Text="低电量提醒　"+S.LowBatteryThreshold+"%";
            foreach(var update in sync)update();
            LogDetails.Visibility=Show(S.IsDeveloperLogEnabled);
            foreach(var draw in redraw)draw();
        }
        finally{updating=false;}
    }
    void DrawRing()
    {
        int level=(int)Ambient.Value;
        bool ambient=S.NoiseControlMode==noise[1];
        bool off=!S.IsConnected||S.NoiseControlMode==noise[2];
        Dial.Text=!S.IsConnected?"—":off?"关闭":ambient?level.ToString():"降噪";
        Dial.FontSize=ambient&&S.IsConnected?64:44;
        Dial.CharacterSpacing=ambient?0:65;
        Caption.FontSize=18;
        Caption.Visibility=Show(ambient&&S.IsConnected);
        Caption.Text=ambient?"环境声通透等级 · / 20":"";
        Ring.Opacity=off?.1:1;
        double angle=2*Math.PI*(ambient?level/20d:1);
        var f=new PathFigure{StartPoint=new Point(195,37)};
        for(int i=1;i<=2;i++)
        {
            double a=angle*i/2;
            f.Segments.Add(new ArcSegment{Size=new Size(158,158),Point=new Point(195+158*Math.Sin(a),195-158*Math.Cos(a)),SweepDirection=SweepDirection.Clockwise});
        }
        Ring.Data=new PathGeometry{Figures={f}};
    }
    // Keep native keyboard, pointer and accessibility behavior behind the vector rail.
    Grid Rail(Slider slider,double thickness)
    {
        var rail=new Grid{Height=slider.Height,Width=28};
        var track=new Border{Width=thickness,Background=BrushFor("SonaHairlineStrongBrush"),Margin=new(0,6,0,6)};
        var fill=new Border{Width=thickness,VerticalAlignment=VerticalAlignment.Top};
        var dot=new Microsoft.UI.Xaml.Shapes.Ellipse{Width=11,Height=11,VerticalAlignment=VerticalAlignment.Top};
        rail.Children.Add(track);
        rail.Children.Add(fill);
        rail.Children.Add(dot);
        slider.Opacity=0;
        slider.MinWidth=0;
        slider.Width=28;
        rail.Children.Add(slider);
        void Draw()
        {
            double y(double v)=>6+(slider.Height-12)*(slider.Maximum-v)/(slider.Maximum-slider.Minimum);
            double pos=y(slider.Value),zero=y(0);
            dot.Margin=new(0,pos-5.5,0,0);
            fill.Height=Math.Abs(zero-pos);
            fill.Margin=new(0,Math.Min(zero,pos),0,0);
            fill.Background=dot.Fill=BrushFor("SonaInkPrimaryBrush");
            track.Background=BrushFor("SonaHairlineStrongBrush");
            rail.Opacity=slider.IsEnabled?1:.35;
        }
        slider.RegisterPropertyChangedCallback(FrameworkElement.HeightProperty,(_,_)=>{
            rail.Height=slider.Height;
            Draw();
        });
        slider.ValueChanged+=(_,_)=>Draw();
        slider.IsEnabledChanged+=(_,_)=>Draw();
        rail.ActualThemeChanged+=(_,_)=>DispatcherQueue.TryEnqueue(Draw);
        rail.Loaded+=(_,_)=>Draw();
        Draw();
        return rail;
    }
    void LoadBands()
    {
        var raw=S.EqBandSteps;
        bool separate=S.IsConnected&&raw.Count==5&&S.ClearBass.HasValue;
        int n=S.IsConnected?raw.Count+(separate?1:0):6;
        if(n<1)return;
        int center=S.IsConnected?S.EqCenter:10;
        string[] labels=n switch{
            6=>["Clear Bass","400 Hz","1 kHz","2.5 kHz","6.3 kHz","16 kHz"],
            5=>["400 Hz","1 kHz","2.5 kHz","6.3 kHz","16 kHz"],
            10=>["31","63","125","250","500","1k","2k","4k","8k","16k"],
            _=>Enumerable.Range(1,n).Select(i=>i.ToString()).ToArray()};
        Bands.Children.Clear();Bands.ColumnDefinitions.Clear();values.Clear();sliders.Clear();
        for(int i=0;i<n;i++)
        {
            Bands.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            var col=new StackPanel{Spacing=12,HorizontalAlignment=HorizontalAlignment.Center};
            var text=new TextBlock{FontSize=n>6?10:12,FontFamily=new FontFamily("Cascadia Mono"),TextAlignment=TextAlignment.Center};
            var slider=new Slider{Height=BandHeight,Minimum=-center,Maximum=center,Orientation=Orientation.Vertical,Value=!S.IsConnected?0:separate&&i==0?S.ClearBass.GetValueOrDefault():raw[separate?i-1:i]-center,IsEnabled=S.IsConnected};
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(slider,labels[i]);
            slider.ValueChanged+=(_,_)=>{if(!updating){preset=-1;manual=Levels();EditEq();}};
            col.Children.Add(text);col.Children.Add(Rail(slider,2));
            col.Children.Add(new TextBlock{Text=labels[i],FontSize=11,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap});
            Grid.SetColumn(col,i);Bands.Children.Add(col);sliders.Add(slider);values.Add(text);
        }
        if(manual?.Length!=n)manual=null;
        preset=Array.FindIndex(tones,t=>CurveFor(t,n).SequenceEqual(Levels()));
        Plot();
    }
    // SONARE curves use signed offsets. The first six-band control is Clear Bass.
    // Ten-band devices have independent 31 Hz through 16 kHz controls.
    private sealed record Tone(string Name,string Note,int[] Six,int[] Ten);
    private static readonly Tone[] tones=[
        new("原声","所有频段归零，方便对比调音前后的差异。",[0,0,0,0,0,0],[0,0,0,0,0,0,0,0,0,0]),
        new("醇厚人声","突出中频和人声，保留低频的厚度。",[2,1,3,4,2,1],[0,1,2,2,1,3,4,3,2,1]),
        new("激昂","提升低频和高频，突出鼓点和镲片。",[4,2,0,2,4,3],[3,4,3,2,1,0,2,3,4,3]),
        new("柔和","略收低频和高频，保留中频细节。",[-1,-2,1,2,-1,-2],[-1,-1,-1,-2,-1,1,2,0,-1,-2]),
        new("深低音","强调底鼓和贝斯，减少低中频堆积。",[5,-1,0,0,1,0],[5,4,3,0,-1,0,0,0,1,0]),
        new("木吉他","轻提中高频，突出拨弦和琴体共鸣。",[0,2,1,3,2,0],[-1,0,1,2,2,1,3,3,1,0]),
        new("古典","轻提两端，保留弦乐和管乐的层次。",[1,0,0,1,2,3],[1,1,0,0,0,0,1,1,2,3]),
        new("播客","压低底噪所在的低频，突出对白。",[-4,-2,2,3,0,-2],[-4,-4,-3,-2,-1,2,3,2,0,-2]),
        new("影院","加强低频冲击和对白的清晰度。",[3,-2,1,3,1,2],[4,3,2,-1,-2,1,3,2,1,2])
    ];
    int[]? manual;
    int[] Levels()=>sliders.Select(slider=>(int)slider.Value).ToArray();
    static int[] CurveFor(Tone tone,int n)=>n switch{10=>tone.Ten,6=>tone.Six,5=>tone.Six[1..],_=>[]};

    void BuildShortcuts()
    {
        var entries=new (string Title,string Detail,int Noise,int Mode,int Room)[]{
            ("专注","降噪 · 标准",0,0,0),
            ("通勤","环境声 · 标准",1,0,0),
            ("阅读","降噪 · 我的房间",0,1,0),
            ("观影","降噪 · 电影",0,2,0)
        };
        foreach(var entry in entries)
        {
            var button=Flat(entry.Title);
            var labels=new StackPanel{Spacing=4};
            labels.Children.Add(new TextBlock{Text=entry.Title,FontSize=14,TextAlignment=TextAlignment.Center});
            labels.Children.Add(new TextBlock{Text=entry.Detail,FontSize=11,Opacity=.72,TextAlignment=TextAlignment.Center});
            button.Content=labels;
            button.HorizontalAlignment=HorizontalAlignment.Stretch;
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button,entry.Title+" "+entry.Detail);
            Grid.SetColumn(button,Shortcuts.Children.Count);
            Shortcuts.Children.Add(button);
            button.Click+=(_,_)=>{
                if(waiting||!Available(entry.Mode))return;
                Cancel("ambient");
                if(S.NoiseControlMode!=noise[entry.Noise])S.SetNoiseControlMode(noise[entry.Noise]);
                Listen(entry.Mode,entry.Room);
            };
            redraw.Add(()=>{
                button.IsEnabled=S.Ready("降噪")&&!waiting&&Available(entry.Mode);
                bool on=S.IsConnected&&S.NoiseControlMode==noise[entry.Noise]&&S.Mode==entry.Mode&&(entry.Mode!=1||S.Room==entry.Room);
                button.Foreground=BrushFor(on?"SonaInkPrimaryBrush":"SonaInkSecondaryBrush");
                button.Background=on?BrushFor("SonaSurfaceActiveBrush"):new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            });
        }
    }

    void BuildBank()
    {
        Recall.Click+=(_,_)=>{if(manual!=null)ApplyLevels(-1,manual);};
        for(int i=0;i<tones.Length;i++)
        {
            int id=i;
            var tone=tones[i];
            var panel=new StackPanel{Spacing=2};
            var preview=new Microsoft.UI.Xaml.Shapes.Polyline{Width=56,Height=20,StrokeThickness=1.3,StrokeLineJoin=PenLineJoin.Round};
            panel.Children.Add(preview);
            panel.Children.Add(new TextBlock{Text=tone.Name,FontSize=12,TextAlignment=TextAlignment.Center});
            var button=Flat(tone.Name);
            button.Content=panel;
            button.Padding=new Thickness(0,4,0,4);
            button.HorizontalAlignment=HorizontalAlignment.Stretch;
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button,tone.Name);
            ToolTipService.SetToolTip(button,tone.Note);
            Grid.SetRow(button,i/3);
            Grid.SetColumn(button,i%3);
            Presets.Children.Add(button);
            button.Click+=(_,_)=>ApplyLevels(id,CurveFor(tone,sliders.Count));
            int previousCount=0;
            redraw.Add(()=>{
                if(previousCount!=sliders.Count)
                {
                    previousCount=sliders.Count;
                    var gains=CurveFor(tone,previousCount);
                    var points=new PointCollection();
                    for(int k=0;k<gains.Length;k++)points.Add(new Point(2+52d*k/(gains.Length-1),10-1.65*gains[k]));
                    preview.Points=points;
                }
                bool active=preset==id&&S.IsConnected;
                preview.Stroke=button.Foreground=BrushFor(active?"SonaInkPrimaryBrush":"SonaInkSecondaryBrush");
                button.Background=active?BrushFor("SonaSurfaceActiveBrush"):new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            });
        }
    }
    void SyncBank()
    {
        StudioBank.Visibility=Show(sliders.Count is 5 or 6 or 10);
        Recall.Visibility=Show(S.IsConnected&&manual!=null&&manual.Length==sliders.Count&&!manual.SequenceEqual(Levels()));
        PresetName.Text=!S.IsConnected?"":preset<0?"自定义":tones[preset].Name;
        ToneNote.Text=!S.IsConnected?"连接耳机后可选择调音。":preset<0?"拖动推子调整频段，切换预设后可恢复手调。":tones[preset].Note;
    }
    void ApplyLevels(int id,int[] gains)
    {
        if(!S.IsConnected||gains.Length==0||gains.Length!=sliders.Count)return;
        updating=true;
        try
        {
            for(int i=0;i<gains.Length;i++)sliders[i].Value=Math.Clamp(gains[i],sliders[i].Minimum,sliders[i].Maximum);
        }
        finally{updating=false;}
        preset=id;
        EditEq();
    }
    void EditEq()
    {
        Plot();
        foreach(var draw in redraw)draw();
        var steps=sliders.Select(s=>(int)s.Value+S.EqCenter).ToArray();
        bool separate=S.EqBandCount==5&&steps.Length==6&&S.ClearBass.HasValue;
        int center=S.EqCenter;
        Delay("eq",()=>{
            if(center!=S.EqCenter || steps.Length!=S.EqBandCount+(separate?1:0))return;
            if(separate&&S.ClearBass!=steps[0]-center)S.SetClearBass(steps[0]-center);
            S.ApplyCustomEqBands(separate?steps[1..]:steps);
        });
    }
    void Plot()
    {
        SyncBank();
        foreach(bool fill in new[]{false,true})
        {
            var f=new PathFigure{IsClosed=fill};
            double dx=720d/sliders.Count,y0=75;
            for(int i=0;i<sliders.Count;i++)
            {
                double v=sliders[i].Value,y=Math.Round(75-5.2*v),x=dx*(i+.5);
                values[i].Text=v.ToString("+0;-0;0")+(sliders.Count>6?"":" dB");
                if(i==0)f.StartPoint=new Point(x,y);
                else f.Segments.Add(new BezierSegment{Point1=new Point(dx*i,y0),Point2=new Point(dx*i,y),Point3=new Point(x,y)});
                y0=y;
            }
            if(fill)
            {
                f.Segments.Add(new LineSegment{Point=new Point(720-dx/2,150)});
                f.Segments.Add(new LineSegment{Point=new Point(dx/2,150)});
            }
            (fill?Area:Curve).Data=new PathGeometry{Figures={f}};
        }
    }
}



