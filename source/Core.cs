using System;
using System.IO.MemoryMappedFiles;
using System.Threading;
using System.Collections.Generic;
using UnityEngine;
using MelonLoader;
using Il2CppCinemachine;
[assembly: MelonInfo(typeof(AILimitCamera.Photo), "AI LIMIT Camera", "0.3.5", "Sylva-06")]
[assembly: MelonGame("SenseGames","AILIMIT")]
namespace AILimitCamera;
public sealed class Photo : MelonMod {
    MemoryMappedFile map;
    MemoryMappedViewAccessor view;
    Mutex gate;
    Packet packet;
    readonly Standalone local=new();
    Camera cam;
    CinemachineBrain brain;
    Vector3 pos,velocity,gamePosition;
    Quaternion gameRotation;
    float gameFov;
    bool applied;
    float yaw,pitch,bank,fov,baseFov;
    int rotation;
    Il2Cpp.CameraManager manager;
    Il2Cpp.Player player;
    Vector3 offset;
    Vector3 Target(){
        var follow=manager._OwnerCameraFollow;
        var root=player.transform.position;
        if(follow && (follow.position-root).sqrMagnitude<16f && (follow.position-root).sqrMagnitude>.04f)
            return follow.position;
        return root+Vector3.up*1.15f;
    }
    void Recenter(){
        var target=Target();
        pos=target+offset;
        var angles=Quaternion.LookRotation(target-pos,Vector3.up).eulerAngles;
        pitch=Mathf.DeltaAngle(0,angles.x);yaw=angles.y;
        bank=rotation=0;velocity=Vector3.zero;locked=false;fov=baseFov;
    }
    bool locked,paused,slow,hidden,ownsTime;
    float priorTime,lastTime;
    readonly List<Canvas> masks=new();
    float nextScan;
    public override void OnInitializeMelon(){
        string name=@"Local\AILimitCameraDLLv2-"+Environment.ProcessId;
        gate=new Mutex(false,name+"-Lock");
        map=MemoryMappedFile.CreateNew(name,4096);
        view=map.CreateViewAccessor();
        packet=new Packet{Magic=0x41494c43,Version=1,TimeScale=1};
        view.Write(0,ref packet);
        LoggerInstance.Msg("Camera ready (LateUpdate)");
    }
    public override void OnDeinitializeMelon(){
        try{Restore();}finally{
            view?.Dispose();map?.Dispose();gate?.Dispose();
            view=null;map=null;gate=null;
        }
    }
    bool Enter(){
        try{return gate.WaitOne(0);}catch(AbandonedMutexException){return true;}
    }
    public override void OnLateUpdate(){
        if(view==null||!Enter())return;
        bool publish=false;
        try{
            RestoreRender();
            if(view.ReadUInt32(8)==0){
                uint keys=local.Read(ref packet,cam&&!locked);
                if((keys&1)!=0||cam||!ReferenceEquals(cam,null))Step(keys);
                return;
            }
            local.Suspend();
            view.Read(0,out packet);
            publish=true;
            uint cmd=packet.Commands;
            packet.Commands=0;
            if((cmd&64)!=0)Restore();
            if(!ValidInput(packet)){cmd=32;packet.Error=2;}
            if((cmd&32)!=0 || packet.Magic!=0x41494c43 || packet.Version!=1 ||
               Win.GetTickCount64()-packet.Heartbeat>2000){
                Restore();packet.ClientPid=0;
            }else{
                packet.Error=0;
                Step(cmd);
            }
            packet.State=packet.ClientPid==0?0u:cam?(locked?3u:2u):1u;
            packet.EffectFlags=(hidden?1u:0)|(paused?2u:0)|(slow?4u:0);
            packet.OutputRotation=rotation;
            packet.TimeScale=Time.timeScale;
            packet.X=pos.x;packet.Y=pos.y;packet.Z=pos.z;packet.Fov=fov;
        }catch(Exception ex){
            local.Suspend();
            packet.Error=2;packet.State=0;packet.ClientPid=0;
            LoggerInstance.Error(ex.ToString());
            Restore();
        }finally{
            try{
                if(publish){
                    packet.MouseX=packet.MouseY=packet.Wheel=0;
                    packet.Frames=Win.GetTickCount64();
                    view.Write(0,ref packet);
                }
            }finally{gate.ReleaseMutex();}
        }
    }
    static bool ValidInput(Packet p){
        return p.Speed>=.01f&&p.Speed<=100&&p.FastMultiplier>=1&&p.FastMultiplier<=50&&
            p.TurnSpeed>=.01f&&p.TurnSpeed<=10&&p.Sensitivity>=.00001f&&p.Sensitivity<=.05f&&
            p.Smoothing>=0&&p.Smoothing<=1&&p.SlowMultiplier>=.05f&&p.SlowMultiplier<=1&&
            Math.Abs(p.MoveX)<=1&&Math.Abs(p.MoveY)<=1&&Math.Abs(p.MoveZ)<=1&&
            Math.Abs(p.TurnX)<=1&&Math.Abs(p.TurnY)<=1&&Math.Abs(p.TurnZ)<=1&&
            Math.Abs(p.Zoom)<=1&&Math.Abs(p.MouseX)<=1000000&&Math.Abs(p.MouseY)<=1000000&&Math.Abs(p.Wheel)<=1000000;
    }
    // Keep the photo transform out of the next gameplay and physics updates.
    void RestoreRender(){
        if(!applied)return;
        applied=false;
        if(!cam)return;
        cam.transform.SetPositionAndRotation(gamePosition,gameRotation);
        cam.fieldOfView=gameFov;
    }
    public override void OnUpdate(){RestoreRender();}
    public override void OnFixedUpdate(){RestoreRender();}
    void ReleaseLens(){
        try{RestoreRender();}
        finally{
            if(brain)brain.enabled=true;
            brain=null;manager=null;player=null;cam=null;velocity=Vector3.zero;
        }
    }
    void Restore(){
        bank=rotation=0;locked=hidden=paused=slow=false;
        try{ReleaseLens();}finally{try{ApplyTime();}finally{ShowUI();}}
    }
    void ShowUI(){
        foreach(var canvas in masks)if(canvas)canvas.enabled=true;
        masks.Clear();nextScan=0;
    }
    void HideUI(){
        if(Time.unscaledTime<nextScan)return;
        nextScan=Time.unscaledTime+.2f;
        foreach(var c in UnityEngine.Object.FindObjectsOfType<Canvas>()){
            if(c&&c.isRootCanvas&&c.enabled){
                if(!masks.Contains(c))masks.Add(c);
                c.enabled=false;
            }
        }
    }
    void ApplyTime(){
        if(!paused&&!slow){
            if(ownsTime&&Time.timeScale==lastTime)Time.timeScale=priorTime;
            ownsTime=false;return;
        }
        if(!ownsTime||Time.timeScale!=lastTime)priorTime=Time.timeScale;
        lastTime=paused?0:priorTime*Mathf.Clamp(packet.SlowMultiplier,.05f,1);
        ownsTime=true;Time.timeScale=lastTime;
    }
    void Capture(){
        manager=Il2Cpp.CameraManager.Instance;
        if(!manager||!manager._Owner||!manager._RealCameraScript||!manager._RealCameraScript.isActiveAndEnabled){
            LoggerInstance.Warning("Toggle received: no active player camera");packet.Error=1;return;
        }
        player=manager._Owner;
        cam=manager._RealCameraScript;
        var origin=cam.transform.position;
        baseFov=cam.fieldOfView;
        offset=origin-Target();
        if(offset.sqrMagnitude<.25f||offset.sqrMagnitude>144f)
            offset=cam.transform.rotation*new Vector3(0,0,-4);
        Recenter();
        var b=cam.GetComponent<CinemachineBrain>();
        if(b&&b.enabled){brain=b;b.enabled=false;}
    }
    void Step(uint cmd){
        if(!ReferenceEquals(cam,null)&&(!cam||!cam.isActiveAndEnabled||!manager||!player||manager._Owner!=player||manager._RealCameraScript!=cam)){
            Restore();return;
        }
        if((cmd&1)!=0){
            if(cam){Restore();LoggerInstance.Msg("Camera OFF");return;}
            Capture();
        }
        if(!cam)return;
        if((cmd&256)!=0){hidden=!hidden;if(!hidden)ShowUI();}
        if((cmd&512)!=0)paused=!paused;
        if((cmd&1024)!=0)slow=!slow;
        ApplyTime();if(hidden)HideUI();
        if((cmd&16)!=0)Recenter();
        if((cmd&2)!=0)locked=!locked;
        if((cmd&4)!=0)bank=0;
        if((cmd&8)!=0)fov=baseFov;
        if((cmd&128)!=0)rotation=rotation==0?90:rotation==90?-90:0;
        float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
        bool moving=!locked&&packet.Focused!=0&&(cmd&17)==0;
        if(moving){
            const float deg=57.29578f;
            float x=(packet.TurnY*packet.TurnSpeed*dt+packet.MouseX*packet.Sensitivity)*deg;
            float y=(packet.TurnX*packet.TurnSpeed*dt+packet.MouseY*packet.Sensitivity)*deg;
            bank=Mathf.Repeat(bank-packet.TurnZ*dt*60+180,360)-180;
            float a=(rotation+bank)*Mathf.Deg2Rad;
            yaw+=x*Mathf.Cos(a)+y*Mathf.Sin(a);
            pitch=Mathf.Clamp(pitch+y*Mathf.Cos(a)-x*Mathf.Sin(a),-89.9f,89.9f);
            fov=Mathf.Clamp(fov+dt*packet.Zoom*35-packet.Wheel*2,5,150);
        }
        Quaternion q=Quaternion.Euler(pitch,yaw,rotation+bank);
        if(moving){
            var dir=q*new Vector3(packet.MoveX,0,packet.MoveZ)+Vector3.up*packet.MoveY;
            float speed=packet.Speed*(packet.Fast!=0?packet.FastMultiplier:1);
            float t=packet.Smoothing<=0?1:1-Mathf.Exp(-dt/packet.Smoothing);
            velocity=Vector3.Lerp(velocity,Vector3.ClampMagnitude(dir,1)*speed,t);
            pos+=velocity*dt;
        }else velocity=Vector3.zero;
        var lens=cam.transform;
        gamePosition=lens.position;gameRotation=lens.rotation;gameFov=cam.fieldOfView;
        applied=true;
        lens.SetPositionAndRotation(pos,q);
        packet.RenderFov=rotation!=0&&packet.KeepFraming!=0?
            2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Tan(.5f*fov*Mathf.Deg2Rad)/Mathf.Max(.25f,cam.aspect)):fov;
        cam.fieldOfView=packet.RenderFov;
        if((cmd&1)!=0)LoggerInstance.Msg("Camera ON: pose applied");
    }
}
