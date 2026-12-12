using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine.InputSystem;
namespace AILimitCamera;

internal sealed class Standalone {
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint id);
    readonly string path;
    internal Standalone(string configPath=null){path=configPath??Settings.SharedPath;}
    Settings settings=new();
    DateTime stamp=DateTime.MinValue;
    ulong nextCheck;
    readonly bool[] pressed=new bool[256];
    readonly bool[] previous=new bool[256];
    bool armed,legacy,noMouse;
    internal void Suspend(){armed=false;}

    internal void Refresh(){
        ulong now=Win.GetTickCount64();
        if(now<nextCheck)return;
        nextCheck=now+1000;
        try{
            DateTime changed=File.GetLastWriteTimeUtc(path);
            if(changed==stamp)return;
            if(!File.Exists(path)){
                if(stamp==DateTime.MinValue){
                    stamp=changed;
                    var old=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AILimitCamera","camera-settings.ini");
                    var initial=Settings.Load(old);
                    initial.Save(path);
                    settings=initial;
                }
                return;
            }
            stamp=changed;
            settings=Settings.Load(path);
            Suspend();
        }catch(Exception e){MelonLoader.MelonLogger.Warning("AI LIMIT Camera 配置读取失败，保留原设置 "+e.Message);}
    }
    float Axis(string positive,string negative)=>(pressed[settings.Key(positive)]?1:0)-(pressed[settings.Key(negative)]?1:0);
    void MouseInput(ref Packet p){
        if(noMouse)return;
        if(!legacy){
            try{
                var m=Mouse.current;
                if(m!=null){
                    var d=m.delta.ReadValue();
                    p.MouseX=d.x;p.MouseY=-d.y;p.Wheel=m.scroll.ReadValue().y/120f;
                    return;
                }
            }catch(Exception){legacy=true;}
        }
        try{
            p.MouseX=UnityEngine.Input.GetAxisRaw("Mouse X")*10;
            p.MouseY=-UnityEngine.Input.GetAxisRaw("Mouse Y")*10;
            p.Wheel=UnityEngine.Input.mouseScrollDelta.y;
        }catch(Exception e){
            noMouse=true;
            MelonLoader.MelonLogger.Warning("AI LIMIT Camera 鼠标不可用，可使用方向键和小键盘 "+e.Message);
        }
    }
    internal uint Read(ref Packet p,bool moving){
        Refresh();
        GetWindowThreadProcessId(GetForegroundWindow(),out uint pid);
        bool focused=pid==Environment.ProcessId;
        foreach(var b in settings.Bindings)pressed[b.Key]=focused&&GetAsyncKeyState(b.Key)<0;
        uint cmd=Sample(ref p,focused,pressed);
        if(moving&&focused)MouseInput(ref p);
        return cmd;
    }
    internal uint Sample(ref Packet p,bool focused,bool[] down){
        p=new Packet{Speed=(float)settings.MovementSpeed,TurnSpeed=(float)settings.RotationSpeed,
            Sensitivity=(float)settings.MouseSensitivity,Smoothing=(float)settings.Smoothing,
            FastMultiplier=(float)settings.FastMultiplier,SlowMultiplier=(float)settings.SlowMultiplier,
            KeepFraming=settings.PortraitKeepVerticalFraming?1u:0u,Focused=focused?1u:0u};
        if(!focused){Suspend();return 0;}
        uint commands=0;
        foreach(var b in settings.Bindings){
            int k=b.Key;
            pressed[k]=down[k];
            if(armed&&down[k]&&!previous[k])commands|=Settings.Command(b.Action);
            previous[k]=down[k];
        }
        armed=true;
        p.MoveX=Axis("右移","左移");p.MoveY=Axis("世界上升","世界下降");p.MoveZ=Axis("前进","后退");
        p.TurnX=Axis("向下转","向上转");p.TurnY=Axis("向右转","向左转");p.TurnZ=Axis("左倾斜","右倾斜");
        p.Zoom=Axis("增大FOV","缩小FOV");
        p.Fast=pressed[settings.Key("按住加速")]?1u:0u;
        return commands;
    }
}
