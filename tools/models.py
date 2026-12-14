"""Generate the model table and test fixtures from the pinned Kerosene list."""
from pathlib import Path
import re
import json

root = Path(__file__).resolve().parents[1]

def write(name, text):
    (root / "build" / name).write_text(text, encoding="utf-8", newline="\n")

# Low 64 bits of MurmurHash3_x64_128, seed 0, as used by the Kerosene model list.
mask=(1<<64)-1
def roll(a,n):
    a&=mask
    return (a<<n | a>>(64-n)) & mask
def mix(a):
    a=(a^(a>>33))*0xff51afd7ed558ccd & mask
    a=(a^(a>>33))*0xc4ceb9fe1a85ec53 & mask
    return a^(a>>33)
def key(name):
    raw=name.lower().encode("ascii")
    c1,c2=0x87c37b91114253d5,0x4cf5ad432745937f
    a=b=0
    for i in range(0,len(raw),16):
        segment=raw[i:i+16]
        x=int.from_bytes(segment[:8],"little")
        y=int.from_bytes(segment[8:],"little")
        a^=roll(x*c1,31)*c2 & mask
        if len(segment)==16:
            a=((roll(a,27)+b)*5+0x52dce729)&mask
        b^=roll(y*c2,33)*c1 & mask
        if len(segment)==16:
            b=((roll(b,31)+a)*5+0x38495ab5)&mask
    a^=len(raw)
    b^=len(raw)
    a=(a+b)&mask
    b=(b+a)&mask
    return (mix(a)+mix(b))&mask
assert key("player_story000_00")==0x6B13B6B43F959856
assert key("buzzard")==0x964E35F77D2E6F77
vfile=root / "data/vehicles.txt"
on,skip,boats={},{},set()
for l in vfile.read_text(encoding="utf-8-sig").splitlines():
    if not l or l.startswith("#"):continue
    category,name,*extra=l.strip().split("|")
    assert re.fullmatch("[a-zA-Z0-9_]+",name)
    n=key(name)
    if extra and extra[0].startswith("0x"):
        n=int(extra[0],16)
    excluded=category in ("Helicopters","Planes","Trailers & Trains") or name in ("cargobob","lazer","polmav","valkyrie","blimp","airmule")
    (skip if excluded else on)[n]=name
    if category=="Boats":boats.add(n)
for n in set(on) & set(skip):
    print("Exclude duplicate aircraft or trailer:",on.pop(n),skip[n])
assert all(key(name) not in on for name in ("buzzard","valkyrie","polmav","dodo","shamal","cargobob","lazer"))
assert key("banshee") in on and len(on)>200 and key("dinghy") in boats and boats<=set(on)
# ViceHook PAD uses a 32-bit action name, distinct from 64-bit model IDs.
def joaat(name):
    h=0
    for b in name.lower().encode("ascii"):
        h=(h+b)*1025 & 0xffffffff
        h ^= h>>6
    h=h*9 & 0xffffffff
    return (h^(h>>11))*32769 & 0xffffffff
car_action=joaat("INPUT_VEH_CAR_AIM")
boat_action=joaat("INPUT_VEH_BOAT_AIM")
assert (car_action,boat_action)==(0x6777B840,0x92F5F01E)
write("models.h","/* Allow only known driver models. Generated from Kerosene v0.11.0-alpha. */\n"+
      "static const struct { uint64_t model; uint32_t aim; } models[]={\n"+
      "".join(f"   {{0x{n:016x}ULL, 0x{boat_action if n in boats else car_action:08x}u}}, /* {v} */\n" for n,v in sorted(on.items()))+"};\n")
write("test-models.json",json.dumps({"on":list(on),"skip":list(skip),"test_car":key("banshee"),"boats":sorted(boats)}))
print("Driver models:",len(on),"Excluded models:",len(skip))
