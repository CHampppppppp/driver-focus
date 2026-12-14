/* DriverKeys 1.3 - ViceHook 0.3.3 / LarpCity 1.3.1.
   Uses SDK queries and a single-frame PAD action. No controller drivers or global hooks.
   F23 and F24 are reserved by controls.ini. Do not put system hotkeys on these keys. */
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <stdint.h>
#include <stdbool.h>
#include "natives.h"
#include "models.h"

#ifndef DRIVERKEYS_SIMULATION
#define VH __declspec(dllimport)
VH void scriptRegister(HMODULE, void (*)(void));
VH void scriptUnregister(HMODULE);
VH void scriptWait(DWORD);
VH void nativeInit(uint64_t);
VH void nativePush64(uint64_t);
VH uint64_t *nativeCall(void);
VH BOOL nativeExists(uint64_t);
VH uint32_t getGameVersion(void);
VH void logLine(const char *);
#else
#include "simulator.h"
#endif
#define NOTE(x) logLine("[DriverKeys] " x)
#define COUNT(a) (sizeof(a)/sizeof((a)[0]))
typedef struct { uint64_t a,b; } Entity;

static uint32_t aimAction(uint64_t model) {
    unsigned l=0, r=COUNT(models);
    while(l<r) {
        unsigned mid=l+(r-l)/2;
        if(models[mid].model==model) return models[mid].aim;
        if(models[mid].model<model) l=mid+1; else r=mid;
    }
    return 0;
}

static Entity entityResult(void) {
    uint64_t *p=nativeCall();
    return p ? (Entity){p[0],p[1]} : (Entity){0,0};
}
static uint64_t value(void) {
    uint64_t *p=nativeCall();
    return p?p[0]:0;
}
static void withEntity(uint64_t id,Entity e) {
    nativeInit(id); nativePush64(e.a); nativePush64(e.b);
}
static bool exists(Entity e) {
    if(!(e.a|e.b)) return false;
    withEntity(N_DOES_ENTITY_EXIST,e);
    return (value()&255)!=0;
}
static bool hasPhone,hasMovie,hasFade,hasStop,hasGameplay,hasInterior;
static bool hasEquipment,hasPad,reportedAim,reportedRejected,reportedUnknown;
static bool ready(void) {
    const uint64_t required[]={N_PLAYER_PED_ID,N_DOES_ENTITY_EXIST,N_IS_PED_IN_ANY_VEHICLE,
        N_GET_VEHICLE_PED_IS_USING,N_GET_PED_IN_VEHICLE_SEAT,N_GET_ENTITY_MODEL};
    if (getGameVersion()!=1794606036u) return false;
    for(unsigned i=0;i<COUNT(required);i++)
        if (!nativeExists(required[i])) return false;
    hasPhone=nativeExists(N_IS_PED_RUNNING_MOBILE_PHONE_TASK)!=0;
    hasMovie=nativeExists(N_IS_CINEMATIC_CAM_RENDERING)!=0;
    hasFade=nativeExists(N_IS_SCREEN_FADED_OUT)!=0;
    hasStop=nativeExists(N_IS_VEHICLE_STOPPED)!=0;
    hasGameplay=nativeExists(N_IS_GAMEPLAY_CAM_RENDERING)!=0;
    hasInterior=nativeExists(N_GET_INTERIOR_FROM_ENTITY)!=0;
    hasEquipment=nativeExists(N_IS_PED_ARMED)!=0;
    hasPad=nativeExists(N_SET_CONTROL_VALUE_NEXT_FRAME)!=0;
    return true;
}
static bool driver(Entity *who,Entity *veh,uint32_t *aim) {
    nativeInit(N_PLAYER_PED_ID); Entity player=entityResult();
    if(!exists(player)) return false;
    withEntity(N_IS_PED_IN_ANY_VEHICLE,player);
    nativePush64(0); nativePush64(0); nativePush64(0);
    if(!(value()&255)) return false;
    withEntity(N_GET_VEHICLE_PED_IS_USING,player); nativePush64(0);
    Entity vehicle=entityResult();
    if(!exists(vehicle)) return false;
    withEntity(N_GET_PED_IN_VEHICLE_SEAT,vehicle); nativePush64(0xffffffffu);
    Entity seat=entityResult();
    if(seat.a!=player.a || seat.b!=player.b) return false;
    withEntity(N_GET_ENTITY_MODEL,vehicle);
    *aim=aimAction(value());
    if(!*aim) return false;
    if(hasFade){ nativeInit(N_IS_SCREEN_FADED_OUT); if(value()&255) return false; }
    *who=player; *veh=vehicle;
    return true;
}
static bool phoneTask(Entity player) {
    if(!hasPhone) return false;
    withEntity(N_IS_PED_RUNNING_MOBILE_PHONE_TASK,player); nativePush64(0);
    return (value()&255)!=0;
}

static bool foreground(void) {
    DWORD id=0; HWND w=GetForegroundWindow();
    return w && GetWindowThreadProcessId(w,&id) && id==GetCurrentProcessId();
}
static bool held(int key) {return (GetAsyncKeyState(key)&0x8000)!=0;}
static bool outUp,outBack,reportedUp,reportedBack,reportedFail,shopPulse,reportedShop;
static void emit(WORD vk,bool want,bool *owned) {
    if(*owned==want) return;
    if(want && (held(vk) || !foreground())) return;
    INPUT evt={0};
    evt.type=INPUT_KEYBOARD;
    evt.ki.wVk=vk;
    evt.ki.dwFlags=want?0:KEYEVENTF_KEYUP;
    if(SendInput(1,&evt,sizeof evt)==1) {
        *owned=want;
        if(want && vk==VK_F23 && !reportedUp) {reportedUp=true;NOTE("Driver focus sent.");}
        if(want && vk==VK_F24) {
            if(shopPulse && !reportedShop) {reportedShop=true;NOTE("Parked menu back sent.");}
            if(!shopPulse && !reportedBack) {reportedBack=true;NOTE("Phone back sent.");}
        }
    } else if(!reportedFail) {
        reportedFail=true;
        NOTE("Windows did not accept an input event.");
    }
}
static void releaseKeys(void) {
    emit(VK_F23,false,&outUp); emit(VK_F24,false,&outBack);
}

typedef struct {
    Entity car, player;
    uint64_t upStart, rightStart, phoneUntil, backUntil, menuUntil;
    bool lastRight,lastCtrl,lastOpen,trackingOpen,trackingRight,wasDriver,wasArmed;
} State;
static State state;
static void reset(bool right,bool ctrl,bool open) {
    releaseKeys();
    shopPulse=false;
    state=(State){.lastRight=right,.lastCtrl=ctrl,.lastOpen=open};
}
enum { HOLD_MS=100, TAP_LIMIT_MS=370, BACK_PULSE_MS=90, PHONE_IDLE_MS=8000, BACK_GRACE_MS=2000,
       MENU_IDLE_MS=15000 };
static bool stopped(Entity vehicle) {
    if(!hasStop) return false;
    withEntity(N_IS_VEHICLE_STOPPED,vehicle);
    return (value()&255)!=0;
}
static bool scriptedView(void) {
    if(!hasGameplay) return false;
    nativeInit(N_IS_GAMEPLAY_CAM_RENDERING);
    uint64_t *p=nativeCall();
    return p && !(p[0]&255);
}
/* The SDK exposes no shop flag. A parked car in an interior or a scripted
   vehicle camera is a candidate. Recent navigation covers open-air shops
   with an ordinary camera. A cinematic alone is never enough. */
static bool parkedMenu(Entity vehicle,bool movie,bool navigated) {
    if(navigated) return true;
    if(hasInterior) {
        withEntity(N_GET_INTERIOR_FROM_ENTITY,vehicle);
        int32_t interior=(int32_t)value();
        if(interior>0) return true;
    }
    return !movie && scriptedView();
}
enum RightAction { NONE_HELD, DRIVER_FOCUS, DRIVER_AIM };
/* Menus cancel the gesture. A change back to unarmed restarts the hold
   timer, so ending an aim never immediately produces a D-pad tap. */
static enum RightAction rightAction(State *s,bool allowed,uint64_t now) {
    if(!allowed || !hasEquipment || (s->lastRight && !s->trackingRight)) {
        s->trackingRight=false;
        return NONE_HELD;
    }
    withEntity(N_IS_PED_ARMED,s->player);
    nativePush64(4);
    uint64_t *result=nativeCall();
    if(!result) {
        if(!reportedUnknown) {reportedUnknown=true;NOTE("Equipment state unavailable. Skipping right-click.");}
        s->trackingRight=false;
        return NONE_HELD;
    }
    bool armed=(result[0]&255)!=0;
    if(!s->lastRight || s->wasArmed!=armed) s->rightStart=now;
    s->wasArmed=armed;
    s->trackingRight=true;
    if(armed) return hasPad ? DRIVER_AIM : NONE_HELD;
    return now-s->rightStart>=HOLD_MS ? DRIVER_FOCUS : NONE_HELD;
}
/* This action expires on the next frame. Never send LT (brake), LB
   (wheel), or D-pad Up as a fallback if the game rejects it. */
static void sendDriverAim(uint32_t action) {
    nativeInit(N_SET_CONTROL_VALUE_NEXT_FRAME);
    nativePush64(0);
    nativePush64(action);
    nativePush64(0x3f800000u); /* 1.0f as a ViceHook argument cell */
    if(value()&255) {
        if(!reportedAim) {reportedAim=true;NOTE("Driver aim input accepted by PAD.");}
    } else if(!reportedRejected) {
        reportedRejected=true;NOTE("Driver aim input not accepted by PAD.");
    }
}
static void tick(void) {
    State *s=&state;
    if(!foreground()) { reset(true,true,true); return; }
    bool right=held(VK_RBUTTON);
    bool ctrl=held(VK_LCONTROL)||held(VK_RCONTROL);
    bool open=held(VK_UP)||held('1');
    bool navigate=held(VK_DOWN)||held(VK_LEFT)||held(VK_RIGHT)||held(VK_RETURN);
    uint64_t now=GetTickCount64();
    if (held(VK_LWIN)||held(VK_RWIN)||held(VK_MENU)||held(VK_ESCAPE)||
        held(VK_F10)||held(VK_F5)||held(VK_TAB)||held('Q')) {
        reset(right,ctrl,open);return;
    }
    if(!open && !right && !ctrl && !navigate && now>=s->menuUntil && !s->trackingOpen && !s->trackingRight &&
       now>=s->phoneUntil && now>=s->backUntil && !outUp && !outBack) {
        reset(false,false,false);return;
    }
    Entity player,car;
    uint32_t aim;
    if(!driver(&player,&car,&aim)) {reset(right,ctrl,open);return;}
    if(s->wasDriver && (car.a!=s->car.a || car.b!=s->car.b ||
                        player.a!=s->player.a || player.b!=s->player.b)) {
        reset(right,ctrl,open);return;
    }
    s->wasDriver=true; s->car=car; s->player=player;
    bool movie=false;
    if(hasMovie) {nativeInit(N_IS_CINEMATIC_CAM_RENDERING);movie=(value()&255)!=0;}
    bool backEdge=ctrl && !s->lastCtrl && !right && !open;
    bool drivingKey=held('W')||held('S')||held('A')||held('D')||held(VK_SPACE);
    bool activePhone=!movie && (right||navigate||backEdge) && phoneTask(player);
    bool phoneContext=!movie && (now<s->phoneUntil || activePhone);
    bool parked=!phoneContext && !drivingKey && (navigate || now<s->menuUntil || backEdge) && stopped(car);
    if(!parked) {
        s->menuUntil=0;
        if(shopPulse) {shopPulse=false; s->backUntil=0;}
    }
    else if(navigate && !right) s->menuUntil=now+MENU_IDLE_MS;
    bool shopBack=backEdge && parked && parkedMenu(car,movie,now<s->menuUntil);
    if(movie) {
        s->trackingOpen=false; s->trackingRight=false; s->phoneUntil=0;
        if(!shopPulse) s->backUntil=0;
        if(!shopBack && now>=s->menuUntil) {reset(right,ctrl,open);return;}
    }
    /* A tap opens the phone. A held Up can be focus, and never arms the
       fallback on its own. Phone state is also checked directly on Ctrl. */
    if(!movie && open && !s->lastOpen && !right) { s->trackingOpen=true; s->upStart=now; }
    if(!open && s->trackingOpen) {
        if(now-s->upStart<TAP_LIMIT_MS) s->phoneUntil=now+PHONE_IDLE_MS;
        s->trackingOpen=false;
    }
    if(now<s->phoneUntil && (navigate||held(VK_SPACE)))
        s->phoneUntil=now+PHONE_IDLE_MS;
    bool canUseRight=right && !movie && !open && !ctrl && !activePhone &&
        (hasPhone || now>=s->phoneUntil) && now>=s->backUntil &&
        now>=s->menuUntil && !scriptedView();
    enum RightAction action=rightAction(s,canUseRight,now);
    if(action!=NONE_HELD) s->phoneUntil=0;
    if(shopBack) {
        shopPulse=true;
        s->backUntil=now+BACK_PULSE_MS;
        s->menuUntil=now+MENU_IDLE_MS;
    } else if(backEdge && phoneContext) {
        shopPulse=false;
        s->backUntil=now+BACK_PULSE_MS;
        s->phoneUntil=now+BACK_GRACE_MS;
    }
    emit(VK_F23,action==DRIVER_FOCUS,&outUp);
    emit(VK_F24,now<s->backUntil,&outBack);
    if(action==DRIVER_AIM && !outUp && !outBack && !held(VK_F23) && foreground())
        sendDriverAim(aim);
    s->lastRight=right; s->lastCtrl=ctrl; s->lastOpen=open;
}
static void driverKeys(void) {
    if(!ready()) { NOTE("Unsupported build or missing vehicle API. No changes."); for(;;)scriptWait(5000); }
    if(hasStop) {NOTE("1.3 ready, driver only. Phone and parked menu back.");}
    else {NOTE("1.3 ready. Vehicle stop query unavailable.");}
    if(!hasEquipment) {NOTE("Right-click disabled. Equipment query unavailable.");}
    else if(!hasPad) {NOTE("Driver aim disabled. PAD action unavailable.");}
    for(;;) { tick(); scriptWait(0); }
}
BOOL WINAPI DllMain(HMODULE module,DWORD reason,LPVOID reserved) {
    (void)reserved;
    if(reason==DLL_PROCESS_ATTACH) {
        DisableThreadLibraryCalls(module);
        scriptRegister(module,driverKeys);
    } else if(reason==DLL_PROCESS_DETACH) {
        releaseKeys();
        scriptUnregister(module);
    }
    return TRUE;
}
