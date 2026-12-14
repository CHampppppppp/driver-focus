#define DRIVERKEYS_SIMULATION
#include "DriverKeys.c"
EXP int setup(int failure) {
    sim_flags=0;sim_time=0;reset(false,false,false);
    not_ready=failure;
    return ready()&&registered==driverKeys;
}
EXP unsigned frame(uint64_t clock,unsigned flags,uint64_t car) {
    sim_time=clock;sim_flags=flags;sim_car=car;ev=queried=0;
    tick();
    return ev | (down<<4) | ((sim_errors!=0)<<8);
}
EXP int stopTest(void) {
    sim_flags=0;
    DllMain(0,DLL_PROCESS_DETACH,0);
    return !registered&&!down&&!sim_errors;
}
