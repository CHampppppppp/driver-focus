/* Isolated test platform. No OS input functions or game libraries. */
static uint64_t sim_time,sim_car,id,arg[8],result[2];
static int argcnt,sim_errors,not_ready;
static unsigned sim_flags,ev,down;
static unsigned queried;
enum { DRV=1, PASSENGER=2, RIGHT=4, CTRL=8, OPEN=16, PHONE=32,
       BACKGROUND=64, MOVIE=128, FADED=256, TAB=512, RADIO=1024,
       WIN=2048, SIBLING=4096, BLOCK=8192, NAV=16384, ONE=32768,
       PHYSICAL23=65536, DIFFERENT_CAR=131072, BARE=262144, ONE_CTRL=524288,
       STOP=1u<<20, INTERIOR=1u<<21, SCRIPT_CAM=1u<<22, GAS=1u<<23,
       ENTER=1u<<24, PHYSICAL24=1u<<25, F10_MENU=1u<<26, F5_MENU=1u<<27,
       BRAKE=1u<<28, ALT_HELD=1u<<29, ESC_HELD=1u<<30, ARMED=1u<<31 };
#define EXP __declspec(dllexport)
#define GetForegroundWindow() ((HWND)(uintptr_t)1)
#define GetCurrentProcessId() 3u
#define GetWindowThreadProcessId(h,p) ((*(p)=(sim_flags&BACKGROUND)?8u:3u),1)
#define GetTickCount64() sim_time
#define DisableThreadLibraryCalls(module) ((void)(module))
#define GetAsyncKeyState(k) vk_state(k)
#define SendInput(n,evt,len) mock_input(n,evt,len)
static int vk_state(int vk) {
    if(sim_flags&BACKGROUND) sim_errors++;
    unsigned bits=0;
    switch(vk) {
      case VK_UP: bits=OPEN;break; case '1':bits=ONE;break;
      case VK_RBUTTON:bits=RIGHT;break; case VK_LCONTROL:bits=CTRL;break;
      case VK_RCONTROL:bits=ONE_CTRL;break;
      case VK_TAB:bits=TAB;break; case 'Q':bits=RADIO;break;
      case VK_LWIN:bits=WIN;break;case VK_LEFT:bits=NAV;break;
      case VK_F23:bits=PHYSICAL23;break;
      case VK_F24:bits=PHYSICAL24;break;
      case VK_RETURN:bits=ENTER;break; case 'W':bits=GAS;break;
      case 'S':bits=BRAKE;break;
      case VK_F10:bits=F10_MENU;break;case VK_F5:bits=F5_MENU;break;
      case VK_MENU:bits=ALT_HELD;break;case VK_ESCAPE:bits=ESC_HELD;break;
    }
    return (bits&sim_flags)?0x8000:0;
}
static unsigned mock_input(unsigned n,INPUT *evt,unsigned size) {
    bool up=evt->ki.dwFlags==KEYEVENTF_KEYUP;
    unsigned b=evt->ki.wVk==VK_F23?1:evt->ki.wVk==VK_F24?2:0;
    if(n!=1||size!=sizeof(INPUT)||!b||evt->type!=INPUT_KEYBOARD||
       (up && !(down&b)) || (!up && ((down&b)||(sim_flags&BACKGROUND))))sim_errors++;
    if(sim_flags&BLOCK)return 0;
    if(up)down&=~b; else down|=b;
    ev|=up?(b<<2):b;
    return 1;
}
static void (*registered)(void);
static void scriptRegister(HMODULE m,void(*fn)(void)){(void)m;registered=fn;}
static void scriptUnregister(HMODULE m){(void)m;registered=0;}
static void scriptWait(DWORD d){(void)d;}
static void nativeInit(uint64_t n){argcnt=0;id=n;queried++;}
static void nativePush64(uint64_t v){if(argcnt<8)arg[argcnt++]=v;else sim_errors++;}
static BOOL nativeExists(uint64_t n){
    if(not_ready==1 && n==N_GET_ENTITY_MODEL)return FALSE;
    if(not_ready==2 && n==N_IS_PED_RUNNING_MOBILE_PHONE_TASK)return FALSE;
    if(not_ready==4 && n==N_IS_VEHICLE_STOPPED)return FALSE;
    if(not_ready==5 && (n==N_IS_GAMEPLAY_CAM_RENDERING || n==N_GET_INTERIOR_FROM_ENTITY))return FALSE;
    if(not_ready==6 && n==N_IS_PED_ARMED)return FALSE;
    if(not_ready==7 && n==N_SET_CONTROL_VALUE_NEXT_FRAME)return FALSE;
    return TRUE;
}
static uint32_t getGameVersion(void){return not_ready==3?0:1794606036u;}
static void logLine(const char *msg){(void)msg;}
static uint64_t *nativeCall(void) {
    int expected=0; result[0]=result[1]=0;
    switch(id) {
      case N_PLAYER_PED_ID: if(!(sim_flags&BARE)){result[0]=510;result[1]=788;} break;
      case N_DOES_ENTITY_EXIST: expected=2;result[0]=1;break;
      case N_IS_PED_IN_ANY_VEHICLE: expected=5;result[0]=(sim_flags&(DRV|PASSENGER))!=0;break;
      case N_GET_VEHICLE_PED_IS_USING: expected=3;result[0]=233;result[1]=(sim_flags&DIFFERENT_CAR)?33:22;break;
      case N_GET_PED_IN_VEHICLE_SEAT: expected=3;if(arg[2]!=0xffffffffu)sim_errors++;
        result[0]=510; result[1]=(sim_flags&PASSENGER)?787:788;break;
      case N_GET_ENTITY_MODEL: expected=2;result[0]=sim_car;break;
      case N_IS_PED_RUNNING_MOBILE_PHONE_TASK: expected=3;result[0]=(sim_flags&PHONE)!=0;break;
      case N_IS_CINEMATIC_CAM_RENDERING:result[0]=(sim_flags&MOVIE)!=0;break;
      case N_IS_SCREEN_FADED_OUT:result[0]=(sim_flags&FADED)!=0;break;
      case N_IS_VEHICLE_STOPPED: expected=2;if(arg[0]!=233)sim_errors++;result[0]=(sim_flags&STOP)!=0;break;
      case N_GET_INTERIOR_FROM_ENTITY: expected=2;if(arg[0]!=233)sim_errors++;result[0]=(sim_flags&INTERIOR)?42:0;break;
      case N_IS_GAMEPLAY_CAM_RENDERING:result[0]=(sim_flags&SCRIPT_CAM)==0;break;
      case N_IS_PED_ARMED:
        if(argcnt!=3||arg[0]!=510||arg[1]!=788||arg[2]!=4||not_ready==6)sim_errors++;
        if(not_ready==8)return NULL;
        expected=3;result[0]=(sim_flags&ARMED)!=0;break;
      case N_SET_CONTROL_VALUE_NEXT_FRAME:
        expected=3;
        if(not_ready==7 || !(sim_flags&ARMED) || !(sim_flags&RIGHT) ||
           (down&1) || (ev&0xc0) || arg[0]!=0 || arg[2]!=0x3f800000u)sim_errors++;
        if(arg[1]==0x6777B840u)ev|=0x40;
        else if(arg[1]==0x92F5F01Eu)ev|=0x80;
        else sim_errors++;
        result[0]=(not_ready!=9);break;
      default:sim_errors++;
    }
    if(argcnt!=expected)sim_errors++;
    return result;
}
