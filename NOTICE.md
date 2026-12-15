# Credits and licensing

Driver Focus source and documentation are provided under the [MIT license](LICENSE) by CHampppppppp. Third-party material retains its original terms.

- **Kerosene** by ACDevkit and contributors. `data/vehicles.txt` comes from [v0.11.0-alpha](https://github.com/ACDevkit/Kerosene/blob/e185d444912bb926d7f6a9d07d6467403c50535e/data/vehicles.txt). The build filters the list and computes a sorted lookup table. [MIT license](third_party/Kerosene-LICENSE).
- **ViceHook** by Ethan Aldrich. The import declarations and definitions use the [ViceHook SDK distributed with Kerosene](https://github.com/ACDevkit/Kerosene/tree/e185d444912bb926d7f6a9d07d6467403c50535e/sdk/vicehook). [MIT license](third_party/ViceHook-LICENSE) and [original SDK notice](third_party/ViceHook-NOTICE.md).
- **GTA VI NativeDB** by the ScriptHook VI contributors, [build 1794606036 at 505c54a](https://github.com/modpapi/scripthook-vi/blob/505c54a/nativedb/db/1794606036/native_table_full.json), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). `src/natives.h` extracts 14 names and identifiers from ViceHook's generated header and converts them to C macros. The same identifiers are compiled into Driver Focus.

## Components in the offline installer

The installer embeds unmodified copies of `mods/ViceHook.dll` from ACDevkit's LARP archives for [Kerosene 0.11.0-alpha](https://github.com/ACDevkit/Kerosene/releases/tag/v0.11.0-alpha) (ViceHook 0.3.3 for LarpCity) and [0.12.0-alpha](https://github.com/ACDevkit/Kerosene/releases/tag/v0.12.0-alpha) (ViceHook 0.3.5 for VODKA). The source is [ViceHook with LARP support](https://github.com/ACDevkit/vicehook/tree/larp-support). The MIT license and notices linked above apply. ViceHook includes the NativeDB adaptations described in its notice and links MinHook v1.3.3 by Tsuda Kageyu. See [NativeDB license](third_party/NativeDB-LICENSE.txt) and [MinHook license](third_party/MinHook-LICENSE.txt). The release ZIP carries these notices under `licenses/`.

Driver Focus distributes no game executable, game assets, Kerosene trainer or XInput proxy. Product names and trademarks belong to their respective owners.
