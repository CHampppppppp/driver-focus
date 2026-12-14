from pathlib import Path
import ctypes as C
import struct, sys, json

class PE:
    def __init__(self,path):
        self.data=Path(path).read_bytes()
        start=self.U32(0x3c)
        assert self.data[start:start+4]==b'PE\0\0' and self.U16(start+4)==0x8664
        self.opt=start+24
        assert self.U16(self.opt)==0x20b
        self.sec=self.opt+self.U16(start+20)
        self.count=self.U16(start+6)
    def U16(self,i):return struct.unpack_from('<H',self.data,i)[0]
    def U32(self,i):return struct.unpack_from('<I',self.data,i)[0]
    def off(self,rva):
        for i in range(self.count):
            sec=self.sec+i*40
            v=self.U32(sec+12)
            if v<=rva<v+self.U32(sec+16):return self.U32(sec+20)+rva-v
        raise ValueError(rva)
    def string(self,rva):
        offset=self.off(rva)
        return self.data[offset:self.data.index(0,offset)].decode('ascii')
    def exports(self):
        p=self.off(self.U32(self.opt+112))
        names=self.off(self.U32(p+32))
        return {self.string(self.U32(names+4*i)) for i in range(self.U32(p+24))}
    def imports(self):
        rva=self.U32(self.opt+120)
        if rva==0:return {}
        p=self.off(rva)
        out={}
        while self.U32(p+12):
            dll=self.string(self.U32(p+12)).lower()
            q=self.off(self.U32(p) or self.U32(p+16))
            names=set()
            while self.U32(q):
                names.add(self.string(self.U32(q)+2));q+=8
            out[dll]=names
            p+=20
        return out
if not __debug__:
    raise RuntimeError("Run the tests without Python optimization")
home=Path(__file__).resolve().parents[1] / "build"
assert not PE(home/'Simulation.dll').imports(), 'test must be isolated'
prod=PE(home/'DriverKeys.asi')
assert prod.U32(prod.opt+16)>0
imports=prod.imports()
assert set(imports)=={'kernel32.dll','user32.dll','vicehook.dll'}
expected=set((home.parent/'src/ViceHook.def').read_text().split('EXPORTS')[1].split())
assert imports['vicehook.dll']==expected
if len(sys.argv)>1:
    assert expected<=PE(sys.argv[1]).exports()
    print('Local ViceHook exports verified.')
assert imports['user32.dll']=={'GetAsyncKeyState','GetForegroundWindow','GetWindowThreadProcessId','SendInput'}
assert b'DriverKeys' in prod.data
print('x64 plugin matches the ViceHook import list. Simulation has zero external imports.')
a=C.CDLL(str(home/'Simulation.dll'))
a.frame.argtypes=[C.c_uint64,C.c_uint32,C.c_uint64]
a.frame.restype=C.c_uint32
D,P,R,Ctl,U,M,Bg,Movie,Fade,Tab,Q,Win,Other,Fail,Nav,One,Real,Change,Missing,RightCtrl=[1<<i for i in range(20)]
Stopped,Indoor,Scene,Gas,Enter,RealBack,F10,F5,Brake,Alt,Esc=[1<<i for i in range(20,31)]
Armed=1<<31
Aim,BoatAim=0x40,0x80
vs=json.loads((home/'test-models.json').read_text())
car=vs['test_car']
count=0
def frame(ms,fl,expect=0,vehicle=car):
    global count
    actual=a.frame(ms,fl,vehicle)
    assert actual==expect, (count,ms,fl,hex(vehicle),hex(actual),hex(expect))
    count+=1
def start():
    assert a.setup(0)
assert not a.setup(1) and not a.setup(3)
for id_ in vs['on']+vs['skip']+[0,0xdead]:
    ok=id_ in vs['on']
    start()
    frame(1,D|R,0,id_);frame(99,D|R,0,id_);frame(102,D|R,0x11 if ok else 0,id_)
    frame(730,D|R,0x10 if ok else 0,id_);frame(780,D,4 if ok else 0,id_)
    frame(820,D|U,0,id_);frame(888,D,0,id_)
    frame(990,D|Ctl,0x22 if ok else 0,id_);frame(1160,D|Ctl,8 if ok else 0,id_)
    start()
    frame(10,D|Stopped|Indoor|Ctl,0x22 if ok else 0,id_)
    frame(120,D|Stopped|Indoor,8 if ok else 0,id_)
print('models:',len(vs['on']),'enabled,',len(vs['skip']),'excluded, plus two unknowns')
for state in [0,P,D|Fade,D|Movie,D|Missing,D|Tab,D|Win,D|Q,D|Bg]:
    start()
    frame(0,state|R);frame(160,state|R);frame(251,state|M|Ctl)
    frame(280,D|Ctl);frame(320,D)
    frame(410,D|R);frame(620,D|R,0x11);frame(720,state|R,4)
    frame(760,D|R);frame(1000,D|R);frame(1040,D)
start()
frame(0,D|R);frame(50,D);frame(110,D|R);frame(240,D|R,0x11)
frame(242,D|R|Change,4);frame(300,D);frame(450,D|Ctl)
for key in [U,One]:
    start()
    frame(1,D|key);frame(82,D);frame(7800,D|Nav);frame(8600,D|Ctl,0x22)
    frame(8640,D,0x20);frame(8730,D,8);frame(9000,D|RightCtrl,0x22)
    frame(9170,D,8);frame(11100,D|Ctl);frame(11300,D)
    frame(12100,D|key);frame(13500,D|key);frame(13600,D);frame(13800,D|Ctl)
    frame(14000,D);frame(14100,D|key);frame(14165,D);frame(14600,0)
    frame(15100,D|Ctl)
start()
frame(1,D|Ctl);frame(100,D)
frame(10000,D|M|Ctl,0x22);frame(10110,D|M|Ctl,8);frame(10210,D|M|Ctl)
frame(10340,D|R|M);frame(10510,D|R|M);frame(10540,D)
frame(10700,D|U);frame(10760,D);frame(19000,D|Ctl)
assert a.setup(2)
frame(1,D|U);frame(53,D);frame(170,D|Ctl,0x22);frame(192,D|Bg,8)
start()
frame(0,D|R);frame(200,D|R|Real);frame(300,D)
frame(400,D|R);frame(550,D|R|Fail);frame(650,D|R,0x11)
frame(810,D|Fail,0x10);frame(850,D,4)
for key in [Ctl,RightCtrl]:
    for view in [Indoor,Scene,Indoor|Movie,Indoor|Scene,Indoor|Scene|Movie]:
        shop=D|Stopped|view
        start()
        frame(0,shop)
        frame(200,shop|key,0x22); frame(250,shop|key,0x20)
        frame(300,shop|key,8); frame(390,shop|key); frame(440,shop)
        frame(500,shop|key,0x22); frame(650,shop,8)
    for nav in [Nav,Enter]:
        for view in [0,Movie]:
            # Outdoor mod shop and ordinary camera. No phone or Up press.
            shop=D|Stopped|view
            start()
            frame(0,shop|nav); frame(50,shop)
            frame(9000,shop|key,0x22); frame(9110,shop,8)
            frame(18000,shop|key,0x22); frame(18150,shop,8)
            frame(33100,shop|key);frame(33200,shop)
    for excluded in [0,P,D|Fade,D|Missing,D|Tab,D|Q,D|Win,D|Bg,D|Gas,D|Brake,D|F10,D|F5,D|Esc,D|Alt]:
        start()
        frame(0,excluded|Stopped|Indoor|key);frame(120,excluded|Stopped|Indoor)
    # Ordinary traffic stop, driving through an interior, or a movie by itself.
    for excluded in [D|Stopped,D|Indoor,D|Scene,D|Movie|Scene|Stopped,D|Movie|Indoor]:
        start()
        frame(0,excluded|key); frame(250,excluded)
for interrupt in [D,D|Gas|Stopped,D|Stopped|Change,D|Bg,D|Q,0,P|Stopped,D|Stopped|Fade]:
    start()
    frame(1,D|Stopped|Enter); frame(100,D|Stopped|Ctl,0x22)
    frame(129,interrupt,8); frame(205,D|Stopped); frame(300,D|Stopped|Ctl)
start()
frame(0,D|Stopped|Indoor|Ctl|RealBack);frame(140,D|Stopped|Indoor)
frame(200,D|Stopped|M|Nav);frame(240,D|Stopped|M|Ctl,0x22)
frame(355,D|Stopped,8);frame(2440,D|Stopped|Ctl)
assert a.setup(4)
frame(0,D|Stopped|Indoor|Nav);frame(110,D|Stopped|Indoor|Ctl)
frame(230,D);frame(320,D|M|Ctl,0x22);frame(450,D,8)
assert a.setup(5)
frame(0,D|Stopped|Nav);frame(100,D|Stopped|Ctl,0x22);frame(240,D|Stopped,8)
print('Parked menu: both Ctrl keys, navigation, repeated back, camera modes, absent SDK queries and driving exclusions passed.')
for travel in [D,D|Gas,D|Brake,D|Stopped]:
    # Unarmed interaction still requires a deliberate hold.
    start()
    frame(0,travel|R);frame(99,travel|R);frame(100,travel)
    frame(120,travel|R);frame(219,travel|R);frame(220,travel|R,0x11)
    frame(800,travel|R,0x10);frame(820,travel,4)
    frame(890,travel|Ctl);frame(1000,travel)
for takeover in [D|M,D|Stopped|Scene,D|Movie,D|Q,D|Tab,D|Bg,D|F5,D|F10,P,0]:
    start()
    frame(0,D|R);frame(130,D|R,0x11)
    frame(140,takeover|R,4)
    frame(400,D|R);frame(530,D|R);frame(600,D)
    frame(610,D|R);frame(710,D|R,0x11);frame(750,D,4)
    start()
    frame(1,D|R);frame(75,takeover|R);frame(180,D|R);frame(400,D|R);frame(450,D)
start()
frame(1,D|Stopped|Scene|R);frame(180,D|Stopped|Scene|R);frame(200,D|R);frame(300,D)
frame(310,D|Stopped|Enter);frame(330,D|Stopped|R);frame(490,D|Stopped|R)
frame(515,D|Stopped);frame(560,D|Stopped|Ctl,0x22);frame(680,D|Stopped,8)
frame(700,D|Gas|R);frame(830,D|Gas|R,0x11);frame(920,D|Gas,4)
assert a.setup(2)
frame(0,D|U);frame(60,D);frame(120,D|R);frame(300,D|R);frame(310,D)
frame(400,D|Ctl,0x22);frame(510,D,8);frame(2600,D|R);frame(2790,D|R,0x11);frame(2810,D,4)
print('Driver focus: 100 ms threshold, uninterrupted hold, takeover, fresh press, phone fallback and Ctrl isolation passed.')
for vehicle in vs['on']+vs['skip']+[0,0xdead]:
    expected=(BoatAim if vehicle in vs['boats'] else Aim) if vehicle in vs['on'] else 0
    start()
    for ms in (0,40,100,301,850):frame(ms,D|R|Armed,expected,vehicle)
    frame(870,D|Armed,0,vehicle);frame(888,D|Ctl|Armed,0,vehicle)
for travel in (D,D|Gas,D|Brake,D|Stopped):
    start()
    frame(0,travel|R);frame(100,travel|R,0x11)
    frame(130,travel|R|Armed,Aim|4);frame(150,travel|R|Armed,Aim)
    frame(165,travel|R);frame(264,travel|R);frame(265,travel|R,0x11);frame(300,travel,4)
for takeover in (0,P,D|M,D|Movie,D|U,D|One,D|Ctl,D|Stopped|Scene,D|Fade,D|Tab,D|Q,D|Bg,D|F5,D|F10,D|Alt,D|Esc,D|Win,D|Change):
    start()
    frame(1,D|R|Armed,Aim);frame(33,takeover|R|Armed);frame(140,D|R|Armed);frame(250,D|Armed)
    frame(270,D|R|Armed,Aim);frame(303,D|Armed)
for missing in (6,7,8):
    assert a.setup(missing)
    frame(1,D|R|Armed);frame(180,D|R|Armed);frame(301,D)
    frame(400,D|M|Ctl,0x22);frame(530,D,8)
assert a.setup(9)
frame(1,D|R|Armed,Aim);frame(200,D|R|Armed,Aim);frame(220,D)
start()
frame(0,D|R);frame(100,D|R,0x11);frame(150,D|R|Armed|Fail,0x10)
frame(165,D|R|Armed,Aim|4);frame(202,D)
frame(240,D|Stopped|Enter);frame(280,D|Stopped|R|Armed);frame(460,D|Stopped|R|Armed)
frame(480,D|Stopped);frame(560,D|Stopped|Ctl,0x22);frame(680,D|Stopped,8)
print('Context switch: land/boat aim, missing SDK, every takeover, blocked release and phone/parked menu isolation passed.')
start()
frame(1000,D|R);frame(1200,D|R,0x11);assert a.stopTest()
print(count,'simulated input frames passed including focus loss, Ctrl, phone, camera, exit and plugin unload.')
