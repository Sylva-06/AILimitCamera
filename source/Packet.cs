using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
namespace AILimitCamera {
[StructLayout(LayoutKind.Sequential,Pack=8)]public struct Packet {
 public uint Magic,Version,ClientPid;public float TimeScale;public ulong Heartbeat;
 public uint Commands,Focused;
 public float MoveX,MoveY,MoveZ,TurnX,TurnY,TurnZ,MouseX,MouseY,Wheel,Speed,TurnSpeed,Sensitivity,Smoothing,FastMultiplier;
 public uint Fast,State,Ack,Error;public ulong Frames;public float X,Y,Z,Fov;public uint Notice;public float Zoom;
 public uint ScreenControls,KeepFraming;public int OutputRotation;public uint EffectFlags,FeatureError;public float Aspect,RenderFov;public float SlowMultiplier;
}
public static class Win {
 [DllImport("kernel32.dll")]public static extern ulong GetTickCount64();
}
}